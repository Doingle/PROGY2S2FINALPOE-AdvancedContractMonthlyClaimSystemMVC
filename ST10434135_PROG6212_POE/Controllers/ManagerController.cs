using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ST10434135_PROG6212_POE.Data;
using ST10434135_PROG6212_POE.Filters;
using ST10434135_PROG6212_POE.Models;
using ST10434135_PROG6212_POE.Services;

namespace ST10434135_PROG6212_POE.Controllers
{
    [AuthorizeRole(UserRole.Manager)]
    public class ManagerController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly AutoClaimSystem _validator;

        //-------------------------------------------------------------------------------------------------------
        //constructor initializes manager controller with database access and validation service
        public ManagerController(ApplicationDbContext context, AutoClaimSystem validator)
        {
            _context = context;
            _validator = validator;
        }

        //-------------------------------------------------------------------------------------------------------
        //this method presents manager dashboard with claim statistics and validation insights
        public async Task<IActionResult> Dashboard()
        {
            var userName = HttpContext.Session.GetString("UserName");
            
            //fetch recent claims with user information
            var claims = await _context.Claims
                .Include(c => c.Lecturer)
                .OrderByDescending(c => c.DateSubmitted)
                .Take(5)
                .ToListAsync();

            //calculate current month statistics
            var currentMonth = DateTime.Now.Month;
            var currentYear = DateTime.Now.Year;

            //compute processed claims count
            ViewBag.ProcessedClaims = await _context.Claims
                .Where(c => c.DateSubmitted.Month == currentMonth && 
                           c.DateSubmitted.Year == currentYear &&
                           (c.Status == "Approved" || c.Status == "Rejected"))
                .CountAsync();

            //get pending claims count
            ViewBag.PendingClaims = await _context.Claims
                .Where(c => c.Status == "Pending")
                .CountAsync();

            //set dashboard data with user context
            ViewBag.TotalClaims = await _context.Claims.CountAsync();
            ViewBag.RecentClaims = claims;
            ViewBag.UserName = userName;

            //add validation insights for pending claims
            var pendingClaims = await _context.Claims
                .Include(c => c.Lecturer)
                .Where(c => c.Status == "Pending")
                .ToListAsync();

            var claimsWithValidation = new List<dynamic>();
            foreach (var claim in claims.Where(c => c.Status == "Pending"))
            {
                var validation = await _validator.ValidateClaimForManagerAsync(claim);
                claimsWithValidation.Add(new { Claim = claim, Validation = validation });
            }

            ViewBag.ClaimsWithValidation = claimsWithValidation;
            ViewBag.HighPriorityClaims = claimsWithValidation.Where(c => 
                ((dynamic)c).Validation.Priority == "High").Count();

            return View();
        }

        //-------------------------------------------------------------------------------------------------------
        //this method displays all claims for manager review with validation insights
        public async Task<IActionResult> ClaimReview()
        {
            //retrieve all claims ordered by date with user details
            var claims = await _context.Claims
                .Include(c => c.Lecturer)
                .OrderByDescending(c => c.DateSubmitted)
                .ToListAsync();

            //add validation context for pending claims
            var claimsWithValidation = new List<dynamic>();
            foreach (var claim in claims)
            {
                if (claim.Status == "Pending")
                {
                    var validation = await _validator.ValidateClaimForManagerAsync(claim);
                    claimsWithValidation.Add(new { Claim = claim, Validation = validation });
                }
                else
                {
                    claimsWithValidation.Add(new { Claim = claim, Validation = (ManagerValidationResult)null });
                }
            }

            ViewBag.ClaimsWithValidation = claimsWithValidation;
            return View(claims);
        }

        //-------------------------------------------------------------------------------------------------------
        //this method shows detailed information for a specific claim with manager validation
        public async Task<IActionResult> ClaimDetails(int id)
        {
            //fetch claim with user details
            var claim = await _context.Claims
                .Include(c => c.Lecturer)
                .FirstOrDefaultAsync(c => c.ClaimId == id);

            if (claim == null)
            {
                return NotFound();
            }

            //add manager-level validation for pending claims
            if (claim.Status == "Pending")
            {
                var validation = await _validator.ValidateClaimForManagerAsync(claim);
                ViewBag.ManagerValidation = validation;
            }

            return View(claim);
        }

        //-------------------------------------------------------------------------------------------------------
        //this method provides empty reject claim view
        public IActionResult ManagerRejectClaim()
        {
            return View();
        }

        //-------------------------------------------------------------------------------------------------------
        //this method loads rejection form for a specific claim with validation information
        [HttpGet]
        public async Task<IActionResult> ManagerRejectClaim(int id)
        {
            //find claim to reject with user context
            var claim = await _context.Claims
                .Include(c => c.Lecturer)
                .FirstOrDefaultAsync(c => c.ClaimId == id);

            if (claim == null)
            {
                return NotFound();
            }

            //add validation results for context
            var validation = await _validator.ValidateClaimForManagerAsync(claim);
            ViewBag.ManagerValidation = validation;

            //pass claim id to view
            ViewBag.ClaimId = id;
            return View();
        }

        //-------------------------------------------------------------------------------------------------------
        //this method processes claim rejection with manager's feedback and user tracking
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ManagerRejectClaim(int id, string reason, string comments)
        {
            var userName = HttpContext.Session.GetString("UserName");
            
            //validate rejection reason
            if (string.IsNullOrWhiteSpace(reason))
            {
                TempData["Error"] = "A reason must be selected to reject the claim.";
                return RedirectToAction(nameof(ClaimReview));
            }

            //find claim
            var claim = await _context.Claims.FindAsync(id);
            
            if (claim == null)
            {
                return NotFound();
            }

            //update claim status and comments with manager tracking
            claim.Status = "Rejected";
            
            //format rejection message with timestamp and manager name
            var formattedComments = $"Final Rejection by Manager ({userName}) - Reason: {reason}";
            if (!string.IsNullOrEmpty(comments))
            {
                formattedComments += $"\n{comments}";
            }
            formattedComments += $"\n[Rejected by {userName} at {DateTime.Now:yyyy-MM-dd HH:mm}]";
            
            claim.Comments = formattedComments;
            await _context.SaveChangesAsync();
            
            TempData["Success"] = "Claim rejected successfully.";
            return RedirectToAction(nameof(ClaimReview));
        }

        //-------------------------------------------------------------------------------------------------------
        //this method processes final approval of pending claims with user tracking
        [HttpPost]
        public async Task<IActionResult> ApproveClaim(int id)
        {
            var userName = HttpContext.Session.GetString("UserName");
            
            //find claim to approve with user details
            var claim = await _context.Claims
                .Include(c => c.Lecturer)
                .FirstOrDefaultAsync(c => c.ClaimId == id);
            
            if (claim == null)
            {
                return NotFound();
            }

            //final validation before approval
            var validation = await _validator.ValidateClaimForManagerAsync(claim);
            
            //update status to approved
            claim.Status = "Approved";
            
            //add final approval comment with validation summary and manager name
            var approvalComment = $"[Final approval by {userName} at {DateTime.Now:yyyy-MM-dd HH:mm}]";
            if (validation.Issues.Any())
            {
                approvalComment += $"\nManager override applied. Issues noted: {string.Join("; ", validation.Issues)}";
            }
            
            claim.Comments += $"\n{approvalComment}";
            await _context.SaveChangesAsync();
            
            return Json(new { success = true });
        }

        //-------------------------------------------------------------------------------------------------------
        //this method processes automatic manager approvals for pending claims
        [HttpPost]
        public async Task<IActionResult> ProcessManagerAutomatic()
        {
            try
            {
                var result = await _validator.ProcessManagerAutomaticApprovalsAsync();
                
                return Json(new
                {
                    success = true,
                    message = $"Manager processed {result.TotalProcessed} pending claims. Final approvals: {result.AutoApproved}, Rejected: {result.AutoRejected}",
                    approved = result.AutoApproved,
                    rejected = result.AutoRejected,
                    total = result.TotalProcessed
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }

        //-------------------------------------------------------------------------------------------------------
        //this method gets automation statistics for manager dashboard
        [HttpGet]
        public async Task<IActionResult> GetAutomationStats()
        {
            var pendingClaims = await _context.Claims
                .Include(c => c.Lecturer)
                .Where(c => c.Status == "Pending")
                .ToListAsync();

            int autoApprovable = 0;
            int highPriority = 0;
            int standardReview = 0;

            foreach (var claim in pendingClaims)
            {
                var validation = await _validator.ValidateClaimForManagerAsync(claim);
                if (validation.Recommendation == "Auto-Approve") autoApprovable++;
                else if (validation.Priority == "High") highPriority++;
                else standardReview++;
            }

            return Json(new
            {
                autoApprovable,
                highPriority,
                standardReview,
                totalPending = pendingClaims.Count
            });
        }
    }
}

//----------------------------------------------------------------------EOF----------------------------------------------------------------------

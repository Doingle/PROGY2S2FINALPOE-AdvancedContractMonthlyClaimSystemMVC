using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ST10434135_PROG6212_POE.Data;
using ST10434135_PROG6212_POE.Filters;
using ST10434135_PROG6212_POE.Models;
using ST10434135_PROG6212_POE.Services;

namespace ST10434135_PROG6212_POE.Controllers
{
    [AuthorizeRole(UserRole.Coordinator)]
    public class CoordinatorController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly AutoClaimSystem _validator;

        //-------------------------------------------------------------------------------------------------------
        //constructor initializes coordinator controller with database access and validation service
        public CoordinatorController(ApplicationDbContext context, AutoClaimSystem validator)
        {
            _context = context;
            _validator = validator;
        }

        //-------------------------------------------------------------------------------------------------------
        //this method displays coordinator dashboard with validation insights and recent claims
        public async Task<IActionResult> Dashboard()
        {
            var userName = HttpContext.Session.GetString("UserName");
            
            //get recent claims with user information
            var claims = await _context.Claims
                .Include(c => c.Lecturer)
                .OrderByDescending(c => c.DateSubmitted)
                .Take(5)
                .ToListAsync();

            //calculate current month statistics
            var currentMonth = DateTime.Now.Month;
            var currentYear = DateTime.Now.Year;

            //get submitted claims count (coordinator's responsibility)
            ViewBag.SubmittedClaims = await _context.Claims
                .Where(c => c.Status == "Submitted")
                .CountAsync();

            //get pending claims count (claims coordinator has approved)
            ViewBag.PendingClaims = await _context.Claims
                .Where(c => c.Status == "Pending")
                .CountAsync();

            //set dashboard data with user context
            ViewBag.TotalClaims = await _context.Claims.CountAsync();
            ViewBag.RecentClaims = claims;
            ViewBag.UserName = userName;

            //added validation indicators for submitted claims
            var claimsWithValidation = new List<dynamic>();
            foreach (var claim in claims)
            {
                if (claim.Status == "Submitted")
                {
                    var validation = await _validator.ValidateClaimAsync(claim);
                    claimsWithValidation.Add(new { Claim = claim, Validation = validation });
                }
                else
                {
                    claimsWithValidation.Add(new { Claim = claim, Validation = (ValidationResult)null });
                }
            }

            ViewBag.ClaimsWithValidation = claimsWithValidation;
            return View(claims);
        }

        //-------------------------------------------------------------------------------------------------------
        //this method displays all claims for coordinator review with validation results
        public async Task<IActionResult> ClaimReview()
        {
            //retrieve all claims ordered by submission date with user details
            var claims = await _context.Claims
                .Include(c => c.Lecturer)
                .OrderByDescending(c => c.DateSubmitted)
                .ToListAsync();

            //add validation results for submitted claims
            var claimsWithValidation = new List<dynamic>();
            foreach (var claim in claims)
            {
                if (claim.Status == "Submitted")
                {
                    var validation = await _validator.ValidateClaimAsync(claim);
                    claimsWithValidation.Add(new { Claim = claim, Validation = validation });
                }
                else
                {
                    claimsWithValidation.Add(new { Claim = claim, Validation = (ValidationResult)null });
                }
            }

            ViewBag.ClaimsWithValidation = claimsWithValidation;
            return View(claims);
        }

        //-------------------------------------------------------------------------------------------------------
        //this method shows detailed information for a specific claim with validation context
        public async Task<IActionResult> ClaimDetails(int id)
        {
            //fetch claim with associated user data
            var claim = await _context.Claims
                .Include(c => c.Lecturer)
                .FirstOrDefaultAsync(c => c.ClaimId == id);

            if (claim == null)
            {
                return NotFound();
            }

            //add validation if claim is still submitted
            if (claim.Status == "Submitted")
            {
                var validation = await _validator.ValidateClaimAsync(claim);
                ViewBag.Validation = validation;
            }

            return View(claim);
        }

        //-------------------------------------------------------------------------------------------------------
        //this method prepares the rejection form for a specific claim
        [HttpGet]
        public async Task<IActionResult> CoordinatorRejectClaim(int id)
        {
            //locate claim using id with user context
            var claim = await _context.Claims
                .Include(c => c.Lecturer)
                .FirstOrDefaultAsync(c => c.ClaimId == id);

            if (claim == null)
            {
                return NotFound();
            }

            //store claim id for form submission
            ViewBag.ClaimId = id;
            return View();
        }

        //-------------------------------------------------------------------------------------------------------
        //this method processes claim rejection with coordinator's feedback and user tracking
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CoordinatorRejectClaim(int id, string reason, string comments)
        {
            var userName = HttpContext.Session.GetString("UserName");
            
            //find target claim
            var claim = await _context.Claims.FindAsync(id);
            
            if (claim == null)
            {
                return NotFound();
            }

            //update claim status to rejected
            claim.Status = "Rejected";
            
            //combine rejection reason with additional comments and coordinator name
            var formattedComments = $"Rejection by Coordinator ({userName}) - Reason: {reason}";
            if (!string.IsNullOrEmpty(comments))
            {
                formattedComments += $"\n{comments}";
            }
            formattedComments += $"\n[Rejected by {userName} at {DateTime.Now:yyyy-MM-dd HH:mm}]";
            
            //save rejection details
            claim.Comments = formattedComments;
            await _context.SaveChangesAsync();
            
            TempData["Success"] = "Claim rejected successfully.";
            return RedirectToAction(nameof(ClaimReview));
        }

        //-------------------------------------------------------------------------------------------------------
        //this method handles claim approval with validation check and user tracking
        [HttpPost]
        public async Task<IActionResult> ApproveClaim(int id)
        {
            var userName = HttpContext.Session.GetString("UserName");
            
            //locate claim for approval
            var claim = await _context.Claims.FindAsync(id);
            
            if (claim == null)
            {
                return NotFound();
            }

            //validate before approval
            var validation = await _validator.ValidateClaimAsync(claim);
            
            //update to pending status for manager review
            claim.Status = "Pending";
            
            //add validation note to comments with coordinator name
            if (validation.Issues.Any())
            {
                claim.Comments += $"\n[Approved by {userName} with warnings: {string.Join("; ", validation.Issues)}]";
            }
            else
            {
                claim.Comments += $"\n[Approved by {userName} - all checks passed]";
            }
            claim.Comments += $"\n[Approved by {userName} at {DateTime.Now:yyyy-MM-dd HH:mm}]";
            
            await _context.SaveChangesAsync();
            
            return Json(new { success = true });
        }

        //-------------------------------------------------------------------------------------------------------
        //this method processes automatic approvals for submitted claims
        [HttpPost]
        public async Task<IActionResult> ProcessAutomatic()
        {
            try
            {
                var result = await _validator.ProcessAutomaticApprovalsAsync();
                
                return Json(new
                {
                    success = true,
                    message = $"Processed {result.TotalProcessed} claims. Approved: {result.AutoApproved}, Rejected: {result.AutoRejected}",
                    approved = result.AutoApproved,
                    rejected = result.AutoRejected
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }
    }
}

//----------------------------------------------------------------------EOF----------------------------------------------------------------------

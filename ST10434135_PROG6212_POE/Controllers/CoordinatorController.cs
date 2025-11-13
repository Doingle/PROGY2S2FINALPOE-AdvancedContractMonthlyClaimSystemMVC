using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ST10434135_PROG6212_POE.Data;
using ST10434135_PROG6212_POE.Models;
using ST10434135_PROG6212_POE.Services;

namespace ST10434135_PROG6212_POE.Controllers
{
    public class CoordinatorController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly SimpleClaimValidator _validator;

        //-------------------------------------------------------------------------------------------------------
        //constructor initializes coordinator controller with database access and validation service
        public CoordinatorController(ApplicationDbContext context, SimpleClaimValidator validator)
        {
            _context = context;
            _validator = validator;
        }

        //-------------------------------------------------------------------------------------------------------
        //this method displays coordinator dashboard with validation insights and recent claims
        public async Task<IActionResult> Dashboard()
        {
            //get recent claims with lecturer information
            var claims = await _context.Claims
                .Include(c => c.Lecturer)
                .OrderByDescending(c => c.DateSubmitted)
                .Take(5)
                .ToListAsync();

            //add simple validation indicators for submitted claims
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
            //retrieve all claims ordered by submission date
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
            //fetch claim with associated lecturer data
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
            //locate claim using id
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
        //this method processes claim rejection with coordinator's feedback
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CoordinatorRejectClaim(int id, string reason, string comments)
        {
            //find target claim
            var claim = await _context.Claims.FindAsync(id);
            
            if (claim == null)
            {
                return NotFound();
            }

            //update claim status to rejected
            claim.Status = "Rejected";
            
            //combine rejection reason with additional comments
            var formattedComments = $"Rejection Reason: {reason}";
            if (!string.IsNullOrEmpty(comments))
            {
                formattedComments += $"\n{comments}";
            }
            
            //save rejection details
            claim.Comments = formattedComments;
            await _context.SaveChangesAsync();
            
            return RedirectToAction(nameof(ClaimReview));
        }

        //-------------------------------------------------------------------------------------------------------
        //this method handles claim approval with validation check
        [HttpPost]
        public async Task<IActionResult> ApproveClaim(int id)
        {
            //locate claim for approval
            var claim = await _context.Claims.FindAsync(id);
            
            if (claim == null)
            {
                return NotFound();
            }

            //simple validation before approval
            var validation = await _validator.ValidateClaimAsync(claim);
            
            //update to pending status for manager review
            claim.Status = "Pending";
            
            //add validation note to comments
            if (validation.Issues.Any())
            {
                claim.Comments += $"\n[Approved with warnings: {string.Join("; ", validation.Issues)}]";
            }
            else
            {
                claim.Comments += $"\n[Approved - all checks passed]";
            }
            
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

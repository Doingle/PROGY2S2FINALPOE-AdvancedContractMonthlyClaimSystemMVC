using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ST10434135_PROG6212_POE.Data;
using ST10434135_PROG6212_POE.Models;

namespace ST10434135_PROG6212_POE.Controllers
{
    public class CoordinatorController : Controller
    {
        private readonly ApplicationDbContext _context;

        //-------------------------------------------------------------------------------------------------------
        //this constructor initializes coordinator controller with database access
        public CoordinatorController(ApplicationDbContext context)
        {
            _context = context;
        }

        //-------------------------------------------------------------------------------------------------------
        //this method retrieves and displays 5 most recent claims on coordinator dashboard
        public async Task<IActionResult> Dashboard()
        {
            //get recent claims with lecturer information
            var claims = await _context.Claims
                .Include(c => c.Lecturer)
                .OrderByDescending(c => c.DateSubmitted)
                .Take(5)
                .ToListAsync();
            return View(claims);
        }

        //-------------------------------------------------------------------------------------------------------
        //this method fetches all claims for coordinator review page
        public async Task<IActionResult> ClaimReview()
        {
            //retrieve all claims ordered by submission date
            var claims = await _context.Claims
                .Include(c => c.Lecturer)
                .OrderByDescending(c => c.DateSubmitted)
                .ToListAsync();
            return View(claims);
        }

        // GET action for reject claim view/form claim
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

        // POST action for rejecting a claim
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

            //update claim status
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
        //this method displays detailed view of a specific claim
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

            return View(claim);
        }

        // POST: Approve claim action
        //-------------------------------------------------------------------------------------------------------
        //this method handles moving a claim to pending status upon coordinator approval
        [HttpPost]
        public async Task<IActionResult> ApproveClaim(int id)
        {
            //locate claim for approval
            var claim = await _context.Claims.FindAsync(id);
            
            if (claim == null)
            {
                return NotFound();
            }

            //update to pending status for manager review
            claim.Status = "Pending";
            await _context.SaveChangesAsync();
            
            return Json(new { success = true });
        }
    }
}

//----------------------------------------------------------------------EOF----------------------------------------------------------------------

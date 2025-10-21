using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ST10434135_PROG6212_POE.Data;
using ST10434135_PROG6212_POE.Models;

namespace ST10434135_PROG6212_POE.Controllers
{
    public class ManagerController : Controller
    {
        private readonly ApplicationDbContext _context;

        //-------------------------------------------------------------------------------------------------------
        //this constructor initializes manager controller with database access
        public ManagerController(ApplicationDbContext context)
        {
            _context = context;
        }

        //-------------------------------------------------------------------------------------------------------
        //this method presents manager dashboard with claim statistics and recent claims
        public async Task<IActionResult> Dashboard()
        {
            //fetch recent claims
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

            //set dashboard data
            ViewBag.TotalClaims = await _context.Claims.CountAsync();
            ViewBag.RecentClaims = claims;

            return View();
        }

        //-------------------------------------------------------------------------------------------------------
        //this method displays all claims for manager review
        public async Task<IActionResult> ClaimReview()
        {
            //retrieve all claims ordered by date
            var claims = await _context.Claims
                .Include(c => c.Lecturer)
                .OrderByDescending(c => c.DateSubmitted)
                .ToListAsync();
            
            return View(claims);
        }

        //-------------------------------------------------------------------------------------------------------
        //this method shows detailed information for a specific claim
        public async Task<IActionResult> ClaimDetails(int id)
        {
            //fetch claim with lecturer details
            var claim = await _context.Claims
                .Include(c => c.Lecturer)
                .FirstOrDefaultAsync(c => c.ClaimId == id);

            if (claim == null)
            {
                return NotFound();
            }

            return View(claim);
        }

        //-------------------------------------------------------------------------------------------------------
        //this method provides empty reject claim view
        public IActionResult ManagerRejectClaim()
        {
            return View();
        }

        // GET action for reject claim view/form claim
        //-------------------------------------------------------------------------------------------------------
        //this method loads rejection form for a specific claim
        [HttpGet]
        public async Task<IActionResult> ManagerRejectClaim(int id)
        {
            //find claim to reject
            var claim = await _context.Claims
                .Include(c => c.Lecturer)
                .FirstOrDefaultAsync(c => c.ClaimId == id);

            if (claim == null)
            {
                return NotFound();
            }

            //pass claim id to view
            ViewBag.ClaimId = id;
            return View();
        }

        // POST action for rejecting a claim
        //-------------------------------------------------------------------------------------------------------
        //this method processes claim rejection with manager's feedback
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ManagerRejectClaim(int id, string reason, string comments)
        {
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

            //update claim status and comments
            claim.Status = "Rejected";
            
            //format rejection message
            var formattedComments = $"Rejection Reason: {reason}";
            if (!string.IsNullOrEmpty(comments))
            {
                formattedComments += $"\n{comments}";
            }
            
            claim.Comments = formattedComments;
            await _context.SaveChangesAsync();
            
            TempData["Success"] = "Claim rejected successfully.";
            return RedirectToAction(nameof(ClaimReview));
        }

        // POST: Approve claim action
        //-------------------------------------------------------------------------------------------------------
        //this method processes final approval of pending claims
        [HttpPost]
        public async Task<IActionResult> ApproveClaim(int id)
        {
            //find claim to approve
            var claim = await _context.Claims.FindAsync(id);
            
            if (claim == null)
            {
                return NotFound();
            }

            //update status to approved
            claim.Status = "Approved";
            await _context.SaveChangesAsync();
            
            return Json(new { success = true });
        }
    }
}


//----------------------------------------------------------------------EOF----------------------------------------------------------------------

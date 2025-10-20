using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ST10434135_PROG6212_POE.Data;
using ST10434135_PROG6212_POE.Models;

namespace ST10434135_PROG6212_POE.Controllers
{
    public class CoordinatorController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CoordinatorController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Dashboard()
        {
            var claims = await _context.Claims
                .Include(c => c.Lecturer)
                .OrderByDescending(c => c.DateSubmitted)
                .Take(5)
                .ToListAsync();
            return View(claims);
        }

        public async Task<IActionResult> ClaimReview()
        {
            var claims = await _context.Claims
                .Include(c => c.Lecturer)
                .OrderByDescending(c => c.DateSubmitted)
                .ToListAsync();
            return View(claims);
        }

        // GET action for reject claim view/form claim
        [HttpGet]
        public async Task<IActionResult> CoordinatorRejectClaim(int id)
        {
            var claim = await _context.Claims
                .Include(c => c.Lecturer)
                .FirstOrDefaultAsync(c => c.ClaimId == id);

            if (claim == null)
            {
                return NotFound();
            }

            ViewBag.ClaimId = id;
            return View();
        }

        // POST action for rejecting a claim
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CoordinatorRejectClaim(int id, string reason, string comments)
        {
            var claim = await _context.Claims.FindAsync(id);
            
            if (claim == null)
            {
                return NotFound();
            }

            claim.Status = "Rejected";
            
            // Format the comments to separate reason and additional comments
            var formattedComments = $"Rejection Reason: {reason}";
            if (!string.IsNullOrEmpty(comments))
            {
                formattedComments += $"\n{comments}";
            }
            
            claim.Comments = formattedComments;
            await _context.SaveChangesAsync();
            
            return RedirectToAction(nameof(ClaimReview));
        }

        public async Task<IActionResult> ClaimDetails(int id)
        {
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
        [HttpPost]
        public async Task<IActionResult> ApproveClaim(int id)
        {
            var claim = await _context.Claims.FindAsync(id);
            
            if (claim == null)
            {
                return NotFound();
            }

            claim.Status = "Pending";
            await _context.SaveChangesAsync();
            
            return Json(new { success = true });
        }
    }
}

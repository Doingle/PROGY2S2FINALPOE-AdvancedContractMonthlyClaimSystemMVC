using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ST10434135_PROG6212_POE.Data;
using ST10434135_PROG6212_POE.Models;

namespace ST10434135_PROG6212_POE.Controllers
{
    public class ManagerController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ManagerController(ApplicationDbContext context)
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

            // Calculate dashboard statistics
            var currentMonth = DateTime.Now.Month;
            var currentYear = DateTime.Now.Year;

            ViewBag.ProcessedClaims = await _context.Claims
                .Where(c => c.DateSubmitted.Month == currentMonth && 
                           c.DateSubmitted.Year == currentYear &&
                           (c.Status == "Approved" || c.Status == "Rejected"))
                .CountAsync();

            ViewBag.PendingClaims = await _context.Claims
                .Where(c => c.Status == "Pending")
                .CountAsync();

            ViewBag.TotalClaims = await _context.Claims.CountAsync();
            ViewBag.RecentClaims = claims;

            return View();
        }

        public async Task<IActionResult> ClaimReview()
        {
            var claims = await _context.Claims
                .Include(c => c.Lecturer)
                .OrderByDescending(c => c.DateSubmitted)
                .ToListAsync();
            
            return View(claims);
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

        public IActionResult ManagerRejectClaim()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ApproveClaim(int id)
        {
            var claim = await _context.Claims.FindAsync(id);
            
            if (claim == null)
            {
                return NotFound();
            }

            claim.Status = "Approved";
            await _context.SaveChangesAsync();
            
            return Json(new { success = true });
        }
    }
}

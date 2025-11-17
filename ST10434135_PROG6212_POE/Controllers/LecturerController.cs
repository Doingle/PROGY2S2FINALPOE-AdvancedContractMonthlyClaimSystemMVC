using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ST10434135_PROG6212_POE.Data;
using ST10434135_PROG6212_POE.Filters;
using ST10434135_PROG6212_POE.Models;

namespace ST10434135_PROG6212_POE.Controllers
{
    [AuthorizeRole(UserRole.Lecturer)]
    public class LecturerController : Controller
    {
        private readonly ApplicationDbContext _context;

        //-------------------------------------------------------------------------------------------------------
        //this constructor initializes lecturer controller with database access
        public LecturerController(ApplicationDbContext context)
        {
            _context = context;
        }

        //-------------------------------------------------------------------------------------------------------
        //this method displays lecturer dashboard with claims overview and statistics
        public async Task<IActionResult> Dashboard()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var user = await _context.Users.FindAsync(userId);
            
            if (user == null)
                return RedirectToAction("Login", "UserAccount");

            var claims = await _context.Claims
                .Where(c => c.LecturerId == userId)
                .ToListAsync();

            ViewBag.RecentClaims = claims
                .OrderByDescending(c => c.DateSubmitted)
                .Take(3)
                .ToList();

            var currentMonth = DateTime.Now.Month;
            var currentYear = DateTime.Now.Year;

            ViewBag.PendingClaims = claims.Count(c => c.Status == "Submitted");
            ViewBag.TotalClaims = claims.Count;
            ViewBag.MonthlyEarnings = claims
                .Where(c => c.Status == "Approved" && 
                            c.DateSubmitted.Month == currentMonth && 
                            c.DateSubmitted.Year == currentYear)
                .Sum(c => c.Total);
            ViewBag.UserName = user.FullName;

            return View();
        }

        //-------------------------------------------------------------------------------------------------------
        //this method displays the claim creation form or resubmission form
        [HttpGet]
        public async Task<IActionResult> CreateClaim(int? resubmitClaimId = null)
        {
            //check for resubmission
            if (resubmitClaimId.HasValue)
            {
                var claim = await _context.Claims
                    .FirstOrDefaultAsync(c => c.ClaimId == resubmitClaimId);

                if (claim != null)
                {
                    //populate form with existing claim data
                    ViewBag.ResubmitClaim = claim;
                }
            }

            return View();
        }

        //-------------------------------------------------------------------------------------------------------
        //this method processes new claim submission or claim resubmission
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateClaim([FromForm] int hours, [FromForm] string subject, 
            [FromForm] IFormFile supportingDocs, [FromForm] string comments, [FromForm] int? resubmitClaimId = null)
        {
            try
            {
                var userId = HttpContext.Session.GetInt32("UserId");
                var user = await _context.Users.FindAsync(userId);
                
                if (user == null)
                {
                    TempData["Error"] = "User not found. Please log in again.";
                    return RedirectToAction("Login", "UserAccount");
                }

                if (string.IsNullOrWhiteSpace(subject))
                {
                    TempData["Error"] = "Subject is required.";
                    return RedirectToAction("ClaimHistory");
                }

                string filePath = "/uploads/no-document.pdf";

                if (supportingDocs != null)
                {
                    var allowedTypes = new[] { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".png", ".jpg", ".jpeg" };
                    var extension = Path.GetExtension(supportingDocs.FileName).ToLowerInvariant();
                    
                    if (!allowedTypes.Contains(extension))
                    {
                        TempData["Error"] = "Invalid file type. Please upload a valid document.";
                        return RedirectToAction("ClaimHistory");
                    }

                    if (supportingDocs.Length > 5 * 1024 * 1024)
                    {
                        TempData["Error"] = "File size must be less than 5MB.";
                        return RedirectToAction("ClaimHistory");
                    }

                    var uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                    if (!Directory.Exists(uploadDir))
                        Directory.CreateDirectory(uploadDir);

                    filePath = Path.Combine("/uploads", Path.GetFileName(supportingDocs.FileName));
                    using (var stream = new FileStream(Path.Combine(uploadDir, Path.GetFileName(supportingDocs.FileName)), FileMode.Create))
                    {
                        await supportingDocs.CopyToAsync(stream);
                    }
                }

                var claim = new Claim
                {
                    LecturerId = user.UserId,
                    HoursWorked = hours,
                    Subject = subject,
                    Comments = comments ?? "",
                    SupportingDocPath = filePath,
                    Total = hours * user.HourlyRate,
                    Status = "Submitted"
                };

                _context.Claims.Add(claim);
                await _context.SaveChangesAsync();
                
                TempData["Success"] = "Claim submitted successfully!";
                return RedirectToAction("ClaimHistory");
            }
            catch (Exception)
            {
                TempData["Error"] = "An error occurred while submitting your claim. Please try again.";
                return RedirectToAction("ClaimHistory");
            }
        }

        //-------------------------------------------------------------------------------------------------------
        //this method displays lecturer's claim history in chronological order
        public async Task<IActionResult> ClaimHistory()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var claims = await _context.Claims
                .Where(c => c.LecturerId == userId)
                .OrderByDescending(c => c.DateSubmitted)
                .ToListAsync();

            return View(claims);
        }

        //-------------------------------------------------------------------------------------------------------
        //this method shows rejection details for a specific claim
        public async Task<IActionResult> LecturerReviewRejection(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var claim = await _context.Claims
                .Include(c => c.Lecturer)
                .FirstOrDefaultAsync(c => c.ClaimId == id && c.LecturerId == userId);

            if (claim == null || claim.Status != "Rejected")
            {
                return NotFound();
            }

            return View("LecturerReviewRejection", claim);
        }
    }
}

//----------------------------------------------------------------------EOF----------------------------------------------------------------------

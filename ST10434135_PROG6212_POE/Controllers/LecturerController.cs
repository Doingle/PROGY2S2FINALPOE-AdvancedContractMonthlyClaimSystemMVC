using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ST10434135_PROG6212_POE.Data;
using ST10434135_PROG6212_POE.Models;

//fully updated lecturer controller for POE part 2, switching from a skeleton to navigate GUI, to a fully functional controller with all CRUD operations for lecturer claims

namespace ST10434135_PROG6212_POE.Controllers
{
    public class LecturerController : Controller
    {
        //inject application db context dependency
        private readonly ApplicationDbContext _context;

        //constructor for dependency injection
        public LecturerController(ApplicationDbContext context)
        {
            _context = context;
        }

        //lecturer splash page/dashboard
        public IActionResult Dashboard()
        {
            var lecturer = _context.Lecturers.FirstOrDefault(); // Simulate logged-in lecturer
            if (lecturer == null)
            {
                lecturer = new Lecturer { Name = "Demo Lecturer", HourlyRate = 350 };
                _context.Lecturers.Add(lecturer);
                _context.SaveChanges();
            }

            var claims = _context.Claims
                .Include(c => c.Lecturer)
                .Where(c => c.LecturerId == lecturer.LecturerId)
                .ToList();

            ViewBag.RecentClaims = claims
                .OrderByDescending(c => c.DateSubmitted)
                .Take(3)
                .ToList();

            //these vars calculate the dashboard statistics
            var currentMonth = DateTime.Now.Month;
            var currentYear = DateTime.Now.Year;

            //this block calculates the various statistics for the dashboard, note the use of LINQ for filtering and aggregation 
            //note: A status of "Submitted" indicates pending claims as they are yet to recieve review
            ViewBag.PendingClaims = claims.Count(c => c.Status == "Submitted");
            ViewBag.TotalClaims = claims.Count;
            ViewBag.MonthlyEarnings = claims
                .Where(c => c.Status == "Approved" && 
                            c.DateSubmitted.Month == currentMonth && 
                            c.DateSubmitted.Year == currentYear)
                .Sum(c => c.Total);

            //return to the dashboard view
            return View();
        }

        //--------------------------------------------------------------------------------------------------
        //GET create
        //claim creation view
        // GET: Lecturer/CreateClaim
        [HttpGet]
        public async Task<IActionResult> CreateClaim(int? resubmitClaimId = null)
        {
            if (resubmitClaimId.HasValue)
            {
                var claim = await _context.Claims
                    .FirstOrDefaultAsync(c => c.ClaimId == resubmitClaimId);

                if (claim != null)
                {
                    // Pass the original claim details to prefill the form
                    ViewBag.ResubmitClaim = claim;
                }
            }

            return View();
        }

        //POST create
        //claim creation logic
        // POST: Lecturer/CreateClaim
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateClaim([FromForm] int hours, [FromForm] string subject, 
            [FromForm] IFormFile supportingDocs, [FromForm] string comments, [FromForm] int? resubmitClaimId = null)
        {
            try
            {
                var lecturer = _context.Lecturers.FirstOrDefault();
                if (lecturer == null)
                {
                    TempData["Error"] = "Lecturer not found. Please try again.";
                    return RedirectToAction("Dashboard");
                }

                string filePath = null;

                // If this is a resubmission, get the original claim's file path
                if (resubmitClaimId.HasValue)
                {
                    var originalClaim = await _context.Claims.FindAsync(resubmitClaimId.Value);
                    filePath = originalClaim?.SupportingDocPath; // Use the original file path as fallback
                }

                // If a new file is uploaded, process it
                if (supportingDocs != null)
                {
                    var uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                    if (!Directory.Exists(uploadDir))
                        Directory.CreateDirectory(uploadDir);

                    filePath = Path.Combine("/uploads", Path.GetFileName(supportingDocs.FileName));
                    using (var stream = new FileStream(Path.Combine(uploadDir, Path.GetFileName(supportingDocs.FileName)), FileMode.Create))
                    {
                        await supportingDocs.CopyToAsync(stream);
                    }
                }

                // If no file path is available (neither original nor new upload), use a default value
                if (string.IsNullOrEmpty(filePath))
                {
                    filePath = "/uploads/no-document.pdf"; // Use a default value or handle as needed
                }

                var claim = new Claim
                {
                    LecturerId = lecturer.LecturerId,
                    HoursWorked = hours,
                    Subject = subject,
                    Comments = comments ?? "", // Handle null comments by using empty string
                    SupportingDocPath = filePath,
                    Total = hours * lecturer.HourlyRate,
                    Status = "Submitted"
                };

                _context.Claims.Add(claim);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Claim submitted successfully!";
                return RedirectToAction("ClaimHistory");
            }
            catch (Exception ex)
            {
                // Log the error here if you have logging implemented
                ModelState.AddModelError("", "An error occurred while submitting your claim. Please try again.");
                
                // If this was a resubmission, get the original claim for form repopulation
                if (resubmitClaimId.HasValue)
                {
                    var originalClaim = await _context.Claims.FindAsync(resubmitClaimId.Value);
                    ViewBag.ResubmitClaim = originalClaim;
                }
                
                return View();
            }
        }


        //--------------------------------------------------------------------------------------------------
        //this IActionResult displays the claim history for the logged in lecturer
        public IActionResult ClaimHistory()
        {
            //simulate logged in lecturer for basic login functionality/ demo purposes
            var lecturer = _context.Lecturers.FirstOrDefault();
            var claims = _context.Claims
                .Where(c => c.LecturerId == lecturer.LecturerId)
                .OrderByDescending(c => c.DateSubmitted)
                .ToList();

            return View(claims);
        }

        //--------------------------------------------------------------------------------------------------
        //this IActionResult displays the claim details for a specific claim
        public async Task<IActionResult> LecturerReviewRejection(int id)
        {
            var claim = await _context.Claims
                .Include(c => c.Lecturer)
                .FirstOrDefaultAsync(c => c.ClaimId == id);

            if (claim == null || claim.Status != "Rejected")
            {
                return NotFound();
            }

            return View("LecturerReviewRejection", claim);
        }
    }
}
//----------------------------------------------------------------------------------------------------------EOF----------------------------------------------------------------------------------------------------------\\

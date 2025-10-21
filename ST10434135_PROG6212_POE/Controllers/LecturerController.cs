using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ST10434135_PROG6212_POE.Data;
using ST10434135_PROG6212_POE.Models;

//fully updated lecturer controller for POE part 2, switching from a skeleton to navigate GUI, to a fully functional controller with all CRUD operations for lecturer claims

namespace ST10434135_PROG6212_POE.Controllers
{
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
        public IActionResult Dashboard()
        {
            //get or create demo lecturer
            var lecturer = _context.Lecturers.FirstOrDefault();
            if (lecturer == null)
            {
                lecturer = new Lecturer { Name = "Demo Lecturer", HourlyRate = 350 };
                _context.Lecturers.Add(lecturer);
                _context.SaveChanges();
            }

            //fetch lecturer's claims
            var claims = _context.Claims
                .Include(c => c.Lecturer)
                .Where(c => c.LecturerId == lecturer.LecturerId)
                .ToList();

            //prepare recent claims for display
            ViewBag.RecentClaims = claims
                .OrderByDescending(c => c.DateSubmitted)
                .Take(3)
                .ToList();

            //calculate dashboard statistics
            var currentMonth = DateTime.Now.Month;
            var currentYear = DateTime.Now.Year;

            //compute claim statistics
            ViewBag.PendingClaims = claims.Count(c => c.Status == "Submitted");
            ViewBag.TotalClaims = claims.Count;
            ViewBag.MonthlyEarnings = claims
                .Where(c => c.Status == "Approved" && 
                            c.DateSubmitted.Month == currentMonth && 
                            c.DateSubmitted.Year == currentYear)
                .Sum(c => c.Total);

            return View();
        }

        // GET: Lecturer/CreateClaim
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

        // POST: Lecturer/CreateClaim
        //-------------------------------------------------------------------------------------------------------
        //this method processes new claim submission or claim resubmission
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateClaim([FromForm] int hours, [FromForm] string subject, 
            [FromForm] IFormFile supportingDocs, [FromForm] string comments, [FromForm] int? resubmitClaimId = null)
        {
            try
            {
                //verify lecturer exists
                var lecturer = _context.Lecturers.FirstOrDefault();
                if (lecturer == null)
                {
                    TempData["Error"] = "Lecturer not found. Please try again.";
                    return RedirectToAction("Dashboard");
                }

                //validate inputs
                if (string.IsNullOrWhiteSpace(subject))
                {
                    TempData["Error"] = "An error occurred while submitting your claim. Please try again.";
                    return RedirectToAction("ClaimHistory");
                }

                string filePath = null;

                // Validate file if provided
                if (supportingDocs != null)
                {
                    // Check file type
                    var allowedTypes = new[] { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".png", ".jpg", ".jpeg" };
                    var extension = Path.GetExtension(supportingDocs.FileName).ToLowerInvariant();
                    if (!allowedTypes.Contains(extension))
                    {
                        TempData["Error"] = "An error occurred while submitting your claim. Please try again.";
                        return RedirectToAction("ClaimHistory");
                    }

                    // Check file size (5MB limit)
                    if (supportingDocs.Length > 5 * 1024 * 1024)
                    {
                        TempData["Error"] = "An error occurred while submitting your claim. Please try again.";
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

                // If this is a resubmission, get the original claim's file path
                if (resubmitClaimId.HasValue && string.IsNullOrEmpty(filePath))
                {
                    var originalClaim = await _context.Claims.FindAsync(resubmitClaimId.Value);
                    filePath = originalClaim?.SupportingDocPath;
                }

                // If no file path is available, use a default value
                if (string.IsNullOrEmpty(filePath))
                {
                    filePath = "/uploads/no-document.pdf";
                }

                var claim = new Claim
                {
                    LecturerId = lecturer.LecturerId,
                    HoursWorked = hours,
                    Subject = subject,
                    Comments = comments ?? "",
                    SupportingDocPath = filePath,
                    Total = hours * lecturer.HourlyRate,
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
        public IActionResult ClaimHistory()
        {
            //get lecturer's claims
            var lecturer = _context.Lecturers.FirstOrDefault();
            var claims = _context.Claims
                .Where(c => c.LecturerId == lecturer.LecturerId)
                .OrderByDescending(c => c.DateSubmitted)
                .ToList();

            return View(claims);
        }

        //-------------------------------------------------------------------------------------------------------
        //this method shows rejection details for a specific claim
        public async Task<IActionResult> LecturerReviewRejection(int id)
        {
            //fetch rejected claim details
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

//----------------------------------------------------------------------EOF----------------------------------------------------------------------

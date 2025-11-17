using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ST10434135_PROG6212_POE.Data;
using ST10434135_PROG6212_POE.Filters;
using ST10434135_PROG6212_POE.Models;
using ST10434135_PROG6212_POE.Services;

namespace ST10434135_PROG6212_POE.Controllers
{
    [AuthorizeRole(UserRole.HR)]
    public class HRController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly AuthenticationService _authService;
        private readonly InvoiceService _invoiceService;

        //-------------------------------------------------------------------------------------------------------
        //constructor initializes HR controller with database access, authentication, and invoice services
        public HRController(ApplicationDbContext context, AuthenticationService authService, InvoiceService invoiceService)
        {
            _context = context;
            _authService = authService;
            _invoiceService = invoiceService;
        }

        //-------------------------------------------------------------------------------------------------------
        //this method displays HR dashboard with user statistics and system overview
        public async Task<IActionResult> Dashboard()
        {
            var userName = HttpContext.Session.GetString("UserName");

            var totalUsers = await _context.Users.CountAsync();
            var activeUsers = await _context.Users.CountAsync(u => u.IsActive);
            var recentUsers = await _context.Users
                .OrderByDescending(u => u.CreatedDate)
                .Take(5)
                .ToListAsync();

            // Get payment statistics
            var totalClaims = await _context.Claims.CountAsync();
            var approvedClaims = await _context.Claims.CountAsync(c => c.Status == "Approved");
            var paidClaims = await _context.Claims.CountAsync(c => c.Status == "Paid");

            // Get user statistics by role
            var userStats = new
            {
                Lecturers = await _context.Users.CountAsync(u => u.Role == UserRole.Lecturer),
                Coordinators = await _context.Users.CountAsync(u => u.Role == UserRole.Coordinator),
                Managers = await _context.Users.CountAsync(u => u.Role == UserRole.Manager),
                HRAdmins = await _context.Users.CountAsync(u => u.Role == UserRole.HR)
            };

            // Get payment statistics
            var paymentStats = new
            {
                ApprovedClaims = approvedClaims,
                PaidClaims = paidClaims,
                PendingPayment = approvedClaims,
                TotalPaidAmount = await _context.Claims
                    .Where(c => c.Status == "Paid")
                    .SumAsync(c => c.Total)
            };

            ViewBag.TotalUsers = totalUsers;
            ViewBag.ActiveUsers = activeUsers;
            ViewBag.RecentUsers = recentUsers;
            ViewBag.UserName = userName;
            ViewBag.UserStats = userStats;
            ViewBag.PaymentStats = paymentStats;

            return View();
        }

        //-------------------------------------------------------------------------------------------------------
        //this method displays all users in the system for management purposes
        public async Task<IActionResult> ManageUsers()
        {
            var users = await _context.Users.OrderBy(u => u.FullName).ToListAsync();
            return View(users);
        }

        //-------------------------------------------------------------------------------------------------------
        //this method displays approved claims for payment processing
        public async Task<IActionResult> ProcessPayments()
        {
            var approvedClaims = await _context.Claims
                .Include(c => c.Lecturer)
                .Where(c => c.Status == "Approved")
                .OrderBy(c => c.Lecturer.FullName)
                .ThenByDescending(c => c.DateSubmitted)
                .ToListAsync();

            return View(approvedClaims);
        }

        //-------------------------------------------------------------------------------------------------------
        //this method displays payment history of all processed claims
        public async Task<IActionResult> PaymentHistory()
        {
            var paidClaims = await _context.Claims
                .Include(c => c.Lecturer)
                .Where(c => c.Status == "Paid")
                .OrderByDescending(c => c.DatePaid)
                .ToListAsync();

            return View(paidClaims);
        }

        //-------------------------------------------------------------------------------------------------------
        //this method displays invoice management interface
        public async Task<IActionResult> ManageInvoices()
        {
            var invoices = await _invoiceService.GetInvoicesAsync();
            return View(invoices);
        }

        //-------------------------------------------------------------------------------------------------------
        //this method displays invoice details for a specific invoice
        public async Task<IActionResult> InvoiceDetails(int id)
        {
            var invoice = await _invoiceService.GetInvoiceByIdAsync(id);
            if (invoice == null)
                return NotFound();

            return View(invoice);
        }

        //-------------------------------------------------------------------------------------------------------
        //this method displays the user creation form
        [HttpGet]
        public IActionResult CreateUser()
        {
            return View();
        }

        //-------------------------------------------------------------------------------------------------------
        //this method processes new user creation with validation and role assignment
        [HttpPost]
        public async Task<IActionResult> CreateUser(UserRegistrationViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var success = await _authService.CreateUserAsync(model);

            if (!success)
            {
                ModelState.AddModelError("", "Username or email already exists.");
                return View(model);
            }

            TempData["Success"] = "User created successfully!";
            return RedirectToAction("ManageUsers");
        }

        //-------------------------------------------------------------------------------------------------------
        //this method processes payment for selected approved claims
        [HttpPost]
        public async Task<IActionResult> ProcessClaimPayments([FromBody] List<int> claimIds)
        {
            try
            {
                var success = await _invoiceService.ProcessPaymentAsync(claimIds);

                if (success)
                    return Json(new { success = true, message = "Claims marked as paid successfully." });
                else
                    return Json(new { success = false, message = "No eligible claims found for payment." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error processing payments: " + ex.Message });
            }
        }

        //-------------------------------------------------------------------------------------------------------
        //this method generates invoices for a specified period
        [HttpPost]
        public async Task<IActionResult> GenerateInvoices([FromBody] InvoicePeriodRequest request)
        {
            try
            {
                var invoices = await _invoiceService.GenerateInvoicesAsync(request.StartDate, request.EndDate);

                return Json(new
                {
                    success = true,
                    message = $"Generated {invoices.Count} invoices for period {request.StartDate:yyyy-MM-dd} to {request.EndDate:yyyy-MM-dd}",
                    invoiceCount = invoices.Count
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error generating invoices: " + ex.Message });
            }
        }

        //-------------------------------------------------------------------------------------------------------
        //this method updates user details including role, hourly rate, and active status
        [HttpPost]
        public async Task<IActionResult> UpdateUser([FromBody] UpdateUserRequest request)
        {
            try
            {
                var user = await _context.Users.FindAsync(request.UserId);
                if (user == null || user.Username == "hr")
                    return Json(new { success = false, message = "User not found or cannot be modified." });

                // Update role if provided
                if (request.Role.HasValue)
                    user.Role = (UserRole)request.Role.Value;

                // Update hourly rate if provided and user is a lecturer
                if (request.HourlyRate.HasValue)
                    user.HourlyRate = user.Role == UserRole.Lecturer ? request.HourlyRate.Value : 0;

                // Update active status if provided
                if (request.IsActive.HasValue)
                    user.IsActive = request.IsActive.Value;

                await _context.SaveChangesAsync();

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        //-------------------------------------------------------------------------------------------------------
        //this method soft deletes a user by setting their active status to false
        [HttpPost]
        public async Task<IActionResult> DeleteUser(int userId)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null || user.Username == "hr")
                return Json(new { success = false, message = "Cannot delete HR user or user not found." });

            user.IsActive = false; // Soft delete
            await _context.SaveChangesAsync();

            return Json(new { success = true });
        }

        //-------------------------------------------------------------------------------------------------------
        //this method generates and downloads HTML invoice that users can print to PDF from browser
        [HttpGet]
        public async Task<IActionResult> DownloadInvoicePdf(int id)
        {
            try
            {
                var htmlToPdfService = new HtmlToPdfService(_context);
                var htmlContent = await htmlToPdfService.GenerateInvoiceHtmlAsync(id);

                var invoice = await _context.Invoices.FindAsync(id);
                var fileName = $"Invoice_{invoice?.InvoiceNumber}_{DateTime.Now:yyyyMMdd}.html";

                var bytes = System.Text.Encoding.UTF8.GetBytes(htmlContent);
                return File(bytes, "text/html", fileName);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error generating invoice: " + ex.Message;
                return RedirectToAction("ManageInvoices");
            }
        }

        //-------------------------------------------------------------------------------------------------------
        //this method generates and downloads HTML payment report that users can print to PDF from browser
        [HttpPost]
        public async Task<IActionResult> DownloadPaymentReport([FromBody] PaymentReportRequest request)
        {
            try
            {
                var htmlToPdfService = new HtmlToPdfService(_context);
                var htmlContent = await htmlToPdfService.GeneratePaymentReportHtmlAsync(request.StartDate, request.EndDate);

                var fileName = $"PaymentReport_{request.StartDate:yyyyMMdd}_{request.EndDate:yyyyMMdd}.html";

                var bytes = System.Text.Encoding.UTF8.GetBytes(htmlContent);
                return File(bytes, "text/html", fileName);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error generating HTML report: " + ex.Message });
            }
        }

        //-------------------------------------------------------------------------------------------------------
        //helper class for payment report requests
        public class PaymentReportRequest
        {
            public DateTime StartDate { get; set; }
            public DateTime EndDate { get; set; }
        }

        //-------------------------------------------------------------------------------------------------------
        //helper class for lecturer report requests
        public class LecturerReportRequest
        {
            public int LecturerId { get; set; }
            public DateTime StartDate { get; set; }
            public DateTime EndDate { get; set; }
        }

        //-------------------------------------------------------------------------------------------------------
        //helper class for handling user update requests from frontend
        public class UpdateUserRequest
        {
            public int UserId { get; set; }
            public int? Role { get; set; }
            public decimal? HourlyRate { get; set; }
            public bool? IsActive { get; set; }
        }

        //-------------------------------------------------------------------------------------------------------
        //helper class for handling invoice period requests from frontend
        public class InvoicePeriodRequest
        {
            public DateTime StartDate { get; set; }
            public DateTime EndDate { get; set; }
        }
    }
}

//----------------------------------------------------------------------EOF----------------------------------------------------------------------
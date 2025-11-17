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

        //-------------------------------------------------------------------------------------------------------
        //constructor initializes HR controller with database access and authentication service
        public HRController(ApplicationDbContext context, AuthenticationService authService)
        {
            _context = context;
            _authService = authService;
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

            // Get user statistics by role
            var userStats = new
            {
                Lecturers = await _context.Users.CountAsync(u => u.Role == UserRole.Lecturer),
                Coordinators = await _context.Users.CountAsync(u => u.Role == UserRole.Coordinator),
                Managers = await _context.Users.CountAsync(u => u.Role == UserRole.Manager),
                HRAdmins = await _context.Users.CountAsync(u => u.Role == UserRole.HR)
            };

            ViewBag.TotalUsers = totalUsers;
            ViewBag.ActiveUsers = activeUsers;
            ViewBag.RecentUsers = recentUsers;
            ViewBag.UserName = userName;
            ViewBag.UserStats = userStats;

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
}

//----------------------------------------------------------------------EOF----------------------------------------------------------------------
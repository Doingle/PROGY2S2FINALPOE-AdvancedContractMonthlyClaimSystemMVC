using Microsoft.AspNetCore.Mvc;
using ST10434135_PROG6212_POE.Models;
using ST10434135_PROG6212_POE.Services;

namespace ST10434135_PROG6212_POE.Controllers
{
    public class UserAccountController : Controller
    {
        private readonly AuthenticationService _authService;

        //-------------------------------------------------------------------------------------------------------
        //constructor initializes user account controller with authentication service
        public UserAccountController(AuthenticationService authService)
        {
            _authService = authService;
        }

        //-------------------------------------------------------------------------------------------------------
        //this method displays the login form and clears any existing session data
        [HttpGet]
        public IActionResult Login()
        {
            // Clear session if user is already logged in
            HttpContext.Session.Clear();
            return View();
        }

        //-------------------------------------------------------------------------------------------------------
        //this method processes login attempts and redirects users to role-specific dashboards
        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _authService.AuthenticateAsync(model.Username, model.Password);
            
            if (user == null)
            {
                ViewBag.ErrorMessage = "Invalid username or password.";
                return View(model);
            }

            // Set session variables for user tracking
            HttpContext.Session.SetInt32("UserId", user.UserId);
            HttpContext.Session.SetString("UserRole", user.Role.ToString());
            HttpContext.Session.SetString("UserName", user.FullName);

            // Redirect based on user role to appropriate dashboard
            return user.Role switch
            {
                UserRole.Lecturer => RedirectToAction("Dashboard", "Lecturer"),
                UserRole.Coordinator => RedirectToAction("Dashboard", "Coordinator"),
                UserRole.Manager => RedirectToAction("Dashboard", "Manager"),
                UserRole.HR => RedirectToAction("Dashboard", "HR"),
                _ => RedirectToAction("Login")
            };
        }

        //-------------------------------------------------------------------------------------------------------
        //this method logs out the current user by clearing session data
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}

//----------------------------------------------------------------------EOF----------------------------------------------------------------------

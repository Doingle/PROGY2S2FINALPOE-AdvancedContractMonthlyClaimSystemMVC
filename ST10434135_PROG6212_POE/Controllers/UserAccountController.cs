using Microsoft.AspNetCore.Mvc;
using ST10434135_PROG6212_POE.Models;

namespace ST10434135_PROG6212_POE.Controllers
{
    public class UserAccountController : Controller
    {
        // GET: Login
        //-------------------------------------------------------------------------------------------------------
        //this method displays the login form for user authentication demonstrtion
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        // POST: Login
        //-------------------------------------------------------------------------------------------------------
        //this method processes login attempt and redirects to appropriate dashboard
        [HttpPost]
        public IActionResult Login(LoginViewModel model)
        {
            //validate model state
            if (!ModelState.IsValid)
                return View(model);

            //normalize credentials
            string username = model.Username.Trim().ToLower();
            string password = model.Password.Trim();

            //verify password - !!!!basic functionality, for the sole purpose of showcasing login page!!!!
            if (password != "12345")
            {
                ViewBag.ErrorMessage = "Invalid password. please use password 12345 to view login showcase";
                return View(model);
            }

            //switch case to send the users to thier respective dashboard based on their account type for the login username
            switch (username)
            {
                case "lecturer":
                    return RedirectToAction("Dashboard", "Lecturer");

                case "manager":
                    return RedirectToAction("Dashboard", "Manager");

                case "coordinator":
                    return RedirectToAction("Dashboard", "Coordinator");

                default:
                    ViewBag.ErrorMessage = "Invalid username. Use: Lecturer, Manager, or Coordinator to view full web app functionality";
                    return View(model);
            }
        }
    }
}


//----------------------------------------------------------------------EOF----------------------------------------------------------------------

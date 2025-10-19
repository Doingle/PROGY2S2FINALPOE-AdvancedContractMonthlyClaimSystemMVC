using Microsoft.AspNetCore.Mvc;
using ST10434135_PROG6212_POE.Models;

namespace ST10434135_PROG6212_POE.Controllers
{
    public class UserAccountController : Controller
    {
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            string username = model.Username.Trim().ToLower();
            string password = model.Password.Trim();

            if (password != "12345")
            {
                ViewBag.ErrorMessage = "Invalid password. Please try again.";
                return View(model);
            }

            // Determine which dashboard to redirect to
            switch (username)
            {
                case "lecturer":
                    return RedirectToAction("Dashboard", "Lecturer");

                case "manager":
                    return RedirectToAction("Dashboard", "Manager");

                case "coordinator":
                    return RedirectToAction("Dashboard", "Coordinator");

                default:
                    ViewBag.ErrorMessage = "Invalid username. Use: Lecturer, Manager, or Coordinator.";
                    return View(model);
            }
        }
    }
}

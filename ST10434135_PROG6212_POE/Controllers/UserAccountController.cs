using Microsoft.AspNetCore.Mvc;

namespace ST10434135_PROG6212_POE.Controllers
{
    //Basic setup of the UserAccountController to handle user login functionality GUI showcase only.
    public class UserAccountController : Controller
    {
        
        public IActionResult Login()
        {
            return View();
        }

    }

    }

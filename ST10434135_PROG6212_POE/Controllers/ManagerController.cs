using Microsoft.AspNetCore.Mvc;

namespace ST10434135_PROG6212_POE.Controllers
{
    public class ManagerController : Controller
    {
        public IActionResult Dashboard()
        {
            return View();
        }

        public IActionResult ClaimReview()
        {
            return View();
        }

        public IActionResult ManagerClaimDetails()
        {
            return View();
        }

        public IActionResult ManagerRejectClaim()
        {
            return View();
        }

    }
}

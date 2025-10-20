using Microsoft.AspNetCore.Mvc;

namespace ST10434135_PROG6212_POE.Controllers
{
    public class CoordinatorController : Controller
    {
        public IActionResult Dashboard()
        {
            return View();
        }

        public IActionResult ClaimReview()
        {
            return View();
        }

        // GET: /Coordinator/RejectClaim
        public IActionResult CoordinatorRejectClaim()
        {
            return View();
        }
    }
}

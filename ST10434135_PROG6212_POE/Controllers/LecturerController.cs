using Microsoft.AspNetCore.Mvc;

namespace ST10434135_PROG6212_POE.Controllers

//basic controller skeloton so GUI pages are reachable
{
    public class LecturerController : Controller
    {
        
        public IActionResult Dashboard()
        {
            return View();
        }
        
        public IActionResult CreateClaim()
        {
            return View();
        }

        public IActionResult ClaimHistory()
        {
            return View();
        }
        public IActionResult LecturerReviewRejection()
        {
            return View();
        }

    }
}

using Microsoft.AspNetCore.Mvc;

namespace TravelManagementApp.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            if (HttpContext.Session.GetString("Role") == null)
                return RedirectToAction("Login", "Account");

            return View();
        }
    }
}

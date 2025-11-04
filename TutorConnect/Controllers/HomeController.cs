using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TutorConnect.Models;

namespace TutorConnect.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        public IActionResult Index()
        {
            // Check if the user is logged in
            string userRole = HttpContext.Session.GetString("UserRole");

            if (!string.IsNullOrEmpty(userRole))
            {
                // Redirect based on role
                return userRole switch
                {
                    "Admin" => RedirectToAction("Dashboard", "Admin"),
                    "Tutor" => RedirectToAction("Dashboard", "Tutor"),
                    "Student" => RedirectToAction("Dashboard", "Student"),
                    _ => View()
                };
            }

            // Not logged in → show default home page
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}

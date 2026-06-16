using System.Diagnostics;
using EduTaskVLE.Models;
using Microsoft.AspNetCore.Mvc;

namespace EduTaskVLE.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        // ✅ No [Authorize] — anyone can access the homepage
        public IActionResult Index()
        {
            // ✅ If already logged in, redirect to their dashboard
            if (User.Identity!.IsAuthenticated)
            {
                if (User.IsInRole("Admin"))
                    return RedirectToAction("Index", "AdminDashboard");
                else if (User.IsInRole("Teacher"))
                    return RedirectToAction("Index", "TeacherDashboard");
                else
                    return RedirectToAction("Index", "StudentDashboard");
            }

            // ✅ Not logged in — show homepage
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}
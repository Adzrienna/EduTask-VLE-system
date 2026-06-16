using EduTaskVLE.Data;
using EduTaskVLE.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduTaskVLE.Controllers
{
    [Authorize(Roles = "Teacher")]
    public class TeacherDashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public TeacherDashboardController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            // Recent Homework
            var recentHomework = _context.Homework
                .OrderByDescending(h => h.Id)
                .Take(5)
                .ToList();

            // Recent Notes
            var recentNotes = _context.Notes
                .OrderByDescending(n => n.Id)
                .Take(5)
                .ToList();

            // Recent Quizzes
            var recentQuizzes = _context.Quizzes
                .Include(q => q.Class)
                .OrderByDescending(q => q.Id)
                .Take(5)
                .ToList();

            // Recent Announcements
            var recentAnnouncements = _context.Announcements
                .Include(a => a.Class)
                .OrderByDescending(a => a.CreatedAt)
                .Take(5)
                .ToList();

            var viewModel = new TeacherDashboardViewModel
            {
                FullName = user!.FullName,

                // Summary Cards
                TotalHomework = _context.Homework.Count(),
                TotalNotes = _context.Notes.Count(),
                TotalQuizzes = _context.Quizzes.Count(),
                TotalAnnouncements = _context.Announcements.Count(),

                // Recent Sections
                RecentHomework = recentHomework,
                RecentNotes = recentNotes,
                RecentQuizzes = recentQuizzes,
                RecentAnnouncements = recentAnnouncements
            };

            return View(viewModel);
        }
    }
}
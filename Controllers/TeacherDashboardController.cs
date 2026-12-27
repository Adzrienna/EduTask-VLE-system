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
            if (user == null) return RedirectToAction("Login", "Account");

            var teacherId = user.Id;

            // Everything a teacher owns is reached through their allocations
            var myAllocationIds = await _context.SubjectAllocations
                .Where(a => a.TeacherId == teacherId)
                .Select(a => a.Id)
                .ToListAsync();

            var homeworkQuery = _context.Homework
                .Where(h => h.SubjectAllocationId != null
                    && myAllocationIds.Contains(h.SubjectAllocationId.Value));

            var notesQuery = _context.Notes
                .Where(n => n.SubjectAllocationId != null
                    && myAllocationIds.Contains(n.SubjectAllocationId.Value));

            var viewModel = new TeacherDashboardViewModel
            {
                FullName = user.FullName,

                TotalHomework = await homeworkQuery.CountAsync(),
                TotalNotes = await notesQuery.CountAsync(),
                TotalQuizzes = await _context.Quizzes
                    .CountAsync(q => q.CreatedById == teacherId),
                TotalAnnouncements = await _context.Announcements
                    .CountAsync(a => a.PostedById == teacherId),

                RecentHomework = await homeworkQuery
                    .Include(h => h.Class)
                    .OrderByDescending(h => h.Id)
                    .Take(5)
                    .ToListAsync(),

                RecentNotes = await notesQuery
                    .Include(n => n.Class)
                    .OrderByDescending(n => n.Id)
                    .Take(5)
                    .ToListAsync(),

                RecentQuizzes = await _context.Quizzes
                    .Where(q => q.CreatedById == teacherId)
                    .Include(q => q.Class)
                    .Include(q => q.Attempts)
                    .OrderByDescending(q => q.Id)
                    .Take(5)
                    .ToListAsync(),

                RecentAnnouncements = await _context.Announcements
                    .Where(a => a.PostedById == teacherId)
                    .Include(a => a.Class)
                    .OrderByDescending(a => a.CreatedAt)
                    .Take(5)
                    .ToListAsync()
            };

            return View(viewModel);
        }

        // GET: TeacherDashboard/MyClasses
        public async Task<IActionResult> MyClasses()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var allocations = await _context.SubjectAllocations
                .Where(a => a.TeacherId == user.Id)
                .Include(a => a.Subject)
                .Include(a => a.Class)
                    .ThenInclude(c => c!.Enrollments)
                        .ThenInclude(e => e.Student)
                .OrderBy(a => a.Class!.FormLevel)
                .ThenBy(a => a.Class!.ClassName)
                .ThenBy(a => a.Subject!.Name)
                .ToListAsync();

            ViewBag.TeacherName = user.FullName;
            return View(allocations);
        }
    }
}
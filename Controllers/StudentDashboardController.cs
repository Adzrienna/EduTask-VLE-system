using EduTaskVLE.Data;
using EduTaskVLE.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduTaskVLE.Controllers
{
    [Authorize(Roles = "Student")]
    public class StudentDashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public StudentDashboardController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }
        // Student only sees content from their enrolled classes
        // Not all homework/notes in the system
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            //  Get classes this student is enrolled in
            var enrolledClassIds = await _context.ClassEnrollments
                .Where(e => e.StudentId == user!.Id)
                .Select(e => e.ClassId)
                .ToListAsync();

            //  Only show homework from enrolled classes
            var upcomingHomework = await _context.Homework
                .Where(h => h.ClassId != null
                    && enrolledClassIds.Contains(h.ClassId.Value)
                    && h.DueDate >= DateTime.Today)
                .Include(h => h.Class)
                    .ThenInclude(c => c!.Subject)
                .OrderBy(h => h.DueDate)
                .Take(5)
                .ToListAsync();

            //  Only show notes from enrolled classes
            var recentNotes = await _context.Notes
                .Where(n => n.ClassId != null
                    && enrolledClassIds.Contains(n.ClassId.Value))
                .Include(n => n.Class)
                    .ThenInclude(c => c!.Subject)
                .OrderByDescending(n => n.Id)
                .Take(5)
                .ToListAsync();

            //  Get enrolled classes with subject info
            var enrolledClasses = await _context.ClassEnrollments
                .Where(e => e.StudentId == user!.Id)
                .Include(e => e.Class)
                    .ThenInclude(c => c!.Subject)
                .ToListAsync();

            var recentAnnouncements = await _context.Announcements
                    .Where(a => a.IsActive && (
                    a.Type == "School" ||
                    a.Type == "System" ||
                    (a.Type == "Class" && a.ClassId != null
                    && enrolledClassIds.Contains(a.ClassId.Value))
                 ))
                .OrderByDescending(a => a.CreatedAt)
                .Take(3)
                .ToListAsync();
            
            var totalQuizzes = await _context.Quizzes
            .Where(q => q.ClassId != null
                && enrolledClassIds.Contains(q.ClassId.Value))
            .CountAsync();

            var recentQuizzes = await _context.Quizzes
                .Where(q => q.ClassId != null
                    && enrolledClassIds.Contains(q.ClassId.Value))
                .Include(q => q.Class)
                .OrderByDescending(q => q.Id)
                .Take(5)
                .ToListAsync();


            var viewModel = new StudentDashboardViewModel
            {
                FullName = user!.FullName,
                TotalHomework = upcomingHomework.Count,
                TotalNotes = recentNotes.Count,
                UpcomingHomework = upcomingHomework,
                RecentNotes = recentNotes,
                EnrolledClasses = enrolledClasses,
                TotalAnnouncements = recentAnnouncements.Count,
                RecentAnnouncements = recentAnnouncements,
                RecentQuizzes = recentQuizzes,   
                TotalQuizzes = totalQuizzes
            };

            return View(viewModel);
        }
    }
}
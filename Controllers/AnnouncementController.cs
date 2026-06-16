using EduTaskVLE.Data;
using EduTaskVLE.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduTaskVLE.Controllers
{
    [Authorize]
    public class AnnouncementController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AnnouncementController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Announcement
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            List<Announcement> announcements;

            if (User.IsInRole("Admin"))
            {
                // ✅ Admin sees all announcements
                announcements = await _context.Announcements
                    .Include(a => a.PostedBy)
                    .Include(a => a.Class)
                    .OrderByDescending(a => a.CreatedAt)
                    .ToListAsync();
            }
            else if (User.IsInRole("Teacher"))
            {
                // ✅ Teacher sees school + system + their own class announcements
                var teacherClassIds = await _context.Classes
                    .Where(c => c.TeacherId == user!.Id)
                    .Select(c => c.Id)
                    .ToListAsync();

                announcements = await _context.Announcements
                    .Include(a => a.PostedBy)
                    .Include(a => a.Class)
                    .Where(a => a.IsActive && (
                        a.Type == "School" ||
                        a.Type == "System" ||
                        (a.Type == "Class" && a.ClassId != null
                            && teacherClassIds.Contains(a.ClassId.Value))
                    ))
                    .OrderByDescending(a => a.CreatedAt)
                    .ToListAsync();
            }
            else
            {
                // ✅ Student sees school + system + class announcements for enrolled classes
                var enrolledClassIds = await _context.ClassEnrollments
                    .Where(e => e.StudentId == user!.Id)
                    .Select(e => e.ClassId)
                    .ToListAsync();

                announcements = await _context.Announcements
                    .Include(a => a.PostedBy)
                    .Include(a => a.Class)
                    .Where(a => a.IsActive && (
                        a.Type == "School" ||
                        a.Type == "System" ||
                        (a.Type == "Class" && a.ClassId != null
                            && enrolledClassIds.Contains(a.ClassId.Value))
                    ))
                    .OrderByDescending(a => a.CreatedAt)
                    .ToListAsync();
            }

            return View(announcements);
        }

        // GET: Announcement/Create
        [Authorize(Roles = "Teacher,Admin")]
        public async Task<IActionResult> Create()
        {
            var user = await _userManager.GetUserAsync(User);

            if (User.IsInRole("Teacher"))
            {
                var classes = await _context.Classes
                    .Where(c => c.TeacherId == user!.Id)
                    .Include(c => c.Subject)
                    .ToListAsync();
                ViewBag.Classes = classes;
            }

            return View();
        }

        // POST: Announcement/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher,Admin")]
        public async Task<IActionResult> Create(Announcement announcement)
        {
            var user = await _userManager.GetUserAsync(User);

            ModelState.Remove("PostedById");
            ModelState.Remove("PostedBy");
            ModelState.Remove("Class");

            // ✅ Teachers can only post Class or School type
            if (User.IsInRole("Teacher") && announcement.Type == "System")
            {
                ModelState.AddModelError("Type",
                    "Teachers cannot post System announcements.");
            }

            if (ModelState.IsValid)
            {
                announcement.PostedById = user!.Id;
                announcement.CreatedAt = DateTime.Now;

                // ✅ If not Class type, clear ClassId
                if (announcement.Type != "Class")
                    announcement.ClassId = null;

                _context.Announcements.Add(announcement);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Announcement posted successfully!";
                return RedirectToAction(nameof(Index));
            }

            if (User.IsInRole("Teacher"))
            {
                var classes = await _context.Classes
                    .Where(c => c.TeacherId == user!.Id)
                    .Include(c => c.Subject)
                    .ToListAsync();
                ViewBag.Classes = classes;
            }

            return View(announcement);
        }

        // GET: Announcement/Edit/5
        [Authorize(Roles = "Teacher,Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var announcement = await _context.Announcements.FindAsync(id);
            if (announcement == null) return NotFound();

            var user = await _userManager.GetUserAsync(User);

            // ✅ Teacher can only edit their own announcements
            if (User.IsInRole("Teacher") && announcement.PostedById != user!.Id)
                return Forbid();

            if (User.IsInRole("Teacher"))
            {
                var classes = await _context.Classes
                    .Where(c => c.TeacherId == user!.Id)
                    .Include(c => c.Subject)
                    .ToListAsync();
                ViewBag.Classes = classes;
            }

            return View(announcement);
        }

        // POST: Announcement/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher,Admin")]
        public async Task<IActionResult> Edit(int id, Announcement announcement)
        {
            if (id != announcement.Id) return NotFound();

            var user = await _userManager.GetUserAsync(User);

            ModelState.Remove("PostedById");
            ModelState.Remove("PostedBy");
            ModelState.Remove("Class");

            if (ModelState.IsValid)
            {
                var existing = await _context.Announcements.FindAsync(id);
                if (existing == null) return NotFound();

                existing.Title = announcement.Title;
                existing.Content = announcement.Content;
                existing.Type = announcement.Type;
                existing.IsActive = announcement.IsActive;
                existing.ClassId = announcement.Type == "Class"
                    ? announcement.ClassId : null;

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Announcement updated successfully!";
                return RedirectToAction(nameof(Index));
            }

            if (User.IsInRole("Teacher"))
            {
                var classes = await _context.Classes
                    .Where(c => c.TeacherId == user!.Id)
                    .Include(c => c.Subject)
                    .ToListAsync();
                ViewBag.Classes = classes;
            }

            return View(announcement);
        }

        // POST: Announcement/ToggleActive
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher,Admin")]
        public async Task<IActionResult> ToggleActive(int id)
        {
            var announcement = await _context.Announcements.FindAsync(id);
            if (announcement == null) return NotFound();

            announcement.IsActive = !announcement.IsActive;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = announcement.IsActive
                ? "Announcement activated." : "Announcement deactivated.";
            return RedirectToAction(nameof(Index));
        }

        // POST: Announcement/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher,Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var announcement = await _context.Announcements.FindAsync(id);
            if (announcement == null) return NotFound();

            var user = await _userManager.GetUserAsync(User);

            // ✅ Teacher can only delete their own
            if (User.IsInRole("Teacher") && announcement.PostedById != user!.Id)
                return Forbid();

            _context.Announcements.Remove(announcement);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Announcement deleted.";
            return RedirectToAction(nameof(Index));
        }
    }
}
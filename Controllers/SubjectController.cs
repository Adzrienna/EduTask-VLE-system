using EduTaskVLE.Data;
using EduTaskVLE.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduTaskVLE.Controllers
{
    [Authorize(Roles = "Teacher")]
    public class SubjectController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public SubjectController(ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Subject
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            List<Subject> subjects;

            if (User.IsInRole("Admin"))
            {
                // Admin sees all subjects
                subjects = await _context.Subjects
                    .Include(s => s.Teacher)
                    .Include(s => s.Classes)
                    .ToListAsync();
            }
            else
            {
                // Teacher sees only their subjects
                subjects = await _context.Subjects
                    .Where(s => s.TeacherId == user!.Id)
                    .Include(s => s.Classes)
                    .ToListAsync();
            }

            return View(subjects);
        }

        // GET: Subject/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Subject/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Subject subject)
        {
            var user = await _userManager.GetUserAsync(User);

            ModelState.Remove("TeacherId");
            ModelState.Remove("Teacher");
            ModelState.Remove("Classes");

            if (ModelState.IsValid)
            {
                subject.TeacherId = user!.Id;
                _context.Subjects.Add(subject);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Subject created successfully.";
                return RedirectToAction(nameof(Index));
            }

            return View(subject);
        }

        // GET: Subject/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var subject = await _context.Subjects.FindAsync(id);
            if (subject == null) return NotFound();
            return View(subject);
        }

        // POST: Subject/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Subject subject)
        {
            if (id != subject.Id) return NotFound();

            ModelState.Remove("TeacherId");
            ModelState.Remove("Teacher");
            ModelState.Remove("Classes");

            if (ModelState.IsValid)
            {
                var existing = await _context.Subjects.FindAsync(id);
                if (existing == null) return NotFound();

                existing.Name = subject.Name;
                existing.Description = subject.Description;

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Subject updated successfully.";
                return RedirectToAction(nameof(Index));
            }

            return View(subject);
        }

        // GET: Subject/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var subject = await _context.Subjects
                .Include(s => s.Classes)
                .FirstOrDefaultAsync(s => s.Id == id);
            if (subject == null) return NotFound();
            return View(subject);
        }

        // POST: Subject/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var subject = await _context.Subjects.FindAsync(id);
            if (subject == null) return NotFound();

            _context.Subjects.Remove(subject);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Subject deleted successfully.";
            return RedirectToAction(nameof(Index));
        }
    }
}
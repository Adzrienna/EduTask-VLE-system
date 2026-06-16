using EduTaskVLE.Data;
using EduTaskVLE.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduTaskVLE.Controllers
{
    [Authorize(Roles = "Teacher")]
    public class ClassController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ClassController(ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Class
        public async Task<IActionResult> Index(int? subjectId)
        {
            var user = await _userManager.GetUserAsync(User);

            var query = _context.Classes
                .Where(c => c.TeacherId == user!.Id)
                .Include(c => c.Subject)
                .Include(c => c.Enrollments)
                .AsQueryable();

           
            if (subjectId.HasValue)
            {
                query = query.Where(c => c.SubjectId == subjectId.Value);
                var subject = await _context.Subjects.FindAsync(subjectId.Value);
                ViewBag.SubjectName = subject?.Name;
                ViewBag.SubjectId = subjectId.Value;
            }

            var classes = await query.ToListAsync();
            return View(classes);
        }

        // GET: Class/Create
        public async Task<IActionResult> Create()
        {
            var user = await _userManager.GetUserAsync(User);

            //  Only show teacher's own subjects
            var subjects = User.IsInRole("Admin")
                ? await _context.Subjects.ToListAsync()
                : await _context.Subjects
                    .Where(s => s.TeacherId == user!.Id)
                    .ToListAsync();

            ViewBag.Subjects = subjects;
            return View();
        }

        // POST: Class/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> Create(Class cls)
        {
            var user = await _userManager.GetUserAsync(User);

            ModelState.Remove("TeacherId");
            ModelState.Remove("Teacher");
            ModelState.Remove("Subject");
            ModelState.Remove("Enrollments");
            ModelState.Remove("Homeworks");
            ModelState.Remove("Notes");

            //  Check for duplicate class name under same subject
            var duplicate = await _context.Classes
                .AnyAsync(c => c.SubjectId == cls.SubjectId
                    && c.ClassName.ToLower() == cls.ClassName.ToLower()
                    && c.TeacherId == user!.Id);

            if (duplicate)
            {
                ModelState.AddModelError("ClassName",
                    "A class with this name already exists for this subject.");
            }

            if (ModelState.IsValid)
            {
                cls.TeacherId = user!.Id;
                _context.Classes.Add(cls);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Class created successfully.";
                return RedirectToAction(nameof(Index));
            }

            var subjects = await _context.Subjects
                .Where(s => s.TeacherId == user!.Id)
                .ToListAsync();
            ViewBag.Subjects = subjects;
            return View(cls);
        }

        // GET: Class/ManageStudents/5
        public async Task<IActionResult> ManageStudents(int id)
        {
            var cls = await _context.Classes
                .Include(c => c.Subject)
                .Include(c => c.Enrollments)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (cls == null) return NotFound();

            // Get enrolled student IDs
            var enrolledIds = cls.Enrollments.Select(e => e.StudentId).ToList();

            //  Get all students
            var allStudents = await _userManager.GetUsersInRoleAsync("Student");

            ViewBag.Class = cls;
            ViewBag.EnrolledIds = enrolledIds;
            ViewBag.AllStudents = allStudents;

            return View();
        }

        // POST: Class/AddStudent
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddStudent(int classId, string studentId)
        {
            // Check if already enrolled
            var existing = await _context.ClassEnrollments
                .FirstOrDefaultAsync(e => e.ClassId == classId
                    && e.StudentId == studentId);

            if (existing == null)
            {
                _context.ClassEnrollments.Add(new ClassEnrollment
                {
                    ClassId = classId,
                    StudentId = studentId,
                    EnrolledAt = DateTime.Now
                });
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Student added successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = "Student is already enrolled.";
            }

            return RedirectToAction("ManageStudents", new { id = classId });
        }

        // POST: Class/RemoveStudent
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveStudent(int classId, string studentId)
        {
            var enrollment = await _context.ClassEnrollments
                .FirstOrDefaultAsync(e => e.ClassId == classId
                    && e.StudentId == studentId);

            if (enrollment != null)
            {
                _context.ClassEnrollments.Remove(enrollment);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Student removed successfully.";
            }

            return RedirectToAction("ManageStudents", new { id = classId });
        }

        // GET: Class/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var cls = await _context.Classes
                .Include(c => c.Subject)
                .Include(c => c.Enrollments)
                .FirstOrDefaultAsync(c => c.Id == id);
            if (cls == null) return NotFound();
            return View(cls);
        }

        // POST: Class/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var cls = await _context.Classes.FindAsync(id);
            if (cls == null) return NotFound();

            _context.Classes.Remove(cls);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Class deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

    }
}
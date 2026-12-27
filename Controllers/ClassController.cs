using EduTaskVLE.Data;
using EduTaskVLE.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduTaskVLE.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ClassController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ClassController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ─── LIST ─────────────────────────────────────────────────────

        public async Task<IActionResult> Index(int? formLevel)
        {
            var query = _context.Classes
                .Include(c => c.Enrollments)
                .Include(c => c.Allocations)
                .AsQueryable();

            if (formLevel.HasValue)
                query = query.Where(c => c.FormLevel == formLevel.Value);

            var classes = await query
                .OrderBy(c => c.FormLevel)
                .ThenBy(c => c.ClassName)
                .ToListAsync();

            ViewBag.SelectedForm = formLevel;
            return View(classes);
        }

        // ─── CREATE ───────────────────────────────────────────────────

        public IActionResult Create()
        {
            LoadLists();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            int FormLevel, string? StreamName, string? OtherStream)
        {
            var stream = (StreamName == "__other" ? OtherStream : StreamName)?.Trim();

            if (FormLevel < 1 || FormLevel > 6
                || string.IsNullOrWhiteSpace(stream) || stream.Length > 40)
            {
                TempData["ErrorMessage"] = "Choose a form and a class name.";
                LoadLists(FormLevel == 0 ? null : FormLevel, StreamName);
                return View();
            }

            var className = $"{FormLevel} {stream}";

            var duplicate = await _context.Classes.AnyAsync(c =>
                c.FormLevel == FormLevel && c.ClassName.ToLower() == className.ToLower());
            if (duplicate)
            {
                TempData["ErrorMessage"] = $"Class '{className}' already exists.";
                LoadLists(FormLevel, StreamName);
                return View();
            }

            _context.Classes.Add(new Class { ClassName = className, FormLevel = FormLevel });
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Class '{className}' created.";
            return RedirectToAction(nameof(Index));
        }

        // ─── EDIT ─────────────────────────────────────────────────────

        public async Task<IActionResult> Edit(int id)
        {
            var cls = await _context.Classes
                .Include(c => c.Enrollments)
                .FirstOrDefaultAsync(c => c.Id == id);
            if (cls == null) return NotFound();

            var prefix = cls.FormLevel + " ";
            var current = cls.ClassName.StartsWith(prefix)
                ? cls.ClassName.Substring(prefix.Length)
                : cls.ClassName;

            var inList = SchoolOptions.ClassStreams
                .Contains(current, StringComparer.OrdinalIgnoreCase);

            ViewBag.FormItems = SchoolOptions.FormItems(cls.FormLevel);
            ViewBag.StreamItems = SchoolOptions.StreamItems(inList ? current : "__other");
            ViewBag.OtherValue = inList ? "" : current;
            return View(cls);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id, int FormLevel, string? StreamName, string? OtherStream)
        {
            var cls = await _context.Classes
                .Include(c => c.Enrollments)
                .FirstOrDefaultAsync(c => c.Id == id);
            if (cls == null) return NotFound();

            var stream = (StreamName == "__other" ? OtherStream : StreamName)?.Trim();

            if (FormLevel < 1 || FormLevel > 6
                || string.IsNullOrWhiteSpace(stream) || stream.Length > 40)
            {
                TempData["ErrorMessage"] = "Choose a form and a class name.";
                return RedirectToAction(nameof(Edit), new { id });
            }

            if (cls.Enrollments.Any() && FormLevel != cls.FormLevel)
            {
                TempData["ErrorMessage"] =
                    "This class has students. Remove them before changing its form level.";
                return RedirectToAction(nameof(Edit), new { id });
            }

            var className = $"{FormLevel} {stream}";

            var duplicate = await _context.Classes.AnyAsync(c =>
                c.Id != id && c.FormLevel == FormLevel
                && c.ClassName.ToLower() == className.ToLower());
            if (duplicate)
            {
                TempData["ErrorMessage"] = $"Class '{className}' already exists.";
                return RedirectToAction(nameof(Edit), new { id });
            }

            cls.FormLevel = FormLevel;
            cls.ClassName = className;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Class updated to '{className}'.";
            return RedirectToAction(nameof(Index));
        }

        // ─── DELETE ───────────────────────────────────────────────────

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var cls = await _context.Classes
                .Include(c => c.Enrollments)
                .Include(c => c.Allocations)
                .FirstOrDefaultAsync(c => c.Id == id);
            if (cls == null) return NotFound();

            if (cls.Enrollments.Any())
            {
                TempData["ErrorMessage"] =
                    $"'{cls.ClassName}' still has {cls.Enrollments.Count} student(s). Remove them first.";
                return RedirectToAction(nameof(Index));
            }

            if (cls.Allocations.Any())
            {
                TempData["ErrorMessage"] =
                    $"'{cls.ClassName}' still has {cls.Allocations.Count} subject allocation(s). Remove them first.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                _context.Classes.Remove(cls);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Class '{cls.ClassName}' deleted.";
            }
            catch (DbUpdateException)
            {
                TempData["ErrorMessage"] =
                    $"'{cls.ClassName}' is still used by homework, notes or quizzes.";
            }

            return RedirectToAction(nameof(Index));
        }

        // ─── STUDENTS IN A CLASS (upgraded in Step 3) ────────────────

        public async Task<IActionResult> ManageStudents(int id)
        {
            var cls = await _context.Classes
                .Include(c => c.Enrollments)
                    .ThenInclude(e => e.Student)
                .FirstOrDefaultAsync(c => c.Id == id);
            if (cls == null) return NotFound();

            var students = await _userManager.GetUsersInRoleAsync("Student");

            ViewBag.Class = cls;
            ViewBag.EnrolledIds = cls.Enrollments.Select(e => e.StudentId).ToList();
            ViewBag.AllStudents = students.OrderBy(s => s.FullName).ToList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddStudent(int classId, string studentId)
        {
            var cls = await _context.Classes.FindAsync(classId);
            var student = await _userManager.FindByIdAsync(studentId);
            if (cls == null || student == null) return NotFound();

            // One class per student
            var current = await _context.ClassEnrollments
                .Include(e => e.Class)
                .FirstOrDefaultAsync(e => e.StudentId == studentId);

            if (current != null)
            {
                TempData["ErrorMessage"] = current.ClassId == classId
                    ? $"{student.FullName} is already in this class."
                    : $"{student.FullName} is already in {current.Class?.ClassName}. " +
                      "A student can only be in one class. Remove them from that class first.";
                return RedirectToAction("ManageStudents", new { id = classId });
            }

            // Form must match
            if (student.FormLevel.HasValue && student.FormLevel.Value != cls.FormLevel)
            {
                TempData["ErrorMessage"] =
                    $"{student.FullName} is Form {student.FormLevel}, but {cls.ClassName} is Form {cls.FormLevel}.";
                return RedirectToAction("ManageStudents", new { id = classId });
            }

            if (!student.FormLevel.HasValue)
            {
                student.FormLevel = cls.FormLevel;
                await _userManager.UpdateAsync(student);
            }

            _context.ClassEnrollments.Add(new ClassEnrollment
            {
                ClassId = classId,
                StudentId = studentId,
                EnrolledAt = DateTime.Now
            });
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"{student.FullName} added to {cls.ClassName}.";
            return RedirectToAction("ManageStudents", new { id = classId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveStudent(int classId, string studentId)
        {
            var enrollment = await _context.ClassEnrollments
                .FirstOrDefaultAsync(e => e.ClassId == classId && e.StudentId == studentId);

            if (enrollment != null)
            {
                _context.ClassEnrollments.Remove(enrollment);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Student removed from class.";
            }

            return RedirectToAction("ManageStudents", new { id = classId });
        }

        // ─── HELPER ───────────────────────────────────────────────────

        private void LoadLists(int? form = null, string? stream = null)
        {
            ViewBag.FormItems = SchoolOptions.FormItems(form);
            ViewBag.StreamItems = SchoolOptions.StreamItems(stream);
        }
    }
}
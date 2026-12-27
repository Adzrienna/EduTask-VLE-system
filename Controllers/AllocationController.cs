using EduTaskVLE.Data;
using EduTaskVLE.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace EduTaskVLE.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AllocationController : Controller
    {
        private const int PageSize = 20;

        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AllocationController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ─── LIST (filters + paging) ──────────────────────────────────

        public async Task<IActionResult> Index(
            int? formLevel, int? classId, string? teacherId, int? subjectId, int page = 1)
        {
            var query = _context.SubjectAllocations
                .Include(a => a.Class)
                .Include(a => a.Subject)
                .Include(a => a.Teacher)
                .AsQueryable();

            if (formLevel.HasValue)
                query = query.Where(a => a.Class!.FormLevel == formLevel.Value);
            if (classId.HasValue)
                query = query.Where(a => a.ClassId == classId.Value);
            if (!string.IsNullOrEmpty(teacherId))
                query = query.Where(a => a.TeacherId == teacherId);
            if (subjectId.HasValue)
                query = query.Where(a => a.SubjectId == subjectId.Value);

            var total = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
            if (page < 1) page = 1;
            if (page > totalPages) page = totalPages;

            var items = await query
                .OrderBy(a => a.Class!.FormLevel)
                .ThenBy(a => a.Class!.ClassName)
                .ThenBy(a => a.Subject!.Name)
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

            ViewBag.FormItems = SchoolOptions.FormItems(formLevel);
            ViewBag.TeacherItems = await TeacherItems(teacherId, false);
            ViewBag.SubjectItems = await SubjectItems(subjectId);

            ViewBag.SelectedForm = formLevel;
            ViewBag.SelectedClass = classId;
            ViewBag.SelectedTeacher = teacherId;
            ViewBag.SelectedSubject = subjectId;
            ViewBag.Page = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.Total = total;

            if (classId.HasValue)
                ViewBag.ClassName = (await _context.Classes.FindAsync(classId.Value))?.ClassName;

            return View(items);
        }

        // ─── CREATE (one subject + teacher → many classes) ───────────

        public async Task<IActionResult> Create()
        {
            await LoadCreateLists();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            int SubjectId, string? TeacherId, List<int>? ClassIds)
        {
            ClassIds ??= new List<int>();

            if (SubjectId == 0 || string.IsNullOrEmpty(TeacherId) || !ClassIds.Any())
            {
                TempData["ErrorMessage"] = "Choose a subject, a teacher and at least one class.";
                await LoadCreateLists();
                return View();
            }

            var subject = await _context.Subjects.FindAsync(SubjectId);
            var teacher = await _userManager.FindByIdAsync(TeacherId);

            if (subject == null || teacher == null
                || !await _userManager.IsInRoleAsync(teacher, "Teacher"))
            {
                TempData["ErrorMessage"] = "Invalid subject or teacher.";
                await LoadCreateLists();
                return View();
            }

            var validClassIds = await _context.Classes
                .Where(c => ClassIds.Contains(c.Id))
                .Select(c => c.Id)
                .ToListAsync();

            var alreadyIds = await _context.SubjectAllocations
                .Where(a => a.SubjectId == SubjectId && validClassIds.Contains(a.ClassId))
                .Select(a => a.ClassId)
                .ToListAsync();

            var toAdd = validClassIds.Except(alreadyIds).ToList();

            foreach (var cid in toAdd)
            {
                _context.SubjectAllocations.Add(new SubjectAllocation
                {
                    ClassId = cid,
                    SubjectId = SubjectId,
                    TeacherId = TeacherId,
                    CreatedAt = DateTime.Now
                });
            }
            await _context.SaveChangesAsync();

            var message = $"{subject.Name}: {toAdd.Count} class(es) allocated to {teacher.FullName}.";
            if (alreadyIds.Any())
            {
                var names = await _context.Classes
                    .Where(c => alreadyIds.Contains(c.Id))
                    .Select(c => c.ClassName)
                    .ToListAsync();
                message += " Skipped (already has a teacher for this subject): " + string.Join(", ", names);
            }

            TempData["SuccessMessage"] = message;
            return RedirectToAction(nameof(Index));
        }

        // ─── CHANGE TEACHER ──────────────────────────────────────────

        public async Task<IActionResult> Edit(int id)
        {
            var allocation = await _context.SubjectAllocations
                .Include(a => a.Class)
                .Include(a => a.Subject)
                .Include(a => a.Teacher)
                .FirstOrDefaultAsync(a => a.Id == id);
            if (allocation == null) return NotFound();

            ViewBag.TeacherItems = await TeacherItems(allocation.TeacherId, true);
            return View(allocation);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string? TeacherId)
        {
            var allocation = await _context.SubjectAllocations.FindAsync(id);
            if (allocation == null) return NotFound();

            var teacher = string.IsNullOrEmpty(TeacherId)
                ? null
                : await _userManager.FindByIdAsync(TeacherId);

            if (teacher == null || !await _userManager.IsInRoleAsync(teacher, "Teacher"))
            {
                TempData["ErrorMessage"] = "Choose a valid teacher.";
                return RedirectToAction(nameof(Edit), new { id });
            }

            allocation.TeacherId = TeacherId!;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Teacher changed to {teacher.FullName}.";
            return RedirectToAction(nameof(Index));
        }

        // ─── DELETE ──────────────────────────────────────────────────

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var allocation = await _context.SubjectAllocations
                .Include(a => a.Class)
                .Include(a => a.Subject)
                .FirstOrDefaultAsync(a => a.Id == id);
            if (allocation == null) return NotFound();

            var inUse = await _context.Homework.AnyAsync(h => h.SubjectAllocationId == id)
                || await _context.Notes.AnyAsync(n => n.SubjectAllocationId == id)
                || await _context.Quizzes.AnyAsync(q => q.SubjectAllocationId == id);

            if (inUse)
            {
                TempData["ErrorMessage"] =
                    "This allocation already has homework, notes or quizzes. Change the teacher instead of deleting it.";
                return RedirectToAction(nameof(Index));
            }

            _context.SubjectAllocations.Remove(allocation);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                $"{allocation.Subject?.Name} removed from {allocation.Class?.ClassName}.";
            return RedirectToAction(nameof(Index));
        }

        // ─── HELPERS ─────────────────────────────────────────────────

        private async Task LoadCreateLists()
        {
            ViewBag.SubjectItems = await SubjectItems(null);
            ViewBag.TeacherItems = await TeacherItems(null, true);
            ViewBag.FormItems = SchoolOptions.FormItems(null);
            ViewBag.Classes = await _context.Classes
                .OrderBy(c => c.FormLevel)
                .ThenBy(c => c.ClassName)
                .ToListAsync();
        }

        private async Task<SelectList> SubjectItems(int? selected)
        {
            var subjects = await _context.Subjects.OrderBy(s => s.Name).ToListAsync();
            return new SelectList(subjects, "Id", "Name", selected);
        }

        private async Task<SelectList> TeacherItems(string? selected, bool withWorkload)
        {
            var teachers = (await _userManager.GetUsersInRoleAsync("Teacher"))
                .OrderBy(t => t.FullName)
                .ToList();

            var load = await _context.SubjectAllocations
                .GroupBy(a => a.TeacherId)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count);

            var items = teachers.Select(t => new
            {
                Value = t.Id,
                Text = withWorkload
                    ? $"{t.FullName} ({load.GetValueOrDefault(t.Id)} assigned)"
                    : t.FullName
            });

            return new SelectList(items, "Value", "Text", selected);
        }
    }
}
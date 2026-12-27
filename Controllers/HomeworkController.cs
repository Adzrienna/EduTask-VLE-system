using EduTaskVLE.Data;
using EduTaskVLE.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.IO;

namespace EduTaskVLE.Controllers
{
    [Authorize]
    public class HomeworkController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public HomeworkController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Homework
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            if (User.IsInRole("Student"))
            {
                var enrolledClassIds = await _context.ClassEnrollments
                    .Where(e => e.StudentId == user!.Id)
                    .Select(e => e.ClassId)
                    .ToListAsync();

                var homeworkList = await _context.Homework
                    .Where(h => h.ClassId != null
                        && enrolledClassIds.Contains(h.ClassId.Value))
                    .Include(h => h.Class)
                    .Include(h => h.SubjectAllocation)
                        .ThenInclude(a => a!.Subject)
                    .OrderBy(h => h.DueDate)
                    .ToListAsync();

                return View(homeworkList);
            }
            else
            {
                // Teacher: only homework from their own allocations
                var myAllocationIds = await _context.SubjectAllocations
                    .Where(a => a.TeacherId == user!.Id)
                    .Select(a => a.Id)
                    .ToListAsync();

                var homeworkList = await _context.Homework
                    .Where(h => h.SubjectAllocationId != null
                        && myAllocationIds.Contains(h.SubjectAllocationId.Value))
                    .Include(h => h.Class)
                    .Include(h => h.SubjectAllocation)
                        .ThenInclude(a => a!.Subject)
                    .OrderBy(h => h.DueDate)
                    .ToListAsync();

                return View(homeworkList);
            }
        }

        // GET: Homework/Create
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> Create()
        {
            var user = await _userManager.GetUserAsync(User);

            ViewBag.Allocations = await TeacherQueries.ForTeacher(_context, _userManager.GetUserId(User)!);
            return View();
        }

        // POST: Homework/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> Create(Homework homework, IFormFile file)
        {
            var user = await _userManager.GetUserAsync(User);

            ModelState.Remove("FilePath");
            ModelState.Remove("Class");
            var allocation = await TeacherQueries.FindOwned(
    _context, homework.SubjectAllocationId, _userManager.GetUserId(User)!);
            if (allocation == null)
                ModelState.AddModelError("SubjectAllocationId", "Please choose one of your classes.");
            else
                homework.ClassId = allocation.ClassId;

            if (file != null && file.Length > 0)
            {
                if (!IsValidFile(file))
                {
                    ModelState.AddModelError("file",
                        "Only PDF or Word documents (.pdf, .doc, .docx) are allowed. " +
                        "Corrupted files are not accepted.");
                }
                else
                {
                    homework.FilePath = SaveFile(file);
                }
            }
            else
            {
                ModelState.AddModelError("file", "Please upload a file.");
            }

            if (ModelState.IsValid)
            {
                _context.Homework.Add(homework);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            var classes = await _context.Classes
                .Where(c => c.TeacherId == user!.Id)
                .Include(c => c.Subject)
                .ToListAsync();
            ViewBag.Classes = classes;
            return View(homework);
        }

        // GET: Homework/Edit/5
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> Edit(int id)
        {
            var hw = await _context.Homework.FindAsync(id);
            if (hw == null) return NotFound();
            var user = await _userManager.GetUserAsync(User);
            ViewBag.Allocations = await TeacherQueries.ForTeacher(_context, _userManager.GetUserId(User)!);
            ViewBag.SelectedAllocation = hw.SubjectAllocationId;
            return View(hw);
        }

        // POST: Homework/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> Edit(int id, Homework homework, IFormFile file)
        {
            if (id != homework.Id) return NotFound();

            ModelState.Remove("FilePath");
            ModelState.Remove("file");
            ModelState.Remove("Class");
            var allocation = await TeacherQueries.FindOwned(
            _context, homework.SubjectAllocationId, _userManager.GetUserId(User)!);
            if (allocation == null)
                ModelState.AddModelError("SubjectAllocationId", "Please choose one of your classes.");
            else
                homework.ClassId = allocation.ClassId;

            if (ModelState.IsValid)
            {
                var existing = await _context.Homework.FindAsync(id);
                if (existing == null) return NotFound();

                existing.Title = homework.Title;
                existing.Description = homework.Description;
                existing.DueDate = homework.DueDate;
                existing.ClassId = homework.ClassId;
                existing.SubjectAllocationId = homework.SubjectAllocationId;

                if (file != null && file.Length > 0)
                {
                    if (!IsValidFile(file))
                    {
                        ModelState.AddModelError("file",
                            "Only PDF or Word documents (.pdf, .doc, .docx) are allowed.");
                        // re-load classes and return view
                        var user2 = await _userManager.GetUserAsync(User);
                        ViewBag.Allocations = await TeacherQueries.ForTeacher(_context, _userManager.GetUserId(User)!);
                        return View(homework);
                    }

                    DeleteFile(existing.FilePath);
                    existing.FilePath = SaveFile(file);
                }

                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            foreach (var key in ModelState.Keys)
            {
                var errors = ModelState[key]?.Errors;
                if (errors != null && errors.Count > 0)
                    foreach (var error in errors)
                        Console.WriteLine($"Field: {key} | Error: {error.ErrorMessage}");
            }

            var user = await _userManager.GetUserAsync(User);
            ViewBag.Allocations = await TeacherQueries.ForTeacher(_context, _userManager.GetUserId(User)!);
            return View(homework);
        }

        // GET: Homework/Delete/5
        [Authorize(Roles = "Teacher")]
        public IActionResult Delete(int id)
        {
            var hw = _context.Homework.Find(id);
            if (hw == null) return NotFound();
            return View(hw);
        }

        // POST: Homework/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher")]
        public IActionResult DeleteConfirmed(int id)
        {
            var hw = _context.Homework.Find(id);
            if (hw == null) return NotFound();

            DeleteFile(hw.FilePath);

            _context.Homework.Remove(hw);
            _context.SaveChanges();
            return RedirectToAction(nameof(Index));
        }

        // GET: Homework/Download/5
        public IActionResult Download(int id)
        {
            var hw = _context.Homework.Find(id);
            if (hw == null) return NotFound();

            if (string.IsNullOrEmpty(hw.FilePath))
                return NotFound("No file associated with this homework.");

            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot",
                hw.FilePath.TrimStart('/'));

            if (!System.IO.File.Exists(filePath))
                return NotFound("File not found on server.");

            var fileBytes = System.IO.File.ReadAllBytes(filePath);
            return File(fileBytes, "application/octet-stream", Path.GetFileName(filePath));
        }

        // ─── Private Helpers ───────────────────────────────────────────

        private string SaveFile(IFormFile file)
        {
            var folderPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "homework");

            if (!Directory.Exists(folderPath))
                Directory.CreateDirectory(folderPath);

            var uniqueFileName = Guid.NewGuid().ToString() + "_" + file.FileName;
            var fullPath = Path.Combine(folderPath, uniqueFileName);

            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                file.CopyTo(stream);
            }

            return "/homework/" + uniqueFileName;
        }

        private void DeleteFile(string filePath)
        {
            if (string.IsNullOrEmpty(filePath)) return;

            var fullPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot",
                filePath.TrimStart('/'));

            if (System.IO.File.Exists(fullPath))
                System.IO.File.Delete(fullPath);
        }
        private bool IsValidFile(IFormFile file)
        {
            var allowedExtensions = new[] { ".pdf", ".doc", ".docx" };
            var extension = Path.GetExtension(file.FileName).ToLower();

            if (!allowedExtensions.Contains(extension))
                return false;

            // Check file signature to prevent corrupted/fake files
            using var reader = new BinaryReader(file.OpenReadStream());
            var bytes = reader.ReadBytes(5);

            // PDF: %PDF
            var isPdf = bytes.Length >= 4 &&
                bytes[0] == 0x25 && bytes[1] == 0x50 &&
                bytes[2] == 0x44 && bytes[3] == 0x46;

            // DOC/DOCX: PK (zip) or D0CF (old doc)
            var isDocx = bytes.Length >= 2 &&
                bytes[0] == 0x50 && bytes[1] == 0x4B;

            var isDoc = bytes.Length >= 2 &&
                bytes[0] == 0xD0 && bytes[1] == 0xCF;

            return isPdf || isDocx || isDoc;
        }
    }
}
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
    public class NotesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public NotesController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Notes
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            if (User.IsInRole("Student"))
            {
                var enrolledClassIds = await _context.ClassEnrollments
                    .Where(e => e.StudentId == user!.Id)
                    .Select(e => e.ClassId)
                    .ToListAsync();

                var notes = await _context.Notes
                    .Where(n => n.ClassId != null
                        && enrolledClassIds.Contains(n.ClassId.Value))
                    .Include(n => n.Class)
                    .Include(n => n.SubjectAllocation)
                        .ThenInclude(a => a!.Subject)
                    .OrderByDescending(n => n.UploadDate)
                    .ToListAsync();

                return View(notes);
            }
            else
            {
                // Teacher: only notes from their own allocations
                var myAllocationIds = await _context.SubjectAllocations
                    .Where(a => a.TeacherId == user!.Id)
                    .Select(a => a.Id)
                    .ToListAsync();

                var notes = await _context.Notes
                    .Where(n => n.SubjectAllocationId != null
                        && myAllocationIds.Contains(n.SubjectAllocationId.Value))
                    .Include(n => n.Class)
                    .Include(n => n.SubjectAllocation)
                        .ThenInclude(a => a!.Subject)
                    .OrderByDescending(n => n.UploadDate)
                    .ToListAsync();

                return View(notes);
            }
        }

        // GET: Notes/Create
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> Create()
        {
            var user = await _userManager.GetUserAsync(User);

            ViewBag.Allocations = await TeacherQueries.ForTeacher(_context, _userManager.GetUserId(User)!);
            return View();
        }

        // POST: Notes/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> Create(Notes note, IFormFile file)
        {
            var user = await _userManager.GetUserAsync(User);

            ModelState.Remove("FilePath");
            ModelState.Remove("TeacherId");
            ModelState.Remove("Class");
            var allocation = await TeacherQueries.FindOwned(
    _context, note.SubjectAllocationId, _userManager.GetUserId(User)!);
            if (allocation == null)
                ModelState.AddModelError("SubjectAllocationId", "Please choose one of your classes.");
            else
                note.ClassId = allocation.ClassId;

            if (file != null && file.Length > 0)
            {
                // Validate file type and integrity
                if (!IsValidFile(file))
                {
                    ModelState.AddModelError("file",
                        "Only PDF or Word documents (.pdf, .doc, .docx) are allowed. " +
                        "Corrupted files are not accepted.");
                }
                else
                {
                    note.FilePath = SaveFile(file);
                }
            }
            else
            {
                ModelState.AddModelError("file", "Please upload a file.");
            }

            if (ModelState.IsValid)
            {
                note.UploadDate = DateTime.Now;
                note.TeacherId = user!.Id;
                _context.Notes.Add(note);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Allocations = await TeacherQueries.ForTeacher(_context, _userManager.GetUserId(User)!);
            return View(note);
        }

        // GET: Notes/Edit/5
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> Edit(int id)
        {
            var note = await _context.Notes.FindAsync(id);
            if (note == null) return NotFound();
            var user = await _userManager.GetUserAsync(User);
            ViewBag.Allocations = await TeacherQueries.ForTeacher(_context, _userManager.GetUserId(User)!);
            ViewBag.SelectedAllocation = note.SubjectAllocationId;
            return View(note);
        }

        // POST: Notes/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> Edit(int id, Notes note, IFormFile file)
        {
            if (id != note.Id) return NotFound();

            ModelState.Remove("FilePath");
            ModelState.Remove("TeacherId");
            ModelState.Remove("UploadDate");
            ModelState.Remove("file");
            ModelState.Remove("Class");
            var allocation = await TeacherQueries.FindOwned(
    _context, note.SubjectAllocationId, _userManager.GetUserId(User)!);
            if (allocation == null)
                ModelState.AddModelError("SubjectAllocationId", "Please choose one of your classes.");
            else
                note.ClassId = allocation.ClassId;

            if (ModelState.IsValid)
            {
                var existing = await _context.Notes.FindAsync(id);
                if (existing == null) return NotFound();

                existing.Title = note.Title;
                existing.Description = note.Description;
                existing.ClassId = note.ClassId;
                existing.SubjectAllocationId = note.SubjectAllocationId;

                if (file != null && file.Length > 0)
                {
                    if (!IsValidFile(file))
                    {
                        ModelState.AddModelError("file",
                            "Only PDF or Word documents (.pdf, .doc, .docx) are allowed.");
                        // re-load classes and return view
                        var user2 = await _userManager.GetUserAsync(User);
                        ViewBag.Allocations = await TeacherQueries.ForTeacher(_context, _userManager.GetUserId(User)!);
                        return View(note);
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
            return View(note);
        }

        // GET: Notes/Delete/5
        [Authorize(Roles = "Teacher")]
        public IActionResult Delete(int id)
        {
            var note = _context.Notes.Find(id);
            if (note == null) return NotFound();
            return View(note);
        }

        // POST: Notes/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher")]
        public IActionResult DeleteConfirmed(int id)
        {
            var note = _context.Notes.Find(id);
            if (note == null) return NotFound();

            DeleteFile(note.FilePath);

            _context.Notes.Remove(note);
            _context.SaveChanges();
            return RedirectToAction(nameof(Index));
        }

        // GET: Notes/Download/5
        public IActionResult Download(int id)
        {
            var note = _context.Notes.Find(id);
            if (note == null) return NotFound();

            if (string.IsNullOrEmpty(note.FilePath))
                return NotFound("No file associated with this note.");

            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot",
                note.FilePath.TrimStart('/'));

            if (!System.IO.File.Exists(filePath))
                return NotFound("File not found on server.");

            var fileBytes = System.IO.File.ReadAllBytes(filePath);
            return File(fileBytes, "application/octet-stream", Path.GetFileName(filePath));
        }

        // ─── Private Helpers ───────────────────────────────────────────

        private string SaveFile(IFormFile file)
        {
            var folderPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");

            if (!Directory.Exists(folderPath))
                Directory.CreateDirectory(folderPath);

            var uniqueFileName = Guid.NewGuid().ToString() + "_" + file.FileName;
            var fullPath = Path.Combine(folderPath, uniqueFileName);

            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                file.CopyTo(stream);
            }

            return "/uploads/" + uniqueFileName;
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

            //  Check file signature to prevent corrupted/fake files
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
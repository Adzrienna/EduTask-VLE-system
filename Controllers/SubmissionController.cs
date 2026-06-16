using EduTaskVLE.Data;
using EduTaskVLE.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.IO;

namespace EduTaskVLE.Controllers
{
    [Authorize]
    public class SubmissionController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public SubmissionController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Submission/Submit/5
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Submit(int id)
        {
            var homework = _context.Homework.Find(id);
            if (homework == null) return NotFound();

            var user = await _userManager.GetUserAsync(User);

            // ✅ Check if already submitted
            var existing = _context.Submissions
                .FirstOrDefault(s => s.HomeworkId == id && s.StudentId == user!.Id);

            ViewBag.Homework = homework;
            ViewBag.ExistingSubmission = existing;
            return View();
        }

        // POST: Submission/Submit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Submit(int id, IFormFile file)
        {
            var homework = _context.Homework.Find(id);
            if (homework == null) return NotFound();

            if (file == null || file.Length == 0)
            {
                ModelState.AddModelError("file", "Please upload a file.");
                ViewBag.Homework = homework;
                return View();
            }

            var user = await _userManager.GetUserAsync(User);

            var existing = _context.Submissions
                .FirstOrDefault(s => s.HomeworkId == id && s.StudentId == user!.Id);

            if (existing != null)
            {
                // ✅ Resubmit — replace old file
                DeleteFile(existing.FilePath);
                existing.FilePath = SaveFile(file, id);
                existing.SubmittedAt = DateTime.Now;
            }
            else
            {
                var submission = new Submission
                {
                    HomeworkId = id,
                    StudentId = user!.Id,
                    StudentName = user.FullName,
                    FilePath = SaveFile(file, id),
                    SubmittedAt = DateTime.Now
                };
                _context.Submissions.Add(submission);
            }

            _context.SaveChanges();
            TempData["SuccessMessage"] = "Your homework has been submitted successfully!";
            return RedirectToAction("Index", "StudentDashboard");
        }

        // GET: Submission/ViewSubmissions/5
        [Authorize(Roles = "Teacher,Admin")]
        public IActionResult ViewSubmissions(int id)
        {
            var homework = _context.Homework.Find(id);
            if (homework == null) return NotFound();

            var submissions = _context.Submissions
                .Where(s => s.HomeworkId == id)
                .OrderByDescending(s => s.SubmittedAt)
                .ToList();

            ViewBag.Homework = homework;
            return View(submissions);
        }

        // POST: Submission/AddComment
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher,Admin")]
        public IActionResult AddComment(int submissionId, string comment)
        {
            var submission = _context.Submissions.Find(submissionId);
            if (submission == null) return NotFound();

            submission.TeacherComment = comment;
            submission.CommentedAt = DateTime.Now;
            _context.SaveChanges();

            TempData["SuccessMessage"] = "Comment saved successfully.";
            return RedirectToAction("ViewSubmissions",
                new { id = submission.HomeworkId });
        }

        // GET: Submission/DownloadSubmission/5
        [Authorize(Roles = "Teacher,Admin")]
        public IActionResult DownloadSubmission(int id)
        {
            var submission = _context.Submissions.Find(id);
            if (submission == null) return NotFound();

            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot",
                submission.FilePath.TrimStart('/'));

            if (!System.IO.File.Exists(filePath))
                return NotFound("File not found on server.");

            var fileBytes = System.IO.File.ReadAllBytes(filePath);
            return File(fileBytes, "application/octet-stream", Path.GetFileName(filePath));
        }

        // ─── Private Helpers ───────────────────────────────────────────

        private string SaveFile(IFormFile file, int homeworkId)
        {
            var folderPath = Path.Combine(Directory.GetCurrentDirectory(),
                "wwwroot", "submissions", homeworkId.ToString());

            if (!Directory.Exists(folderPath))
                Directory.CreateDirectory(folderPath);

            var uniqueFileName = Guid.NewGuid().ToString() + "_" + file.FileName;
            var fullPath = Path.Combine(folderPath, uniqueFileName);

            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                file.CopyTo(stream);
            }

            return $"/submissions/{homeworkId}/" + uniqueFileName;
        }

        private void DeleteFile(string filePath)
        {
            if (string.IsNullOrEmpty(filePath)) return;

            var fullPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot",
                filePath.TrimStart('/'));

            if (System.IO.File.Exists(fullPath))
                System.IO.File.Delete(fullPath);
        }
    }
}
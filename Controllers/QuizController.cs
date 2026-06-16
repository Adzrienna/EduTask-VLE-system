using EduTaskVLE.Data;
using EduTaskVLE.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduTaskVLE.Controllers
{
    [Authorize]
    public class QuizController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public QuizController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ─── TEACHER: Quiz Management ───────────────────────────────

        // GET: Quiz
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            var quizzes = User.IsInRole("Admin")
                ? await _context.Quizzes
                    .Include(q => q.Class)
                    .Include(q => q.CreatedBy)
                    .Include(q => q.Questions)
                    .Include(q => q.Attempts)
                    .OrderByDescending(q => q.CreatedAt)
                    .ToListAsync()
                : await _context.Quizzes
                    .Where(q => q.CreatedById == user!.Id)
                    .Include(q => q.Class)
                    .Include(q => q.Questions)
                    .Include(q => q.Attempts)
                    .OrderByDescending(q => q.CreatedAt)
                    .ToListAsync();

            return View(quizzes);
        }

        // GET: Quiz/Create
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> Create()
        {
            var user = await _userManager.GetUserAsync(User);
            var classes = await _context.Classes
                .Where(c => c.TeacherId == user!.Id)
                .Include(c => c.Subject)
                .ToListAsync();
            ViewBag.Classes = classes;
            return View();
        }

        // POST: Quiz/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> Create(Quiz quiz)
        {
            var user = await _userManager.GetUserAsync(User);

            ModelState.Remove("CreatedById");
            ModelState.Remove("CreatedBy");
            ModelState.Remove("Class");
            ModelState.Remove("Questions");
            ModelState.Remove("Attempts");

            if (ModelState.IsValid)
            {
                quiz.CreatedById = user!.Id;
                quiz.CreatedAt = DateTime.Now;
                quiz.IsPublished = false;
                _context.Quizzes.Add(quiz);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Quiz created! Now add questions.";
                return RedirectToAction("ManageQuestions", new { id = quiz.Id });
            }

            var classes = await _context.Classes
                .Where(c => c.TeacherId == user!.Id)
                .Include(c => c.Subject)
                .ToListAsync();
            ViewBag.Classes = classes;
            return View(quiz);
        }

        // GET: Quiz/ManageQuestions/5
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> ManageQuestions(int id)
        {
            var quiz = await _context.Quizzes
                .Include(q => q.Questions)
                .Include(q => q.Class)
                .FirstOrDefaultAsync(q => q.Id == id);

            if (quiz == null) return NotFound();
            return View(quiz);
        }

        // POST: Quiz/AddQuestion
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> AddQuestion(
            int QuizId,
            string QuestionText,
            string OptionA,
            string OptionB,
            string OptionC,
            string OptionD,
            string CorrectAnswer)
        {
            // Validate manually — bypass ModelState entirely
            if (string.IsNullOrWhiteSpace(QuestionText) ||
                string.IsNullOrWhiteSpace(OptionA) ||
                string.IsNullOrWhiteSpace(OptionB) ||
                string.IsNullOrWhiteSpace(OptionC) ||
                string.IsNullOrWhiteSpace(OptionD) ||
                string.IsNullOrWhiteSpace(CorrectAnswer))
            {
                TempData["ErrorMessage"] = "Please fill in all fields.";
                return RedirectToAction("ManageQuestions", new { id = QuizId });
            }

            var question = new Question
            {
                QuizId = QuizId,
                QuestionText = QuestionText,
                OptionA = OptionA,
                OptionB = OptionB,
                OptionC = OptionC,
                OptionD = OptionD,
                CorrectAnswer = CorrectAnswer
            };

            _context.Questions.Add(question);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Question added successfully.";

            return RedirectToAction("ManageQuestions", new { id = QuizId });
        }

        // POST: Quiz/DeleteQuestion/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> DeleteQuestion(int questionId, int quizId)
        {
            var question = await _context.Questions.FindAsync(questionId);
            if (question != null)
            {
                _context.Questions.Remove(question);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Question deleted.";
            }

            return RedirectToAction("ManageQuestions", new { id = quizId });
        }

        // POST: Quiz/TogglePublish/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> TogglePublish(int id)
        {
            var quiz = await _context.Quizzes
                .Include(q => q.Questions)
                .FirstOrDefaultAsync(q => q.Id == id);

            if (quiz == null) return NotFound();

            if (!quiz.IsPublished && quiz.Questions.Count == 0)
            {
                TempData["ErrorMessage"] = "Cannot publish a quiz with no questions.";
                return RedirectToAction(nameof(Index));
            }

            quiz.IsPublished = !quiz.IsPublished;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = quiz.IsPublished
                ? "Quiz published — students can now attempt it."
                : "Quiz unpublished.";

            return RedirectToAction(nameof(Index));
        }

        // GET: Quiz/Delete/5
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> Delete(int id)
        {
            var quiz = await _context.Quizzes
                .Include(q => q.Class)
                .Include(q => q.Questions)
                .Include(q => q.Attempts)
                .FirstOrDefaultAsync(q => q.Id == id);

            if (quiz == null) return NotFound();
            return View(quiz);
        }

        // POST: Quiz/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var quiz = await _context.Quizzes
                .Include(q => q.Questions)
                .Include(q => q.Attempts)
                    .ThenInclude(a => a.Answers)
                .FirstOrDefaultAsync(q => q.Id == id);

            if (quiz == null) return NotFound();

            // Delete answers first, then attempts, then questions, then quiz
            foreach (var attempt in quiz.Attempts)
                _context.QuizAnswers.RemoveRange(attempt.Answers);

            _context.QuizAttempts.RemoveRange(quiz.Attempts);
            _context.Questions.RemoveRange(quiz.Questions);
            _context.Quizzes.Remove(quiz);

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Quiz deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        // GET: Quiz/Results/5
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> Results(int id)
        {
            var quiz = await _context.Quizzes
                .Include(q => q.Class)
                .Include(q => q.Attempts)
                    .ThenInclude(a => a.Student)
                .FirstOrDefaultAsync(q => q.Id == id);

            if (quiz == null) return NotFound();
            return View(quiz);
        }

        // ─── STUDENT: Quiz Attempt ───────────────────────────────────

        // GET: Quiz/StudentIndex
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> StudentIndex()
        {
            var user = await _userManager.GetUserAsync(User);

            var enrolledClassIds = await _context.ClassEnrollments
                .Where(e => e.StudentId == user!.Id)
                .Select(e => e.ClassId)
                .ToListAsync();

            var quizzes = await _context.Quizzes
                .Where(q => q.IsPublished &&
                    q.ClassId != null &&
                    enrolledClassIds.Contains(q.ClassId.Value))
                .Include(q => q.Class)
                    .ThenInclude(c => c!.Subject)
                .Include(q => q.Questions)
                .Include(q => q.Attempts)
                .OrderByDescending(q => q.CreatedAt)
                .ToListAsync();

            var attemptedQuizIds = await _context.QuizAttempts
                .Where(a => a.StudentId == user!.Id)
                .Select(a => a.QuizId)
                .ToListAsync();

            ViewBag.AttemptedQuizIds = attemptedQuizIds;
            ViewBag.StudentId = user!.Id;

            return View(quizzes);
        }

        // GET: Quiz/Attempt/5
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Attempt(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            var existing = await _context.QuizAttempts
                .FirstOrDefaultAsync(a => a.QuizId == id
                    && a.StudentId == user!.Id);

            if (existing != null)
            {
                TempData["ErrorMessage"] = "You have already attempted this quiz.";
                return RedirectToAction("StudentIndex");
            }

            var quiz = await _context.Quizzes
                .Include(q => q.Questions)
                .Include(q => q.Class)
                .FirstOrDefaultAsync(q => q.Id == id && q.IsPublished);

            if (quiz == null) return NotFound();

            if (quiz.Questions.Count == 0)
            {
                TempData["ErrorMessage"] = "This quiz has no questions yet.";
                return RedirectToAction("StudentIndex");
            }

            return View(quiz);
        }

        // POST: Quiz/SubmitAttempt
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> SubmitAttempt(int quizId,
            Dictionary<int, string> answers)
        {
            var user = await _userManager.GetUserAsync(User);

            var existing = await _context.QuizAttempts
                .FirstOrDefaultAsync(a => a.QuizId == quizId
                    && a.StudentId == user!.Id);

            if (existing != null)
            {
                TempData["ErrorMessage"] = "You have already attempted this quiz.";
                return RedirectToAction("StudentIndex");
            }

            var quiz = await _context.Quizzes
                .Include(q => q.Questions)
                .FirstOrDefaultAsync(q => q.Id == quizId);

            if (quiz == null) return NotFound();

            var attempt = new QuizAttempt
            {
                QuizId = quizId,
                StudentId = user!.Id,
                TotalQuestions = quiz.Questions.Count,
                SubmittedAt = DateTime.Now,
                Score = 0
            };

            _context.QuizAttempts.Add(attempt);
            await _context.SaveChangesAsync();

            int score = 0;
            foreach (var question in quiz.Questions)
            {
                var selected = answers.ContainsKey(question.Id)
                    ? answers[question.Id] : "";
                var isCorrect = selected == question.CorrectAnswer;
                if (isCorrect) score++;

                _context.QuizAnswers.Add(new QuizAnswer
                {
                    AttemptId = attempt.Id,
                    QuestionId = question.Id,
                    SelectedAnswer = selected,
                    IsCorrect = isCorrect
                });
            }

            attempt.Score = score;
            await _context.SaveChangesAsync();

            return RedirectToAction("AttemptResult", new { id = attempt.Id });
        }

        // GET: Quiz/AttemptResult/5
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> AttemptResult(int id)
        {
            var attempt = await _context.QuizAttempts
                .Include(a => a.Quiz)
                    .ThenInclude(q => q!.Class)
                .Include(a => a.Student)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (attempt == null) return NotFound();

            return View(attempt);
        }
    }
}
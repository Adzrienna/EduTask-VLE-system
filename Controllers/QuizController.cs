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
        // Extra seconds allowed after the timer ends (network delay on auto-submit)
        private const int GraceSeconds = 90;

        private static readonly string[] QuestionTypes =
            { "MCQ", "Checkbox", "Dropdown", "ShortAnswer", "Paragraph" };

        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public QuizController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ═════════════════════════════════════════════════════════════
        //  TEACHER
        // ═════════════════════════════════════════════════════════════

        // ─── List ────────────────────────────────────────────────────

        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> Index(int? subjectId, int? classId)
        {
            var teacherId = _userManager.GetUserId(User)!;

            var query = _context.Quizzes
                .Where(q => q.CreatedById == teacherId)
                .Include(q => q.Subject)
                .Include(q => q.Class)
                .Include(q => q.Questions)
                .Include(q => q.Attempts)
                .AsQueryable();

            if (subjectId.HasValue)
                query = query.Where(q => q.SubjectId == subjectId.Value);
            if (classId.HasValue)
                query = query.Where(q => q.ClassId == classId.Value);

            var quizzes = await query
                .OrderByDescending(q => q.CreatedAt)
                .ToListAsync();

            var myAllocations = await TeacherQueries.ForTeacher(_context, teacherId);
            ViewBag.Subjects = myAllocations.Select(a => a.Subject!).DistinctBy(s => s.Id).ToList();
            ViewBag.Classes = myAllocations.Select(a => a.Class!).DistinctBy(c => c.Id).ToList();
            ViewBag.SelectedSubject = subjectId;
            ViewBag.SelectedClass = classId;

            return View(quizzes);
        }

        // ─── Create ──────────────────────────────────────────────────

        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> Create()
        {
            await LoadTeacherViewBags();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> Create(
            string Title, string? Description, int? SubjectAllocationId,
            int TimeLimitMinutes, string? Password, bool ShowResultToStudent,
            DateTime? StartDate, DateTime? EndDate)
        {
            var teacherId = _userManager.GetUserId(User)!;

            if (string.IsNullOrWhiteSpace(Title))
                return await ReShowCreate("Quiz title is required.", SubjectAllocationId);

            if (StartDate.HasValue && EndDate.HasValue && EndDate <= StartDate)
                return await ReShowCreate("The closing date must be after the opening date.", SubjectAllocationId);

            var allocation = await TeacherQueries.FindOwned(_context, SubjectAllocationId, teacherId);
            if (allocation == null)
                return await ReShowCreate("Please choose one of your classes.", SubjectAllocationId);

            var quiz = new Quiz
            {
                Title = Title.Trim(),
                Description = Description?.Trim() ?? string.Empty,
                SubjectAllocationId = allocation.Id,
                SubjectId = allocation.SubjectId,
                ClassId = allocation.ClassId,
                TimeLimitMinutes = (TimeLimitMinutes > 0 && TimeLimitMinutes <= 300) ? TimeLimitMinutes : 30,
                Password = string.IsNullOrWhiteSpace(Password) ? null : Password.Trim(),
                ShowResultToStudent = ShowResultToStudent,
                StartDate = StartDate,
                EndDate = EndDate,
                CreatedById = teacherId,
                CreatedAt = DateTime.Now,
                IsPublished = false,
                IsHidden = false
            };

            _context.Quizzes.Add(quiz);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Quiz created. Now add questions.";
            return RedirectToAction(nameof(ManageQuestions), new { id = quiz.Id });
        }

        // ─── Edit ────────────────────────────────────────────────────

        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> Edit(int id)
        {
            var quiz = await FindOwnedQuiz(id);
            if (quiz == null) return NotFound();

            await LoadTeacherViewBags();
            ViewBag.SelectedAllocation = quiz.SubjectAllocationId;
            return View(quiz);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> Edit(
            int id, string Title, string? Description, int? SubjectAllocationId,
            int TimeLimitMinutes, string? Password, bool ShowResultToStudent,
            DateTime? StartDate, DateTime? EndDate)
        {
            var teacherId = _userManager.GetUserId(User)!;
            var quiz = await FindOwnedQuiz(id);
            if (quiz == null) return NotFound();

            if (string.IsNullOrWhiteSpace(Title))
            {
                TempData["ErrorMessage"] = "Quiz title is required.";
                return RedirectToAction(nameof(Edit), new { id });
            }

            if (StartDate.HasValue && EndDate.HasValue && EndDate <= StartDate)
            {
                TempData["ErrorMessage"] = "The closing date must be after the opening date.";
                return RedirectToAction(nameof(Edit), new { id });
            }

            var allocation = await TeacherQueries.FindOwned(_context, SubjectAllocationId, teacherId);
            if (allocation == null)
            {
                TempData["ErrorMessage"] = "Please choose one of your classes.";
                return RedirectToAction(nameof(Edit), new { id });
            }

            var hasAttempts = await _context.QuizAttempts.AnyAsync(a => a.QuizId == id);
            if (hasAttempts && quiz.SubjectAllocationId != allocation.Id)
            {
                TempData["ErrorMessage"] =
                    "Students have already attempted this quiz, so its class cannot be changed.";
                return RedirectToAction(nameof(Edit), new { id });
            }

            quiz.Title = Title.Trim();
            quiz.Description = Description?.Trim() ?? string.Empty;
            quiz.SubjectAllocationId = allocation.Id;
            quiz.SubjectId = allocation.SubjectId;
            quiz.ClassId = allocation.ClassId;
            quiz.TimeLimitMinutes = (TimeLimitMinutes > 0 && TimeLimitMinutes <= 300) ? TimeLimitMinutes : 30;
            quiz.Password = string.IsNullOrWhiteSpace(Password) ? null : Password.Trim();
            quiz.ShowResultToStudent = ShowResultToStudent;
            quiz.StartDate = StartDate;
            quiz.EndDate = EndDate;

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Quiz updated.";
            return RedirectToAction(nameof(Index));
        }

        // ─── Questions ───────────────────────────────────────────────

        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> ManageQuestions(int id)
        {
            var teacherId = _userManager.GetUserId(User);

            var quiz = await _context.Quizzes
                .Include(q => q.Questions)
                    .ThenInclude(q => q.Options)
                .Include(q => q.Class)
                .Include(q => q.Subject)
                .FirstOrDefaultAsync(q => q.Id == id && q.CreatedById == teacherId);

            if (quiz == null) return NotFound();
            return View(quiz);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> AddQuestion(
            int QuizId, string QuestionText, string QuestionType, int Points,
            List<string>? OptionTexts, IFormCollection form)
        {
            var quiz = await FindOwnedQuiz(QuizId);
            if (quiz == null) return NotFound();

            if (await _context.QuizAttempts.AnyAsync(a => a.QuizId == QuizId))
            {
                TempData["ErrorMessage"] =
                    "Students have already attempted this quiz. Questions can no longer be changed.";
                return RedirectToAction(nameof(ManageQuestions), new { id = QuizId });
            }

            if (string.IsNullOrWhiteSpace(QuestionText) || !QuestionTypes.Contains(QuestionType))
            {
                TempData["ErrorMessage"] = "Question text and a valid question type are required.";
                return RedirectToAction(nameof(ManageQuestions), new { id = QuizId });
            }

            var options = new List<QuestionOption>();

            if (QuestionType is "MCQ" or "Checkbox" or "Dropdown")
            {
                var texts = OptionTexts ?? new List<string>();

                for (int i = 0; i < texts.Count; i++)
                {
                    if (string.IsNullOrWhiteSpace(texts[i])) continue;

                    options.Add(new QuestionOption
                    {
                        OptionText = texts[i].Trim(),
                        // checkbox i belongs to the i-th option box
                        IsCorrect = form[$"correct_{i}"].ToString() == "true",
                        OrderIndex = options.Count
                    });
                }

                var correctCount = options.Count(o => o.IsCorrect);

                string? problem = null;
                if (options.Count < 2)
                    problem = "Add at least two options.";
                else if (QuestionType != "Checkbox" && correctCount != 1)
                    problem = "Tick exactly one correct answer.";
                else if (QuestionType == "Checkbox" && correctCount < 1)
                    problem = "Tick at least one correct answer.";

                if (problem != null)
                {
                    TempData["ErrorMessage"] = problem;
                    return RedirectToAction(nameof(ManageQuestions), new { id = QuizId });
                }
            }

            var question = new Question
            {
                QuizId = QuizId,
                QuestionText = QuestionText.Trim(),
                QuestionType = QuestionType,
                Points = Math.Clamp(Points, 1, 100),
                OrderIndex = await _context.Questions.CountAsync(q => q.QuizId == QuizId),
                Options = options
            };

            _context.Questions.Add(question);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Question added.";
            return RedirectToAction(nameof(ManageQuestions), new { id = QuizId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> DeleteQuestion(int questionId, int quizId)
        {
            var teacherId = _userManager.GetUserId(User);

            var question = await _context.Questions
                .Include(q => q.Options)
                .Include(q => q.Quiz)
                .FirstOrDefaultAsync(q => q.Id == questionId);

            if (question == null || question.Quiz == null || question.Quiz.CreatedById != teacherId)
                return NotFound();

            var ownerQuizId = question.QuizId;

            if (await _context.QuizAttempts.AnyAsync(a => a.QuizId == ownerQuizId))
            {
                TempData["ErrorMessage"] =
                    "Students have already attempted this quiz. Questions can no longer be changed.";
                return RedirectToAction(nameof(ManageQuestions), new { id = ownerQuizId });
            }

            _context.QuestionOptions.RemoveRange(question.Options);
            _context.Questions.Remove(question);
            await _context.SaveChangesAsync();

            // keep the order numbers 0,1,2,... after a delete
            var remaining = await _context.Questions
                .Where(q => q.QuizId == ownerQuizId)
                .OrderBy(q => q.OrderIndex)
                .ToListAsync();
            for (int i = 0; i < remaining.Count; i++)
                remaining[i].OrderIndex = i;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Question deleted.";
            return RedirectToAction(nameof(ManageQuestions), new { id = ownerQuizId });
        }

        // ─── Publish / Hide / Show score ────────────────────────────

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> TogglePublish(int id)
        {
            var teacherId = _userManager.GetUserId(User);

            var quiz = await _context.Quizzes
                .Include(q => q.Questions)
                .FirstOrDefaultAsync(q => q.Id == id && q.CreatedById == teacherId);
            if (quiz == null) return NotFound();

            if (!quiz.IsPublished)
            {
                if (!quiz.Questions.Any())
                {
                    TempData["ErrorMessage"] = "Cannot publish a quiz with no questions.";
                    return RedirectToAction(nameof(Index));
                }
                if (!quiz.ClassId.HasValue)
                {
                    TempData["ErrorMessage"] = "Choose a class (Edit) before publishing.";
                    return RedirectToAction(nameof(Index));
                }
            }

            quiz.IsPublished = !quiz.IsPublished;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = quiz.IsPublished ? "Quiz published." : "Quiz unpublished.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> ToggleHide(int id)
        {
            var quiz = await FindOwnedQuiz(id);
            if (quiz == null) return NotFound();

            quiz.IsHidden = !quiz.IsHidden;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = quiz.IsHidden
                ? "Quiz hidden from students."
                : "Quiz visible to students.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> ToggleShowResult(int id)
        {
            var quiz = await FindOwnedQuiz(id);
            if (quiz == null) return NotFound();

            quiz.ShowResultToStudent = !quiz.ShowResultToStudent;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = quiz.ShowResultToStudent
                ? "Students can now see their scores."
                : "Scores hidden from students.";
            return RedirectToAction(nameof(Index));
        }

        // ─── Results and grading ─────────────────────────────────────

        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> Results(int id)
        {
            var teacherId = _userManager.GetUserId(User);

            var quiz = await _context.Quizzes
                .Include(q => q.Class)
                .Include(q => q.Subject)
                .Include(q => q.Questions)
                .Include(q => q.Attempts)
                    .ThenInclude(a => a.Student)
                .Include(q => q.Attempts)
                    .ThenInclude(a => a.Answers)
                .FirstOrDefaultAsync(q => q.Id == id && q.CreatedById == teacherId);

            if (quiz == null) return NotFound();
            return View(quiz);
        }

        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> GradeAttempt(int id)
        {
            var teacherId = _userManager.GetUserId(User);

            var attempt = await _context.QuizAttempts
                .Include(a => a.Quiz)
                    .ThenInclude(q => q!.Class)
                .Include(a => a.Quiz)
                    .ThenInclude(q => q!.Subject)
                .Include(a => a.Student)
                .Include(a => a.Answers)
                    .ThenInclude(an => an.Question)
                        .ThenInclude(q => q!.Options)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (attempt == null || attempt.Quiz == null || attempt.Quiz.CreatedById != teacherId)
                return NotFound();

            return View(attempt);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> GradeAnswer(
            int answerId, int pointsAwarded, string? teacherFeedback)
        {
            var teacherId = _userManager.GetUserId(User);

            var answer = await _context.QuizAnswers
                .Include(a => a.Question)
                .Include(a => a.Attempt)
                    .ThenInclude(at => at!.Quiz)
                .FirstOrDefaultAsync(a => a.Id == answerId);

            if (answer == null || answer.Attempt == null || answer.Attempt.Quiz == null
                || answer.Attempt.Quiz.CreatedById != teacherId)
                return NotFound();

            var max = answer.Question?.Points ?? 0;
            pointsAwarded = Math.Clamp(pointsAwarded, 0, max);

            answer.PointsAwarded = pointsAwarded;
            answer.TeacherFeedback = (teacherFeedback ?? string.Empty).Trim();
            answer.IsCorrect = pointsAwarded > 0;

            var attempt = await _context.QuizAttempts
                .Include(a => a.Answers)
                .FirstAsync(a => a.Id == answer.AttemptId);

            attempt.Score = attempt.Answers.Sum(a => a.PointsAwarded);
            attempt.GradingStatus = attempt.Answers.Any(a => a.IsCorrect == null)
                ? "Pending" : "Graded";

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Answer graded.";
            return RedirectToAction(nameof(GradeAttempt), new { id = attempt.Id });
        }

        // ─── Delete ──────────────────────────────────────────────────

        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> Delete(int id)
        {
            var teacherId = _userManager.GetUserId(User);

            var quiz = await _context.Quizzes
                .Include(q => q.Class)
                .Include(q => q.Subject)
                .Include(q => q.Questions)
                .Include(q => q.Attempts)
                .FirstOrDefaultAsync(q => q.Id == id && q.CreatedById == teacherId);

            if (quiz == null) return NotFound();
            return View(quiz);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var teacherId = _userManager.GetUserId(User);

            var quiz = await _context.Quizzes
                .Include(q => q.Questions)
                    .ThenInclude(q => q.Options)
                .Include(q => q.Attempts)
                    .ThenInclude(a => a.Answers)
                .FirstOrDefaultAsync(q => q.Id == id && q.CreatedById == teacherId);

            if (quiz == null) return NotFound();

            foreach (var attempt in quiz.Attempts)
                _context.QuizAnswers.RemoveRange(attempt.Answers);
            _context.QuizAttempts.RemoveRange(quiz.Attempts);

            foreach (var question in quiz.Questions)
                _context.QuestionOptions.RemoveRange(question.Options);
            _context.Questions.RemoveRange(quiz.Questions);

            _context.Quizzes.Remove(quiz);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Quiz deleted.";
            return RedirectToAction(nameof(Index));
        }

        // ═════════════════════════════════════════════════════════════
        //  STUDENT
        // ═════════════════════════════════════════════════════════════

        // ─── Quiz list ───────────────────────────────────────────────

        [Authorize(Roles = "Student")]
        public async Task<IActionResult> StudentIndex(int? subjectId, int? classId)
        {
            var studentId = _userManager.GetUserId(User)!;

            var enrolledClassIds = await _context.ClassEnrollments
                .Where(e => e.StudentId == studentId)
                .Select(e => e.ClassId)
                .ToListAsync();

            var now = DateTime.Now;

            var query = _context.Quizzes
                .Where(q => q.IsPublished
                    && !q.IsHidden
                    && q.ClassId != null
                    && enrolledClassIds.Contains(q.ClassId.Value)
                    && (q.StartDate == null || q.StartDate <= now)
                    && (q.EndDate == null || q.EndDate >= now))
                .Include(q => q.Subject)
                .Include(q => q.Class)
                .Include(q => q.Questions)
                .AsQueryable();

            if (subjectId.HasValue)
                query = query.Where(q => q.SubjectId == subjectId.Value);
            if (classId.HasValue)
                query = query.Where(q => q.ClassId == classId.Value);

            var quizzes = await query
                .OrderBy(q => q.Subject!.Name)
                .ThenBy(q => q.Title)
                .ToListAsync();

            var attemptedQuizIds = await _context.QuizAttempts
                .Where(a => a.StudentId == studentId)
                .Select(a => a.QuizId)
                .ToListAsync();

            var subjectIds = await _context.SubjectAllocations
                .Where(a => enrolledClassIds.Contains(a.ClassId))
                .Select(a => a.SubjectId)
                .Distinct()
                .ToListAsync();

            ViewBag.Subjects = await _context.Subjects
                .Where(s => subjectIds.Contains(s.Id))
                .OrderBy(s => s.Name)
                .ToListAsync();

            ViewBag.Classes = await _context.Classes
                .Where(c => enrolledClassIds.Contains(c.Id))
                .ToListAsync();

            ViewBag.AttemptedQuizIds = attemptedQuizIds;
            ViewBag.SelectedSubject = subjectId;
            ViewBag.SelectedClass = classId;

            return View(quizzes);
        }

        // ─── Password step ───────────────────────────────────────────

        [Authorize(Roles = "Student")]
        public async Task<IActionResult> EnterPassword(int id)
        {
            var studentId = _userManager.GetUserId(User)!;

            var quiz = await _context.Quizzes
                .Include(q => q.Class)
                .Include(q => q.Subject)
                .FirstOrDefaultAsync(q => q.Id == id);
            if (quiz == null) return NotFound();

            if (!await IsEnrolledAsync(studentId, quiz.ClassId)) return Forbid();

            if (await HasAttemptedAsync(id, studentId))
            {
                TempData["ErrorMessage"] = "You have already attempted this quiz.";
                return RedirectToAction(nameof(StudentIndex));
            }

            if (QuizStatus.GetStatus(quiz) != "Active")
            {
                TempData["ErrorMessage"] = "This quiz is not available right now.";
                return RedirectToAction(nameof(StudentIndex));
            }

            if (string.IsNullOrEmpty(quiz.Password))
                return RedirectToAction(nameof(Attempt), new { id });

            return View(quiz);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> VerifyPassword(int id, string? password)
        {
            var studentId = _userManager.GetUserId(User)!;

            var quiz = await _context.Quizzes.FindAsync(id);
            if (quiz == null) return NotFound();

            if (!await IsEnrolledAsync(studentId, quiz.ClassId)) return Forbid();

            if (QuizStatus.GetStatus(quiz) != "Active")
            {
                TempData["ErrorMessage"] = "This quiz is not available right now.";
                return RedirectToAction(nameof(StudentIndex));
            }

            if (!string.Equals(quiz.Password, password, StringComparison.Ordinal))
            {
                TempData["ErrorMessage"] = "Incorrect password. Please try again.";
                return RedirectToAction(nameof(EnterPassword), new { id });
            }

            HttpContext.Session.SetString($"quiz_pw_{id}", "verified");
            return RedirectToAction(nameof(Attempt), new { id });
        }

        // ─── Take the quiz ───────────────────────────────────────────

        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Attempt(int id)
        {
            var studentId = _userManager.GetUserId(User)!;

            if (await HasAttemptedAsync(id, studentId))
            {
                TempData["ErrorMessage"] = "You have already attempted this quiz.";
                return RedirectToAction(nameof(StudentIndex));
            }

            var quiz = await _context.Quizzes
                .Include(q => q.Questions)
                    .ThenInclude(q => q.Options)
                .Include(q => q.Class)
                .Include(q => q.Subject)
                .FirstOrDefaultAsync(q => q.Id == id);
            if (quiz == null) return NotFound();

            if (!await IsEnrolledAsync(studentId, quiz.ClassId)) return Forbid();

            var startKey = $"quiz_start_{id}";
            var started = long.TryParse(HttpContext.Session.GetString(startKey), out var startTicks);

            if (started)
            {
                // already inside the quiz: only block if the teacher pulled it back
                if (!quiz.IsPublished || quiz.IsHidden)
                {
                    TempData["ErrorMessage"] = "This quiz is no longer available.";
                    return RedirectToAction(nameof(StudentIndex));
                }
            }
            else if (QuizStatus.GetStatus(quiz) != "Active")
            {
                TempData["ErrorMessage"] = "This quiz is not available right now.";
                return RedirectToAction(nameof(StudentIndex));
            }

            if (!string.IsNullOrEmpty(quiz.Password)
                && HttpContext.Session.GetString($"quiz_pw_{id}") != "verified")
                return RedirectToAction(nameof(EnterPassword), new { id });

            if (!quiz.Questions.Any())
            {
                TempData["ErrorMessage"] = "This quiz has no questions yet.";
                return RedirectToAction(nameof(StudentIndex));
            }

            // The clock starts the first time the page opens and is kept on the
            // server, so refreshing the page does not restart the timer.
            DateTime start;
            if (started)
            {
                start = new DateTime(startTicks, DateTimeKind.Utc);
            }
            else
            {
                start = DateTime.UtcNow;
                HttpContext.Session.SetString(startKey, start.Ticks.ToString());
            }

            var elapsed = (int)(DateTime.UtcNow - start).TotalSeconds;
            ViewBag.RemainingSeconds = Math.Max(0, quiz.TimeLimitMinutes * 60 - elapsed);

            return View(quiz);
        }

        // ─── Submit ──────────────────────────────────────────────────

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> SubmitAttempt(int quizId, IFormCollection form)
        {
            var studentId = _userManager.GetUserId(User)!;

            if (await HasAttemptedAsync(quizId, studentId))
            {
                TempData["ErrorMessage"] = "You have already attempted this quiz.";
                return RedirectToAction(nameof(StudentIndex));
            }

            var quiz = await _context.Quizzes
                .Include(q => q.Questions)
                    .ThenInclude(q => q.Options)
                .FirstOrDefaultAsync(q => q.Id == quizId);
            if (quiz == null) return NotFound();

            if (!await IsEnrolledAsync(studentId, quiz.ClassId)) return Forbid();

            // Must have opened the quiz page first (this also proves the
            // password and date rules were checked).
            var startKey = $"quiz_start_{quizId}";
            if (!long.TryParse(HttpContext.Session.GetString(startKey), out var startTicks))
            {
                TempData["ErrorMessage"] =
                    "Your quiz session has expired. Please open the quiz again from the list.";
                return RedirectToAction(nameof(StudentIndex));
            }

            var elapsed = (DateTime.UtcNow - new DateTime(startTicks, DateTimeKind.Utc)).TotalSeconds;
            var overdue = elapsed > quiz.TimeLimitMinutes * 60 + GraceSeconds;

            var attempt = new QuizAttempt
            {
                QuizId = quizId,
                StudentId = studentId,
                TotalPoints = quiz.Questions.Sum(q => q.Points),
                SubmittedAt = DateTime.Now,
                Score = 0,
                GradingStatus = "Pending"
            };

            int score = 0;
            bool hasManual = false;

            foreach (var question in quiz.Questions.OrderBy(q => q.OrderIndex))
            {
                var answer = new QuizAnswer
                {
                    QuestionId = question.Id,
                    AnswerText = string.Empty,
                    SelectedOptionIds = string.Empty,
                    TeacherFeedback = string.Empty,
                    IsCorrect = null,
                    PointsAwarded = 0
                };

                if (question.QuestionType == "MCQ" || question.QuestionType == "Dropdown")
                {
                    var raw = form[$"textAnswers[{question.Id}]"].ToString();

                    if (int.TryParse(raw, out var optionId))
                    {
                        var option = question.Options.FirstOrDefault(o => o.Id == optionId);
                        var correct = option?.IsCorrect ?? false;

                        answer.AnswerText = option?.OptionText ?? string.Empty;
                        answer.SelectedOptionIds = option != null ? raw : string.Empty;
                        answer.IsCorrect = correct;
                        answer.PointsAwarded = (correct && !overdue) ? question.Points : 0;
                    }
                    else
                    {
                        answer.IsCorrect = false; // left blank
                    }

                    score += answer.PointsAwarded;
                }
                else if (question.QuestionType == "Checkbox")
                {
                    var validIds = question.Options.Select(o => o.Id).ToHashSet();
                    var selectedIds = new List<int>();

                    foreach (var v in form[$"checkboxAnswers[{question.Id}]"])
                    {
                        if (int.TryParse(v, out var oid) && validIds.Contains(oid)
                            && !selectedIds.Contains(oid))
                            selectedIds.Add(oid);
                    }

                    var correctIds = question.Options
                        .Where(o => o.IsCorrect)
                        .Select(o => o.Id)
                        .ToList();

                    answer.SelectedOptionIds = string.Join(",", selectedIds);
                    answer.AnswerText = string.Join(",", question.Options
                        .Where(o => selectedIds.Contains(o.Id))
                        .Select(o => o.OptionText));

                    var correct = correctIds.Count > 0
                        && !correctIds.Except(selectedIds).Any()
                        && !selectedIds.Except(correctIds).Any();

                    answer.IsCorrect = correct;
                    answer.PointsAwarded = (correct && !overdue) ? question.Points : 0;
                    score += answer.PointsAwarded;
                }
                else
                {
                    // ShortAnswer / Paragraph: teacher grades these by hand
                    var text = form[$"textAnswers[{question.Id}]"].ToString();
                    if (text.Length > 4000) text = text.Substring(0, 4000);

                    answer.AnswerText = text;
                    answer.IsCorrect = null;
                    hasManual = true;
                }

                attempt.Answers.Add(answer);
            }

            attempt.Score = score;
            attempt.GradingStatus = hasManual ? "Pending" : "Graded";

            _context.QuizAttempts.Add(attempt);
            await _context.SaveChangesAsync();

            HttpContext.Session.Remove(startKey);
            HttpContext.Session.Remove($"quiz_pw_{quizId}");

            if (overdue)
                TempData["ErrorMessage"] =
                    "The time limit had passed, so your multiple-choice answers were not scored.";

            return RedirectToAction(nameof(AttemptResult), new { id = attempt.Id });
        }

        // ─── Result ──────────────────────────────────────────────────

        [Authorize(Roles = "Student")]
        public async Task<IActionResult> AttemptResult(int id)
        {
            var studentId = _userManager.GetUserId(User);

            var attempt = await _context.QuizAttempts
                .Include(a => a.Quiz)
                    .ThenInclude(q => q!.Class)
                .Include(a => a.Quiz)
                    .ThenInclude(q => q!.Subject)
                .Include(a => a.Student)
                .FirstOrDefaultAsync(a => a.Id == id && a.StudentId == studentId);

            if (attempt == null) return NotFound();
            return View(attempt);
        }

        // ═════════════════════════════════════════════════════════════
        //  HELPERS
        // ═════════════════════════════════════════════════════════════

        private async Task<Quiz?> FindOwnedQuiz(int id)
        {
            var teacherId = _userManager.GetUserId(User);
            return await _context.Quizzes
                .FirstOrDefaultAsync(q => q.Id == id && q.CreatedById == teacherId);
        }

        private Task<bool> IsEnrolledAsync(string studentId, int? classId)
        {
            if (!classId.HasValue) return Task.FromResult(false);
            return _context.ClassEnrollments
                .AnyAsync(e => e.StudentId == studentId && e.ClassId == classId.Value);
        }

        private Task<bool> HasAttemptedAsync(int quizId, string studentId)
        {
            return _context.QuizAttempts
                .AnyAsync(a => a.QuizId == quizId && a.StudentId == studentId);
        }

        private async Task LoadTeacherViewBags()
        {
            ViewBag.Allocations = await TeacherQueries.ForTeacher(
                _context, _userManager.GetUserId(User)!);
        }

        private async Task<IActionResult> ReShowCreate(string error, int? allocationId)
        {
            TempData["ErrorMessage"] = error;
            await LoadTeacherViewBags();
            ViewBag.SelectedAllocation = allocationId;
            return View("Create");
        }
    }
}
using System;

namespace EduTaskVLE.Models
{
    public class QuizAttempt
    {
        public int Id { get; set; }

        public int QuizId { get; set; }
        public Quiz? Quiz { get; set; }

        public string StudentId { get; set; } = string.Empty;
        public ApplicationUser? Student { get; set; }

        public int Score { get; set; }
        public int TotalQuestions { get; set; }

        public DateTime SubmittedAt { get; set; } = DateTime.Now;

        public List<QuizAnswer> Answers { get; set; } = new();
    }
}
using System;
using System.Collections.Generic;

namespace EduTaskVLE.Models
{
    public class QuizAttempt
    {
        public int Id { get; set; }

        public int QuizId { get; set; }
        public Quiz? Quiz { get; set; }

        public string StudentId { get; set; } = string.Empty;
        public ApplicationUser? Student { get; set; }

        // ✅ Total points earned
        public int Score { get; set; }

        // ✅ Total possible points
        public int TotalPoints { get; set; }

        // ✅ Grading status
        // "Pending" — has ungraded manual questions
        // "Graded" — all questions graded
        public string GradingStatus { get; set; } = "Pending";

        public DateTime SubmittedAt { get; set; } = DateTime.Now;

        public List<QuizAnswer> Answers { get; set; } = new();
    }
}
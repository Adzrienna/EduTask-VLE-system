namespace EduTaskVLE.Models
{
    public class QuizAnswer
    {
        public int Id { get; set; }

        public int AttemptId { get; set; }
        public QuizAttempt? Attempt { get; set; }

        public int QuestionId { get; set; }
        public Question? Question { get; set; }

        // ✅ For MCQ, Dropdown, ShortAnswer, Paragraph
        // stores the text answer or selected option text
        public string AnswerText { get; set; } = string.Empty;

        // ✅ For Checkbox — stores selected option IDs as comma-separated
        // e.g. "1,3,5"
        public string SelectedOptionIds { get; set; } = string.Empty;

        // ✅ Auto-graded for MCQ, Checkbox, Dropdown
        // Null for ShortAnswer and Paragraph — teacher grades manually
        public bool? IsCorrect { get; set; }

        // ✅ Points awarded — set by system for auto, by teacher for manual
        public int PointsAwarded { get; set; } = 0;

        // ✅ Teacher feedback per answer (optional)
        public string TeacherFeedback { get; set; } = string.Empty;
    }
}
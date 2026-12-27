using System.ComponentModel.DataAnnotations;

namespace EduTaskVLE.Models
{
    public class Question
    {
        public int Id { get; set; }

        public int QuizId { get; set; }
        public Quiz? Quiz { get; set; }

        [Required]
        public string QuestionText { get; set; } = string.Empty;

        // ✅ Question type
        // "MCQ", "Checkbox", "Dropdown", "ShortAnswer", "Paragraph"
        [Required]
        public string QuestionType { get; set; } = "MCQ";

        // ✅ Points for this question
        public int Points { get; set; } = 1;

        // ✅ Order/sequence number
        public int OrderIndex { get; set; } = 0;

        // ✅ For MCQ, Checkbox, Dropdown — options stored as list
        public List<QuestionOption> Options { get; set; } = new();

        // ✅ For ShortAnswer and Paragraph — no options needed
        // ✅ For MCQ and Dropdown — only one correct answer
        // ✅ For Checkbox — multiple correct answers marked on options

        public List<QuizAnswer> Answers { get; set; } = new();
    }
}
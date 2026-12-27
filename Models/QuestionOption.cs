using System.ComponentModel.DataAnnotations;

namespace EduTaskVLE.Models
{
    public class QuestionOption
    {
        public int Id { get; set; }

        public int QuestionId { get; set; }
        public Question? Question { get; set; }

        [Required]
        public string OptionText { get; set; } = string.Empty;

        // ✅ Marks this option as correct
        // For MCQ/Dropdown — only one option has IsCorrect = true
        // For Checkbox — multiple options can have IsCorrect = true
        public bool IsCorrect { get; set; } = false;

        // ✅ Display order
        public int OrderIndex { get; set; } = 0;
    }
}
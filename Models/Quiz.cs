using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace EduTaskVLE.Models
{
    public class Quiz
    {
        public int Id { get; set; }

        [Required]
        public string Title { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        // Linked to a class
        public int? ClassId { get; set; }
        public Class? Class { get; set; }

        public string CreatedById { get; set; } = string.Empty;
        public ApplicationUser? CreatedBy { get; set; }

        // Time limit in minutes
        [Required]
        [Range(1, 300)]
        public int TimeLimitMinutes { get; set; } = 30;

        public bool IsPublished { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public List<Question> Questions { get; set; } = new();
        public List<QuizAttempt> Attempts { get; set; } = new();
    }
}
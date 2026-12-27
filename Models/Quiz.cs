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

        // ✅ Linked to both Subject and Class
        public int? SubjectId { get; set; }
        public Subject? Subject { get; set; }

        public int? ClassId { get; set; }
        public Class? Class { get; set; }

        public string CreatedById { get; set; } = string.Empty;
        public ApplicationUser? CreatedBy { get; set; }

        [Required]
        [Range(1, 300)]
        public int TimeLimitMinutes { get; set; } = 30;

        // ✅ Publish control
        public bool IsPublished { get; set; } = false;

        // ✅ Hide from students without unpublishing
        public bool IsHidden { get; set; } = false;

        // ✅ Schedule — optional open and close dates
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }

        // ✅ Optional password protection
        public string? Password { get; set; }

        // ✅ Teacher controls if student sees their score
        public bool ShowResultToStudent { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public List<Question> Questions { get; set; } = new();
        public List<QuizAttempt> Attempts { get; set; } = new();
        public int? SubjectAllocationId { get; set; }
        public SubjectAllocation? SubjectAllocation { get; set; }
    }
}
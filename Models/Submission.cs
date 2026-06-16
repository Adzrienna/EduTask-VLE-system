using System;
using System.ComponentModel.DataAnnotations;

namespace EduTaskVLE.Models
{
    public class Submission
    {
        public int Id { get; set; }

        public int HomeworkId { get; set; }
        public Homework? Homework { get; set; }

        public string StudentId { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
        public DateTime SubmittedAt { get; set; } = DateTime.Now;

        // ✅ Teacher feedback
        public string TeacherComment { get; set; } = string.Empty;
        public DateTime? CommentedAt { get; set; }
    }
}
using System;
using System.ComponentModel.DataAnnotations;

namespace EduTaskVLE.Models
{
    public class Announcement
    {
        public int Id { get; set; }

        [Required]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Content { get; set; } = string.Empty;

        // ✅ Type: "Class", "School", "System"
        public string Type { get; set; } = "School";

        // ✅ If Type = "Class", link to specific class
        public int? ClassId { get; set; }
        public Class? Class { get; set; }

        public string PostedById { get; set; } = string.Empty;
        public ApplicationUser? PostedBy { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public bool IsActive { get; set; } = true;
    }
}
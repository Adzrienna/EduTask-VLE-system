using System;
using System.ComponentModel.DataAnnotations;

namespace EduTaskVLE.Models
{
    public class Notes
    {
        public int Id { get; set; }

        [Required]
        public string Title { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string FilePath { get; set; } = string.Empty;

        public DateTime UploadDate { get; set; } = DateTime.Now;

        public string TeacherId { get; set; } = string.Empty;

        // ✅ Nullable — so existing records don't break
        public int? ClassId { get; set; }
        public Class? Class { get; set; }
        public int? SubjectAllocationId { get; set; }
        public SubjectAllocation? SubjectAllocation { get; set; }
    }
}
using System.ComponentModel.DataAnnotations;

namespace EduTaskVLE.Models
{
    // A Class is a homeroom group, e.g. "1 Oxford" in Form 1
    public class Class
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string ClassName { get; set; } = string.Empty;

        [Required]
        [Range(1, 6)]
        public int FormLevel { get; set; }

        // OLD fields - kept temporarily so the system still builds.
        // They are removed in Step 5. Do not use them in new code.
        public int? SubjectId { get; set; }
        public Subject? Subject { get; set; }
        public string? TeacherId { get; set; }
        public ApplicationUser? Teacher { get; set; }

        public List<ClassEnrollment> Enrollments { get; set; } = new();
        public List<Homework> Homeworks { get; set; } = new();
        public List<Notes> Notes { get; set; } = new();

        // NEW
        public List<SubjectAllocation> Allocations { get; set; } = new();
    }
}
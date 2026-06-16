using System.ComponentModel.DataAnnotations;

namespace EduTaskVLE.Models
{
    public class Class
    {
        public int Id { get; set; }

        [Required]
        public string ClassName { get; set; } = string.Empty;

        // ✅ Linked to subject
        public int SubjectId { get; set; }
        public Subject? Subject { get; set; }

        // ✅ Teacher who manages this class
        public string TeacherId { get; set; } = string.Empty;
        public ApplicationUser? Teacher { get; set; }

        // ✅ Students enrolled
        public List<ClassEnrollment> Enrollments { get; set; } = new();

        // ✅ Homework and Notes linked to this class
        public List<Homework> Homeworks { get; set; } = new();
        public List<Notes> Notes { get; set; } = new();
    }
}
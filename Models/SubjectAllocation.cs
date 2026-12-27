using System.ComponentModel.DataAnnotations;

namespace EduTaskVLE.Models
{
    // One row = one teacher teaches one subject to one class
    // e.g. 1 Oxford + Sejarah + Cikgu Azimah
    public class SubjectAllocation
    {
        public int Id { get; set; }

        public int ClassId { get; set; }
        public Class? Class { get; set; }

        public int SubjectId { get; set; }
        public Subject? Subject { get; set; }

        [Required]
        public string TeacherId { get; set; } = string.Empty;
        public ApplicationUser? Teacher { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
using System.ComponentModel.DataAnnotations;

namespace EduTaskVLE.Models
{
    // A Subject is just a name in the school's master list, e.g. "Sejarah"
    public class Subject
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        // OLD fields - removed in Step 5
        public string? TeacherId { get; set; }
        public ApplicationUser? Teacher { get; set; }
        public List<Class> Classes { get; set; } = new();

        // NEW
        public List<SubjectAllocation> Allocations { get; set; } = new();
    }
}
using System.ComponentModel.DataAnnotations;

namespace EduTaskVLE.Models
{
    public class Subject
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        // ✅ Teacher who owns this subject
        public string TeacherId { get; set; } = string.Empty;
        public ApplicationUser? Teacher { get; set; }

        // ✅ Classes under this subject
        public List<Class> Classes { get; set; } = new();
    }
}
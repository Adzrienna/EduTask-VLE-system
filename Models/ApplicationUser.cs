using Microsoft.AspNetCore.Identity;

namespace EduTaskVLE.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public DateTime? LastLoginAt { get; set; }
        public bool IsFirstLogin { get; set; } = true;

        // NEW: the student's form (1-6). Null for teachers and admins.
        public int? FormLevel { get; set; }
    }
}
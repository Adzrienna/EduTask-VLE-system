using Microsoft.AspNetCore.Identity;

namespace EduTaskVLE.Models
{
    public class ApplicationUser : IdentityUser
    {
        // Role will be: "Student", "Teacher", or "Admin"
        public string FullName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public DateTime? LastLoginAt { get; set; }
    }
}
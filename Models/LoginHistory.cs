using System;

namespace EduTaskVLE.Models
{
    public class LoginHistory
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public DateTime LoginAt { get; set; } = DateTime.Now;
    }
}
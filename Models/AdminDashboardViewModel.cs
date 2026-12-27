namespace EduTaskVLE.Models
{
    public class AdminDashboardViewModel
    {
        public string FullName { get; set; } = string.Empty;
        public int TotalStudents { get; set; }
        public int TotalTeachers { get; set; }
        public int TotalHomework { get; set; }
        public int TotalNotes { get; set; }
        public List<UserWithRoleViewModel> Users { get; set; } = new();
    }

    public class UserWithRoleViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public DateTime? LastLoginAt { get; set; }
        public bool IsFirstLogin { get; set; }
    }
}
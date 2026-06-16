using EduTaskVLE.Models;

namespace EduTaskVLE.Models
{
    public class TeacherDashboardViewModel
    {
        public string FullName { get; set; } = string.Empty;
        public int TotalHomework { get; set; }
        public int TotalNotes { get; set; }
        public int TotalQuizzes { get; set; }
        public int TotalAnnouncements { get; set; }
        public List<Homework> RecentHomework { get; set; } = new();
        public List<Notes> RecentNotes { get; set; } = new();
        public List<Quiz> RecentQuizzes { get; set; } = new();
        public List<Announcement> RecentAnnouncements { get; set; } = new();
    }
}
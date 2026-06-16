using EduTaskVLE.Models;

namespace EduTaskVLE.Models
{
    public class StudentDashboardViewModel
    {
        public string FullName { get; set; } = string.Empty;
        public int TotalHomework { get; set; }
        public int TotalNotes { get; set; }
        public List<Homework> UpcomingHomework { get; set; } = new();
        public List<Notes> RecentNotes { get; set; } = new();
        public List<ClassEnrollment> EnrolledClasses { get; set; } = new();
        public int TotalAnnouncements { get; set; }
        public List<Announcement> RecentAnnouncements { get; set; } = new();
        public int TotalQuizzes { get; set; }
        public List<Quiz> RecentQuizzes { get; set; } = new();
    }
}
namespace EduTaskVLE.Models
{
    public class ClassEnrollment
    {
        public int Id { get; set; }

        public int ClassId { get; set; }
        public Class? Class { get; set; }

        // ✅ Student enrolled
        public string StudentId { get; set; } = string.Empty;
        public ApplicationUser? Student { get; set; }

        public DateTime EnrolledAt { get; set; } = DateTime.Now;
    }
}
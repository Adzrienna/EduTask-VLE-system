namespace EduTaskVLE.Models
{
    public static class QuizStatus
    {
        public static string GetStatus(Quiz quiz)
        {
            if (!quiz.IsPublished)
                return "Draft";

            if (quiz.IsHidden)
                return "Hidden";

            var now = DateTime.Now;

            if (quiz.StartDate.HasValue && quiz.StartDate > now)
                return "Upcoming";

            if (quiz.EndDate.HasValue && quiz.EndDate < now)
                return "Closed";

            return "Active";
        }

        public static string GetBadgeColor(string status) => status switch
        {
            "Active" => "success",
            "Upcoming" => "primary",
            "Closed" => "secondary",
            "Hidden" => "warning",
            "Draft" => "dark",
            _ => "secondary"
        };

        public static bool IsAccessibleToStudent(Quiz quiz)
        {
            var status = GetStatus(quiz);
            return status == "Active";
        }
    }
}
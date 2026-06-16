namespace EduTaskVLE.Models
{
    public class QuizAnswer
    {
        public int Id { get; set; }

        public int AttemptId { get; set; }
        public QuizAttempt? Attempt { get; set; }

        public int QuestionId { get; set; }
        public Question? Question { get; set; }

        //  "A", "B", "C", or "D"
        public string SelectedAnswer { get; set; } = string.Empty;

        public bool IsCorrect { get; set; }
    }
}
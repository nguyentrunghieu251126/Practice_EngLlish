using System.ComponentModel.DataAnnotations;

namespace VocabApp.Models
{
    /// <summary>Bảng QuizAttempts – một lần làm bài trắc nghiệm (lịch sử làm bài)</summary>
    public class QuizAttempt
    {
        public int Id { get; set; }

        public int LessonId { get; set; }
        public Lesson? Lesson { get; set; }

        /// <summary>"en-vi" = Anh → Việt, "vi-en" = Việt → Anh</summary>
        [Required, StringLength(10)]
        public string Mode { get; set; } = "en-vi";

        public int TotalQuestions { get; set; }
        public int AnsweredCount { get; set; }
        public int CorrectCount { get; set; }

        public DateTime StartedAt { get; set; }
        public DateTime SubmittedAt { get; set; } = DateTime.Now;
        public int DurationSeconds { get; set; }

        public List<QuizAnswer> Answers { get; set; } = new();
    }
}

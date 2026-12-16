using System.ComponentModel.DataAnnotations;

namespace VocabApp.Models
{
    /// <summary>Bảng Lessons – bài học thuộc 1 trình độ, ví dụ: Lesson 1</summary>
    public class Lesson
    {
        public int Id { get; set; }

        public int LevelId { get; set; }
        public Level? Level { get; set; }

        [Required, StringLength(150)]
        public string Title { get; set; } = "";

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public List<VocabWord> Words { get; set; } = new();

        /// <summary>Đoạn văn đọc hiểu – mỗi chủ đề 1 đoạn</summary>
        public List<LessonPassage> Passages { get; set; } = new();

        public List<QuizAttempt> Attempts { get; set; } = new();
    }
}

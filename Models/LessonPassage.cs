using System.ComponentModel.DataAnnotations;

namespace VocabApp.Models
{
    /// <summary>Bảng LessonPassages – đoạn văn đọc hiểu của 1 chủ đề trong bài học (mỗi chủ đề 1 đoạn)</summary>
    public class LessonPassage
    {
        public int Id { get; set; }

        public int LessonId { get; set; }
        public Lesson? Lesson { get; set; }

        /// <summary>Tên chủ đề (EDUCATION, TRAVEL...). null = từ không có chủ đề</summary>
        [StringLength(100)]
        public string? Topic { get; set; }

        [Required]
        public string Content { get; set; } = "";

        /// <summary>Bản dịch tiếng Việt (không bắt buộc)</summary>
        public string? Translation { get; set; }

        public int SortOrder { get; set; }
    }
}

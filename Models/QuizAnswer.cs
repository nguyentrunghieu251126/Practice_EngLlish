using System.ComponentModel.DataAnnotations;

namespace VocabApp.Models
{
    /// <summary>
    /// Bảng QuizAnswers – từng câu trả lời trong 1 lần làm bài.
    /// Lưu lại nội dung câu hỏi/đáp án tại thời điểm làm bài, nên sửa hoặc xoá từ vựng sau này
    /// thì lịch sử vẫn giữ nguyên.
    /// </summary>
    public class QuizAnswer
    {
        public int Id { get; set; }

        public int QuizAttemptId { get; set; }
        public QuizAttempt? QuizAttempt { get; set; }

        [Required, StringLength(300)]
        public string Question { get; set; } = "";

        [Required, StringLength(300)]
        public string CorrectAnswer { get; set; } = "";

        /// <summary>null = bỏ trống (chưa làm)</summary>
        [StringLength(300)]
        public string? SelectedAnswer { get; set; }

        public bool IsCorrect { get; set; }

        public int SortOrder { get; set; }
    }
}

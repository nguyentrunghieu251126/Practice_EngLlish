// LỚP HỖ TRỢ (ViewModel) – chỉ dùng để truyền dữ liệu cho View/JSON, KHÔNG phải bảng trong CSDL.
namespace VocabApp.ViewModels
{
    /// <summary>Bài làm trắc nghiệm gửi lên khi bấm "Nộp bài"</summary>
    public class SubmitQuizRequest
    {
        public int LessonId { get; set; }
        public string Mode { get; set; } = "en-vi";
        public int DurationSeconds { get; set; }
        public List<SubmitQuizAnswer> Answers { get; set; } = new();
    }
}

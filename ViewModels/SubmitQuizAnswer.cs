// LỚP HỖ TRỢ (ViewModel) – chỉ dùng để truyền dữ liệu cho View/JSON, KHÔNG phải bảng trong CSDL.
namespace VocabApp.ViewModels
{
    /// <summary>Một câu trả lời trong bài nộp (Selected = null nghĩa là bỏ trống)</summary>
    public class SubmitQuizAnswer
    {
        public int WordId { get; set; }
        public string? Selected { get; set; }
    }
}

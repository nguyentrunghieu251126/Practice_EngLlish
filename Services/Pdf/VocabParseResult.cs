// LỚP HỖ TRỢ cho bộ đọc PDF – KHÔNG phải bảng trong CSDL.
namespace VocabApp.Services.Pdf
{
    /// <summary>Kết quả đọc file PDF: danh sách từ, tên bài gợi ý, cảnh báo</summary>
    public class VocabParseResult
    {
        public List<ParsedVocab> Items { get; set; } = new();
        public string? SuggestedTitle { get; set; }
        public List<string> Warnings { get; set; } = new();
    }
}

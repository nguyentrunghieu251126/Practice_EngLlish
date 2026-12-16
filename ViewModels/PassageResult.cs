// LỚP HỖ TRỢ (ViewModel) – chỉ dùng để truyền dữ liệu cho View/JSON, KHÔNG phải bảng trong CSDL.
namespace VocabApp.ViewModels
{
    /// <summary>Kết quả tạo đoạn văn trả về cho trình duyệt</summary>
    public class PassageResult
    {
        public string Passage { get; set; } = "";
        public string? Translation { get; set; }
        public string Source { get; set; } = "";
        public int WordCount { get; set; }
        public string? Error { get; set; }
    }
}

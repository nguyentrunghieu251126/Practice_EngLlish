// LỚP HỖ TRỢ (ViewModel) – chỉ dùng để truyền dữ liệu cho View/JSON, KHÔNG phải bảng trong CSDL.
namespace VocabApp.ViewModels
{
    /// <summary>Yêu cầu tạo đoạn văn cho 1 chủ đề</summary>
    public class PassageRequest
    {
        public string? Title { get; set; }
        public string? Topic { get; set; }        // chủ đề của đoạn văn (EDUCATION, TRAVEL...)
        public string? LevelName { get; set; }    // trình độ (IELTS 3.5...) để AI chọn độ khó phù hợp
        public bool UseAi { get; set; }
        public List<WordRowVM> Words { get; set; } = new();        // từ của chủ đề – bắt buộc dùng
        public List<WordRowVM> ExtraWords { get; set; } = new();   // từ nhóm OTHERS – dùng thêm nếu hợp ngữ cảnh
    }
}

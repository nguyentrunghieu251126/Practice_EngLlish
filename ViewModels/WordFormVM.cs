// LỚP HỖ TRỢ (ViewModel) – chỉ dùng để truyền dữ liệu cho View/JSON, KHÔNG phải bảng trong CSDL.
namespace VocabApp.ViewModels
{
    /// <summary>Dữ liệu form Thêm / Sửa 1 từ vựng trong trang bài học</summary>
    public class WordFormVM
    {
        public int Id { get; set; }              // 0 = thêm mới
        public int LessonId { get; set; }
        public string? Topic { get; set; }
        public string? Word { get; set; }
        public string? PartOfSpeech { get; set; }
        public string? Meaning { get; set; }
        public string? ExampleEn { get; set; }
        public string? ExampleVi { get; set; }
        public string? ReturnTab { get; set; }   // quay lại đúng tab sau khi lưu (words / reading)
    }
}

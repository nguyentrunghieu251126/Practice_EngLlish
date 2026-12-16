// LỚP HỖ TRỢ (ViewModel) – chỉ dùng để truyền dữ liệu cho View/JSON, KHÔNG phải bảng trong CSDL.
namespace VocabApp.ViewModels
{
    /// <summary>Một dòng từ vựng trên form xem trước</summary>
    public class WordRowVM
    {
        public bool Include { get; set; } = true;
        public string? Topic { get; set; }
        public string? Word { get; set; }
        public string? PartOfSpeech { get; set; }
        public string? Meaning { get; set; }
        public string? ExampleEn { get; set; }
        public string? ExampleVi { get; set; }
    }
}

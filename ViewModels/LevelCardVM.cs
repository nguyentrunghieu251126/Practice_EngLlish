// LỚP HỖ TRỢ (ViewModel) – chỉ dùng để truyền dữ liệu cho View/JSON, KHÔNG phải bảng trong CSDL.
namespace VocabApp.ViewModels
{
    /// <summary>Thẻ danh mục trên trang chủ</summary>
    public class LevelCardVM
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string? Description { get; set; }
        public int LessonCount { get; set; }
        public int WordCount { get; set; }
    }
}

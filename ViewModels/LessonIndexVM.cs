// LỚP HỖ TRỢ (ViewModel) – chỉ dùng để truyền dữ liệu cho View/JSON, KHÔNG phải bảng trong CSDL.
using VocabApp.Models;

namespace VocabApp.ViewModels
{
    /// <summary>Trang danh sách bài học của 1 trình độ</summary>
    public class LessonIndexVM
    {
        public Level Level { get; set; } = new();
        public List<LessonCardVM> Lessons { get; set; } = new();
    }
}

// LỚP HỖ TRỢ (ViewModel) – chỉ dùng để truyền dữ liệu cho View/JSON, KHÔNG phải bảng trong CSDL.
namespace VocabApp.ViewModels
{
    /// <summary>Thẻ bài học trong trang danh sách bài học</summary>
    public class LessonCardVM
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public int WordCount { get; set; }
        public bool HasPassage { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<string> Topics { get; set; } = new();
        public int? BestEnVi { get; set; }   // điểm cao nhất (%) phần Anh → Việt
        public int? BestViEn { get; set; }   // điểm cao nhất (%) phần Việt → Anh
    }
}

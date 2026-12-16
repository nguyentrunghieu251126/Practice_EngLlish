// LỚP HỖ TRỢ (ViewModel) – chỉ dùng để truyền dữ liệu cho View/JSON, KHÔNG phải bảng trong CSDL.
using System.ComponentModel.DataAnnotations;

namespace VocabApp.ViewModels
{
    /// <summary>Form xem trước sau khi đọc PDF (hoặc nhập tay) – người dùng rà soát rồi mới lưu.</summary>
    public class ImportPreviewVM
    {
        public int LevelId { get; set; }
        public string LevelName { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập tên bài học")]
        [StringLength(150)]
        [Display(Name = "Tên bài học")]
        public string Title { get; set; } = "";

        public string? FileName { get; set; }
        public List<string> Warnings { get; set; } = new();
        public List<WordRowVM> Words { get; set; } = new();
    }
}

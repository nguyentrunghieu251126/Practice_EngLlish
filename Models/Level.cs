using System.ComponentModel.DataAnnotations;

namespace VocabApp.Models
{
    /// <summary>Bảng Levels – danh mục trình độ, ví dụ: IELTS 2.5, IELTS 3.5</summary>
    public class Level
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên danh mục")]
        [StringLength(100)]
        [Display(Name = "Tên danh mục")]
        public string Name { get; set; } = "";

        [StringLength(300)]
        [Display(Name = "Mô tả")]
        public string? Description { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public List<Lesson> Lessons { get; set; } = new();
    }
}

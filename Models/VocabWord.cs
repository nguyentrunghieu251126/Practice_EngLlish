using System.ComponentModel.DataAnnotations;

namespace VocabApp.Models
{
    /// <summary>Bảng VocabWords – một từ vựng trong bài học</summary>
    public class VocabWord
    {
        public int Id { get; set; }

        public int LessonId { get; set; }
        public Lesson? Lesson { get; set; }

        [StringLength(100)]
        public string? Topic { get; set; }

        [Required, StringLength(150)]
        public string Word { get; set; } = "";

        [StringLength(20)]
        public string? PartOfSpeech { get; set; }

        [Required, StringLength(300)]
        public string Meaning { get; set; } = "";

        [StringLength(500)]
        public string? ExampleEn { get; set; }

        [StringLength(500)]
        public string? ExampleVi { get; set; }

        public int SortOrder { get; set; }
    }
}

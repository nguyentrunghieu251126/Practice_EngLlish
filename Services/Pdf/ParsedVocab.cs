// LỚP HỖ TRỢ cho bộ đọc PDF – KHÔNG phải bảng trong CSDL.
namespace VocabApp.Services.Pdf
{
    /// <summary>Một từ vựng đọc được từ bảng trong PDF</summary>
    public class ParsedVocab
    {
        public string Topic { get; set; } = "";
        public string Word { get; set; } = "";
        public string PartOfSpeech { get; set; } = "";
        public string Meaning { get; set; } = "";
        public string ExampleEn { get; set; } = "";
        public string ExampleVi { get; set; } = "";
    }
}

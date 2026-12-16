// LỚP HỖ TRỢ cho bộ đọc PDF – KHÔNG phải bảng trong CSDL.
namespace VocabApp.Services.Pdf
{
    /// <summary>Dữ liệu thô của 1 trang PDF: các chữ và các đường kẻ</summary>
    public class PdfPageData
    {
        public double Width { get; set; }
        public double Height { get; set; }
        public List<PdfWordBox> Words { get; set; } = new();
        public List<PdfBox> Boxes { get; set; } = new();
    }
}

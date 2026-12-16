// LỚP HỖ TRỢ cho bộ đọc PDF – KHÔNG phải bảng trong CSDL.
namespace VocabApp.Services.Pdf
{
    /// <summary>Một chữ trên trang PDF kèm khung bao (toạ độ tính từ TRÊN xuống)</summary>
    public record PdfWordBox(string Text, double Left, double Right, double Top, double Bottom)
    {
        public double CenterX => (Left + Right) / 2;
        public double CenterY => (Top + Bottom) / 2;
    }
}

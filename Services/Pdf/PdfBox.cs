// LỚP HỖ TRỢ cho bộ đọc PDF – KHÔNG phải bảng trong CSDL.
namespace VocabApp.Services.Pdf
{
    /// <summary>Khung bao của một đường kẻ / hình chữ nhật vẽ trên trang PDF</summary>
    public record PdfBox(double Left, double Top, double Right, double Bottom)
    {
        public double Width => Right - Left;
        public double Height => Bottom - Top;
    }
}

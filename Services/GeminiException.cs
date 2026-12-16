// LỚP HỖ TRỢ – lỗi khi gọi Gemini, kèm câu thông báo dễ hiểu cho người dùng (không phải bảng CSDL).
namespace VocabApp.Services
{
    public class GeminiException : Exception
    {
        public GeminiException(string message) : base(message) { }
    }
}

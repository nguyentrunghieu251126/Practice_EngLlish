# VocabUp – Website học từ vựng tiếng Anh (ASP.NET Core MVC .NET 10)

## Chức năng
1. **Trang chủ**: hiện các danh mục trình độ (IELTS 3.5, IELTS 4.5, ...) + nút **Thêm danh mục**, đổi tên hoặc xoá danh mục.
2. **Bấm vào danh mục**: hiện các bài học (Lesson 1, Lesson 2, ...) + nút **Thêm bài học mới**.
3. **Thêm bài học từ PDF**: tải file PDF lên → hệ thống tự đọc bảng từ vựng → hiện **form xem trước**.
   Ở form này bạn có thể sửa từng ô, bỏ tick từ không muốn thêm, thêm dòng mới, tạo đoạn văn. Chỉ khi bấm **Xác nhận** thì bài học mới được lưu.
   Không có PDF thì dùng **Nhập thủ công**.
4. **Trong từng bài học**:
   - Tab *Từ vựng*: danh sách từ theo chủ đề, có nút nghe phát âm, có thể che nghĩa để tự kiểm tra.
   - **1. Anh → Việt**: trắc nghiệm 4 đáp án (phím 1–4 để chọn, Enter để qua câu tiếp).
   - **2. Việt → Anh**: gõ từ tiếng Anh, có gợi ý chữ cái và đáp án kèm câu ví dụ.
   - **3. Đọc đoạn văn** 150–200 từ: các từ vựng được tô màu, bấm vào từ để xem nghĩa, nghe cả đoạn, xem bản dịch.
   - Kết thúc mỗi phần luyện có điểm và danh sách từ sai, có nút **Làm lại câu sai**.

## Cấu trúc file PDF được hỗ trợ
Bảng 4 cột **CHỦ ĐỀ | TỪ VỰNG | Ý NGHĨA | VÍ DỤ** (giống file mẫu "Listening Lesson 2"):
- Bảng có thể kéo dài nhiều trang; ô chủ đề có thể gộp nhiều hàng.
- Từ loại nằm trong ngoặc: `analyze (v)`, `in charge of (adj)`.
- Cột ví dụ: câu tiếng Anh trước, câu tiếng Việt sau (tự tách làm 2).
- Từ bị lặp (ví dụ trang 2 lặp lại trang 1) sẽ tự bỏ.
- Tên bài tự lấy từ dòng `Listening Lesson 2 | Page 1` nếu có.
- Không hỗ trợ PDF dạng ảnh scan (không có chữ để đọc).

## Cấu trúc project
```
VocabApp/
├── Controllers/
│   ├── LevelsController.cs     # danh mục trình độ
│   └── LessonsController.cs    # bài học, upload PDF, xem trước, xác nhận, luyện tập
├── Models/
│   ├── Entities.cs             # Level, Lesson, VocabWord
│   └── ViewModels.cs
├── Data/AppDbContext.cs        # EF Core + tạo dữ liệu mẫu
├── Services/
│   ├── VocabTableParser.cs     # thuật toán đọc bảng (dựa vào toạ độ chữ + đường kẻ)
│   ├── PdfVocabReader.cs       # đọc PDF bằng thư viện PdfPig
│   └── PassageService.cs       # tạo đoạn văn (ghép câu ví dụ hoặc AI Gemini)
├── Views/Levels, Views/Lessons
└── wwwroot/js/practice.js, preview.js
```

## Chạy trên máy bằng VS Code
Cần cài:
- .NET 10 SDK
- SQL Server (Express hoặc Developer) – dùng chung với các đồ án khác cũng được
- Extension **C# Dev Kit** cho VS Code

1. Mở thư mục `VocabApp` bằng VS Code.
2. Sửa chuỗi kết nối trong `appsettings.json` nếu cần:
   ```json
   "DefaultConnection": "Server=localhost;Database=VocabAppDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
   ```
   Dùng SQL Express thì đổi thành `Server=.\\SQLEXPRESS;...`
3. Mở Terminal trong VS Code:
   ```
   dotnet restore
   dotnet watch run
   ```
4. Mở trình duyệt theo địa chỉ hiện trong terminal (vd: http://localhost:5006).

**Không cần tạo bảng bằng tay**: lần chạy đầu, app tự tạo database, các bảng (`Levels`, `Lessons`, `VocabWords`) và 2 danh mục mẫu IELTS 3.5 / IELTS 4.5.

## (Không bắt buộc) Viết đoạn văn bằng AI
Mặc định, nút **Ghép từ câu ví dụ** nối các câu ví dụ trong file thành đoạn văn khoảng 150–200 từ, kèm bản dịch. Cách này miễn phí và không cần mạng.

Muốn có đoạn văn mạch lạc hơn:
1. Lấy API key miễn phí tại https://aistudio.google.com/apikey
2. Dán vào `appsettings.json`:
   ```json
   "Gemini": { "ApiKey": "AIza....", "Model": "gemini-2.5-flash" }
   ```
3. Nút **Viết bằng AI** sẽ hoạt động (ở form xem trước và trong phần sửa đoạn văn).

> Không đưa API key lên GitHub công khai.

## Đưa lên SmarterASP.NET
1. **Tạo website**: Control Panel → Websites → chọn **.NET Core / ASP.NET Core 10**.
2. **Tạo database**: Databases → MSSQL → Create. Sau đó bấm **Connection String Examples** để lấy thông tin.
3. **Sửa `appsettings.json`** bằng chuỗi kết nối của SmarterASP, ví dụ:
   ```json
   "DefaultConnection": "Data Source=SQL1234.site4now.net;Initial Catalog=db_abc123_vocab;User Id=db_abc123_vocab_admin;Password=MAT_KHAU;TrustServerCertificate=True;MultipleActiveResultSets=true"
   ```
4. **Publish**:
   ```
   dotnet publish -c Release -o ./publish
   ```
5. **Upload**: dùng FileZilla (thông tin FTP trong mục *Websites → FTP*) hoặc File Manager, chép **toàn bộ nội dung bên trong** thư mục `publish` vào thư mục gốc của website (thường là `site1`).
6. Mở địa chỉ website (vd: `http://abc123-001-site1.xtempurl.com`). Lần truy cập đầu, app tự tạo bảng trong database.

Nếu gặp lỗi:
- **HTTP 500.30**: thường do sai chuỗi kết nối hoặc chưa chọn .NET 10 cho website. Kiểm tra lại bước 1 và 3.
- **Muốn xem lỗi chi tiết**: trong `publish/web.config` đặt `stdoutLogEnabled="true"`, tạo thư mục `logs`, rồi đọc file log trong đó.
- **Upload PDF lớn bị lỗi**: app giới hạn 10 MB, file từ vựng bình thường chỉ vài trăm KB.

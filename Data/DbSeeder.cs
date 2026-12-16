using Microsoft.EntityFrameworkCore;
using VocabApp.Models;

namespace VocabApp.Data
{
    /// <summary>LỚP HỖ TRỢ – tạo CSDL và dữ liệu mẫu khi app khởi động (không phải bảng).</summary>
    public static class DbSeeder
    {
        public static void Init(AppDbContext db)
        {
            // Chưa có CSDL → tạo CSDL + toàn bộ bảng
            db.Database.EnsureCreated();

            // CSDL tạo từ phiên bản trước chưa có các bảng mới → tạo thêm (không mất dữ liệu cũ)
            db.Database.ExecuteSqlRaw(@"
IF OBJECT_ID(N'dbo.LessonPassages', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LessonPassages (
        Id          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LessonPassages PRIMARY KEY,
        LessonId    INT           NOT NULL,
        Topic       NVARCHAR(100) NULL,
        Content     NVARCHAR(MAX) NOT NULL,
        Translation NVARCHAR(MAX) NULL,
        SortOrder   INT           NOT NULL,
        CONSTRAINT FK_LessonPassages_Lessons_LessonId FOREIGN KEY (LessonId) REFERENCES dbo.Lessons(Id) ON DELETE CASCADE
    );
    CREATE INDEX IX_LessonPassages_LessonId ON dbo.LessonPassages(LessonId);
END");
            db.Database.ExecuteSqlRaw(@"
IF OBJECT_ID(N'dbo.QuizAttempts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.QuizAttempts (
        Id              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_QuizAttempts PRIMARY KEY,
        LessonId        INT           NOT NULL,
        Mode            NVARCHAR(10)  NOT NULL,
        TotalQuestions  INT           NOT NULL,
        AnsweredCount   INT           NOT NULL,
        CorrectCount    INT           NOT NULL,
        StartedAt       DATETIME2     NOT NULL,
        SubmittedAt     DATETIME2     NOT NULL,
        DurationSeconds INT           NOT NULL,
        CONSTRAINT FK_QuizAttempts_Lessons_LessonId FOREIGN KEY (LessonId) REFERENCES dbo.Lessons(Id) ON DELETE CASCADE
    );
    CREATE INDEX IX_QuizAttempts_LessonId ON dbo.QuizAttempts(LessonId);
END
IF OBJECT_ID(N'dbo.QuizAnswers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.QuizAnswers (
        Id             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_QuizAnswers PRIMARY KEY,
        QuizAttemptId  INT           NOT NULL,
        Question       NVARCHAR(300) NOT NULL,
        CorrectAnswer  NVARCHAR(300) NOT NULL,
        SelectedAnswer NVARCHAR(300) NULL,
        IsCorrect      BIT           NOT NULL,
        SortOrder      INT           NOT NULL,
        CONSTRAINT FK_QuizAnswers_QuizAttempts_QuizAttemptId FOREIGN KEY (QuizAttemptId) REFERENCES dbo.QuizAttempts(Id) ON DELETE CASCADE
    );
    CREATE INDEX IX_QuizAnswers_QuizAttemptId ON dbo.QuizAnswers(QuizAttemptId);
END");

            // Danh mục mặc định: mỗi lần chạy, danh mục nào còn thiếu (so theo tên) thì tự thêm vào.
            // Muốn bỏ hẳn 1 danh mục mặc định thì xoá dòng tương ứng trong danh sách này.
            var defaults = new[]
            {
                ("IELTS 2.5", "Từ vựng cơ bản"),
                ("IELTS 3.5", "Từ vựng nền tảng"),
                ("IELTS 4.5", "Từ vựng trung cấp"),
            };
            var existing = db.Levels.Select(l => l.Name).ToList();
            bool added = false;
            foreach (var (name, desc) in defaults)
            {
                if (existing.Any(n => string.Equals(n.Trim(), name, StringComparison.OrdinalIgnoreCase))) continue;
                db.Levels.Add(new Level { Name = name, Description = desc });
                added = true;
            }
            if (added) db.SaveChanges();
        }
    }
}

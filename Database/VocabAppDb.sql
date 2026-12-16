-- =============================================================
-- CSDL website học từ vựng VocabUp
-- KHÔNG bắt buộc: app tự tạo CSDL khi chạy lần đầu.
-- Dùng file này nếu muốn tự tạo trong SSMS / để đưa vào báo cáo.
-- (Trên hosting: bỏ 3 dòng CREATE DATABASE / GO / USE ở đầu)
-- =============================================================
CREATE DATABASE VocabAppDb;
GO
USE VocabAppDb;
GO

CREATE TABLE Levels (                       -- danh mục trình độ
    Id          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Levels PRIMARY KEY,
    Name        NVARCHAR(100) NOT NULL,
    Description NVARCHAR(300) NULL,
    CreatedAt   DATETIME2     NOT NULL DEFAULT SYSDATETIME()
);

CREATE TABLE Lessons (                      -- bài học
    Id        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Lessons PRIMARY KEY,
    LevelId   INT           NOT NULL,
    Title     NVARCHAR(150) NOT NULL,
    CreatedAt DATETIME2     NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT FK_Lessons_Levels_LevelId FOREIGN KEY (LevelId) REFERENCES Levels(Id) ON DELETE CASCADE
);
CREATE INDEX IX_Lessons_LevelId ON Lessons(LevelId);

CREATE TABLE VocabWords (                   -- từ vựng
    Id           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_VocabWords PRIMARY KEY,
    LessonId     INT           NOT NULL,
    Topic        NVARCHAR(100) NULL,
    Word         NVARCHAR(150) NOT NULL,
    PartOfSpeech NVARCHAR(20)  NULL,
    Meaning      NVARCHAR(300) NOT NULL,
    ExampleEn    NVARCHAR(500) NULL,
    ExampleVi    NVARCHAR(500) NULL,
    SortOrder    INT           NOT NULL DEFAULT 0,
    CONSTRAINT FK_VocabWords_Lessons_LessonId FOREIGN KEY (LessonId) REFERENCES Lessons(Id) ON DELETE CASCADE
);
CREATE INDEX IX_VocabWords_LessonId ON VocabWords(LessonId);

CREATE TABLE LessonPassages (               -- đoạn văn đọc hiểu: mỗi chủ đề 1 đoạn
    Id          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LessonPassages PRIMARY KEY,
    LessonId    INT           NOT NULL,
    Topic       NVARCHAR(100) NULL,
    Content     NVARCHAR(MAX) NOT NULL,
    Translation NVARCHAR(MAX) NULL,
    SortOrder   INT           NOT NULL,
    CONSTRAINT FK_LessonPassages_Lessons_LessonId FOREIGN KEY (LessonId) REFERENCES Lessons(Id) ON DELETE CASCADE
);
CREATE INDEX IX_LessonPassages_LessonId ON LessonPassages(LessonId);

CREATE TABLE QuizAttempts (                 -- lịch sử: mỗi lần làm bài trắc nghiệm
    Id              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_QuizAttempts PRIMARY KEY,
    LessonId        INT          NOT NULL,
    Mode            NVARCHAR(10) NOT NULL,  -- 'en-vi' hoặc 'vi-en'
    TotalQuestions  INT          NOT NULL,
    AnsweredCount   INT          NOT NULL,
    CorrectCount    INT          NOT NULL,
    StartedAt       DATETIME2    NOT NULL,
    SubmittedAt     DATETIME2    NOT NULL,
    DurationSeconds INT          NOT NULL,
    CONSTRAINT FK_QuizAttempts_Lessons_LessonId FOREIGN KEY (LessonId) REFERENCES Lessons(Id) ON DELETE CASCADE
);
CREATE INDEX IX_QuizAttempts_LessonId ON QuizAttempts(LessonId);

CREATE TABLE QuizAnswers (                  -- từng câu trả lời trong 1 lần làm bài
    Id             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_QuizAnswers PRIMARY KEY,
    QuizAttemptId  INT           NOT NULL,
    Question       NVARCHAR(300) NOT NULL,
    CorrectAnswer  NVARCHAR(300) NOT NULL,
    SelectedAnswer NVARCHAR(300) NULL,     -- NULL = bỏ trống
    IsCorrect      BIT           NOT NULL,
    SortOrder      INT           NOT NULL,
    CONSTRAINT FK_QuizAnswers_QuizAttempts_QuizAttemptId FOREIGN KEY (QuizAttemptId) REFERENCES QuizAttempts(Id) ON DELETE CASCADE
);
CREATE INDEX IX_QuizAnswers_QuizAttemptId ON QuizAnswers(QuizAttemptId);
GO

INSERT INTO Levels (Name, Description) VALUES
(N'IELTS 2.5', N'Từ vựng cơ bản'),
(N'IELTS 3.5', N'Từ vựng nền tảng'),
(N'IELTS 4.5', N'Từ vựng trung cấp'),
(N'IELTS 5.5', N'Từ vựng nâng cao');
GO

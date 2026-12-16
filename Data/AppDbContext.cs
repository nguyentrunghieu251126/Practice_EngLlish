using Microsoft.EntityFrameworkCore;
using VocabApp.Models;

namespace VocabApp.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
        public DbSet<Level> Levels => Set<Level>();
        public DbSet<Lesson> Lessons => Set<Lesson>();
        public DbSet<VocabWord> VocabWords => Set<VocabWord>();
        public DbSet<LessonPassage> LessonPassages => Set<LessonPassage>();
        public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();
        public DbSet<QuizAnswer> QuizAnswers => Set<QuizAnswer>();
    }
}

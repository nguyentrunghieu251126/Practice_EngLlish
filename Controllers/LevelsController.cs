using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VocabApp.Data;
using VocabApp.Models;
using VocabApp.ViewModels;

namespace VocabApp.Controllers
{
    /// <summary>Trang chủ: danh sách trình độ (IELTS 3.5, IELTS 4.5, ...)</summary>
    public class LevelsController : Controller
    {
        private readonly AppDbContext _db;

        public LevelsController(AppDbContext db) => _db = db;

        public IActionResult Index()
        {
            var levels = _db.Levels
                .Select(l => new LevelCardVM
                {
                    Id = l.Id,
                    Name = l.Name,
                    Description = l.Description,
                    LessonCount = l.Lessons.Count,
                    WordCount = l.Lessons.Sum(x => x.Words.Count)
                })
                .ToList()
                // sắp theo tên, so số đúng thứ tự: IELTS 2.5 → 3.5 → 4.5 → 5.5 (không phụ thuộc ngày tạo)
                .OrderBy(l => System.Text.RegularExpressions.Regex.Replace(l.Name, @"\d+", m => m.Value.PadLeft(6, '0')), StringComparer.OrdinalIgnoreCase)
                .ToList();
            return View(levels);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Create(string name, string? description)
        {
            name = (name ?? "").Trim();
            if (name.Length == 0)
            {
                TempData["Error"] = "Tên danh mục không được để trống.";
                return RedirectToAction(nameof(Index));
            }
            if (_db.Levels.Any(l => l.Name == name))
            {
                TempData["Error"] = $"Danh mục \"{name}\" đã tồn tại.";
                return RedirectToAction(nameof(Index));
            }

            _db.Levels.Add(new Level { Name = name, Description = description?.Trim() });
            _db.SaveChanges();
            TempData["Success"] = $"Đã thêm danh mục \"{name}\".";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Edit(int id, string name, string? description)
        {
            var level = _db.Levels.Find(id);
            if (level == null) return NotFound();
            name = (name ?? "").Trim();
            if (name.Length == 0)
            {
                TempData["Error"] = "Tên danh mục không được để trống.";
                return RedirectToAction(nameof(Index));
            }
            level.Name = name;
            level.Description = description?.Trim();
            _db.SaveChanges();
            TempData["Success"] = "Đã cập nhật danh mục.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var level = _db.Levels.Find(id);
            if (level == null) return NotFound();
            _db.Levels.Remove(level);           // xoá kèm bài học + từ vựng (cascade)
            _db.SaveChanges();
            TempData["Success"] = $"Đã xoá danh mục \"{level.Name}\".";
            return RedirectToAction(nameof(Index));
        }

        public IActionResult Error() => View();
    }
}

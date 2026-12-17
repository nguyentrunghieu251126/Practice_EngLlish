using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VocabApp.Data;
using VocabApp.Models;
using VocabApp.ViewModels;
using VocabApp.Services;
using VocabApp.Services.Pdf;

namespace VocabApp.Controllers
{
    public class LessonsController : Controller
    {
        private const long MaxPdfBytes = 10 * 1024 * 1024; // 10 MB

        private readonly AppDbContext _db;
        private readonly PdfVocabReader _pdf;
        private readonly PassageService _passage;
        private readonly ILogger<LessonsController> _logger;

        public LessonsController(AppDbContext db, PdfVocabReader pdf, PassageService passage, ILogger<LessonsController> logger)
        {
            _db = db;
            _pdf = pdf;
            _passage = passage;
            _logger = logger;
        }

        public IActionResult Index(int levelId)
        {
            var level = _db.Levels.Find(levelId);
            if (level == null) return NotFound();

            var lessons = _db.Lessons
                .Where(l => l.LevelId == levelId)
                .OrderBy(l => l.CreatedAt).ThenBy(l => l.Id)
                .Select(l => new LessonCardVM
                {
                    Id = l.Id,
                    Title = l.Title,
                    CreatedAt = l.CreatedAt,
                    WordCount = l.Words.Count,
                    HasPassage = l.Passages.Any(),
                    Topics = l.Words.Where(w => w.Topic != null && w.Topic != "").Select(w => w.Topic!).Distinct().ToList(),
                    BestEnVi = l.Attempts.Where(a => a.Mode == "en-vi" && a.TotalQuestions > 0)
                                         .Max(a => (int?)(a.CorrectCount * 100 / a.TotalQuestions)),
                    BestViEn = l.Attempts.Where(a => a.Mode == "vi-en" && a.TotalQuestions > 0)
                                         .Max(a => (int?)(a.CorrectCount * 100 / a.TotalQuestions))
                })
                .ToList();

            return View(new LessonIndexVM { Level = level, Lessons = lessons });
        }

        public IActionResult Details(int id)
        {
            var lesson = _db.Lessons
                .Include(l => l.Level)
                .Include(l => l.Words)
                .Include(l => l.Passages)
                .FirstOrDefault(l => l.Id == id);
            if (lesson == null) return NotFound();
            lesson.Words = lesson.Words.OrderBy(w => w.SortOrder).ThenBy(w => w.Id).ToList();
            lesson.Passages = lesson.Passages.OrderBy(p => p.SortOrder).ToList();
            ViewBag.AiEnabled = _passage.AiEnabled;
            return View(lesson);
        }

        public IActionResult Create(int levelId)
        {
            var level = _db.Levels.Find(levelId);
            if (level == null) return NotFound();
            ViewBag.Level = level;
            ViewBag.NextTitle = $"Lesson {_db.Lessons.Count(l => l.LevelId == levelId) + 1}";
            return View();
        }

        // POST: đọc PDF → hiện form xem trước (CHƯA lưu)
        [HttpPost, ValidateAntiForgeryToken]
        [RequestSizeLimit(MaxPdfBytes + 1024 * 1024)]
        public IActionResult Upload(int levelId, string? title, IFormFile? file)
        {
            var level = _db.Levels.Find(levelId);
            if (level == null) return NotFound();

            if (file == null || file.Length == 0)
            {
                TempData["Error"] = "Vui lòng chọn file PDF.";
                return RedirectToAction(nameof(Create), new { levelId });
            }
            if (!file.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) || file.Length > MaxPdfBytes)
            {
                TempData["Error"] = "Chỉ nhận file .pdf, dung lượng tối đa 10 MB.";
                return RedirectToAction(nameof(Create), new { levelId });
            }

            VocabParseResult parsed;
            try
            {
                using var stream = file.OpenReadStream();
                parsed = _pdf.Read(stream);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Đọc PDF lỗi");
                TempData["Error"] = "Không đọc được file PDF (file hỏng, có mật khẩu hoặc là ảnh scan).";
                return RedirectToAction(nameof(Create), new { levelId });
            }

            var vm = new ImportPreviewVM
            {
                LevelId = levelId,
                LevelName = level.Name,
                FileName = file.FileName,
                Title = !string.IsNullOrWhiteSpace(title) ? title.Trim()
                        : parsed.SuggestedTitle ?? Path.GetFileNameWithoutExtension(file.FileName),
                Warnings = parsed.Warnings,
                Words = parsed.Items.Select(i => new WordRowVM
                {
                    Topic = i.Topic,
                    Word = i.Word,
                    PartOfSpeech = i.PartOfSpeech,
                    Meaning = i.Meaning,
                    ExampleEn = i.ExampleEn,
                    ExampleVi = i.ExampleVi
                }).ToList()
            };

            ModelState.Clear();   // để form hiển thị giá trị trong vm, không lấy lại giá trị rỗng vừa gửi lên
            ViewBag.AiEnabled = _passage.AiEnabled;
            return View("Preview", vm);
        }

        // GET: nhập tay không cần PDF
        public IActionResult Manual(int levelId, string? title)
        {
            var level = _db.Levels.Find(levelId);
            if (level == null) return NotFound();
            var vm = new ImportPreviewVM
            {
                LevelId = levelId,
                LevelName = level.Name,
                Title = string.IsNullOrWhiteSpace(title) ? $"Lesson {_db.Lessons.Count(l => l.LevelId == levelId) + 1}" : title,
                Words = Enumerable.Range(0, 3).Select(_ => new WordRowVM()).ToList()
            };
            ModelState.Clear();
            ViewBag.AiEnabled = _passage.AiEnabled;
            return View("Preview", vm);
        }

        // POST: người dùng đã rà soát → lưu thành bài học mới
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirm(ImportPreviewVM vm)
        {
            var level = _db.Levels.Find(vm.LevelId);
            if (level == null) return NotFound();
            vm.LevelName = level.Name;

            var rows = (vm.Words ?? new())
                .Where(w => w.Include && !string.IsNullOrWhiteSpace(w.Word) && !string.IsNullOrWhiteSpace(w.Meaning))
                .ToList();
            if (rows.Count == 0)
                ModelState.AddModelError("", "Cần ít nhất 1 từ vựng có đủ \"Từ vựng\" và \"Ý nghĩa\".");

            if (!ModelState.IsValid)
            {
                ViewBag.AiEnabled = _passage.AiEnabled;
                return View("Preview", vm);
            }

            var lesson = new Lesson
            {
                LevelId = vm.LevelId,
                Title = vm.Title.Trim(),
                Words = rows.Select((w, i) => new VocabWord
                {
                    Topic = Clean(w.Topic, 100),
                    Word = Clean(w.Word, 150)!,
                    PartOfSpeech = Clean(w.PartOfSpeech, 20),
                    Meaning = Clean(w.Meaning, 300)!,
                    ExampleEn = Clean(w.ExampleEn, 500),
                    ExampleVi = Clean(w.ExampleVi, 500),
                    SortOrder = i
                }).ToList()
            };
            // mỗi chủ đề 1 đoạn văn: có API key → AI viết (kèm từ nhóm OTHERS nếu hợp),
            // AI lỗi hoặc chưa có key → ghép từ câu ví dụ
            var groups = GroupByTopic(lesson.Words);
            var others = groups.Where(g => IsOthers(g.Key)).SelectMany(g => g.Value).Select(ToRow).ToList();
            var aiResults = new PassageResult?[groups.Count];
            if (_passage.AiEnabled)
            {
                using var gate = new SemaphoreSlim(3);   // tối đa 3 yêu cầu cùng lúc, tránh vượt giới hạn gói miễn phí
                await Task.WhenAll(groups.Select(async (g, i) =>
                {
                    await gate.WaitAsync();
                    try
                    {
                        aiResults[i] = await _passage.GenerateAsync(new PassageRequest
                        {
                            Title = lesson.Title,
                            Topic = g.Key,
                            LevelName = level.Name,
                            UseAi = true,
                            Words = g.Value.Select(ToRow).ToList(),
                            ExtraWords = IsOthers(g.Key) ? new() : others
                        });
                    }
                    finally { gate.Release(); }
                }));
            }

            int order = 0, aiCount = 0;
            string? aiError = null;
            for (int i = 0; i < groups.Count; i++)
            {
                var p = aiResults[i];
                if (p != null && p.Error == null && !string.IsNullOrWhiteSpace(p.Passage)) aiCount++;
                else
                {
                    aiError ??= p?.Error;
                    p = PassageService.ComposeFromExamples(groups[i].Value.Select(ToRow).ToList());
                }
                lesson.Passages.Add(new LessonPassage { Topic = groups[i].Key, Content = p.Passage, Translation = p.Translation, SortOrder = order++ });
            }

            _db.Lessons.Add(lesson);
            _db.SaveChanges();

            TempData["Success"] = $"Đã thêm bài \"{lesson.Title}\" với {rows.Count} từ vựng"
                + (aiCount > 0 ? $", AI đã viết {aiCount}/{groups.Count} đoạn văn." : ".");
            if (aiError != null)
                TempData["Error"] = $"Một số đoạn văn chưa viết được bằng AI nên tạm ghép từ câu ví dụ ({aiError}). Bạn có thể bấm \"Viết bằng AI\" để thử lại.";
            return RedirectToAction(nameof(Details), new { id = lesson.Id });
        }

        // ================================================================ ĐOẠN VĂN THEO CHỦ ĐỀ
        // POST: tạo (lại) đoạn văn.
        //   topic có giá trị → chỉ chủ đề đó ("" = nhóm không có chủ đề)
        //   topic = null, all = false → các chủ đề CHƯA có đoạn văn
        //   topic = null, all = true  → viết lại TẤT CẢ chủ đề
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> GeneratePassages(int lessonId, string? topic, bool useAi, bool all = false)
        {
            var lesson = _db.Lessons.Include(l => l.Level).Include(l => l.Words).Include(l => l.Passages).FirstOrDefault(l => l.Id == lessonId);
            if (lesson == null) return NotFound();

            var allGroups = GroupByTopic(lesson.Words.OrderBy(w => w.SortOrder).ThenBy(w => w.Id));
            var others = allGroups.Where(g => IsOthers(g.Key)).SelectMany(g => g.Value).ToList();

            var groups = topic != null ? allGroups.Where(g => (g.Key ?? "") == topic).ToList()
                       : all ? allGroups
                       : allGroups.Where(g => !lesson.Passages.Any(p => SameTopic(p.Topic, g.Key))).ToList();

            int made = 0;
            var errors = new List<string>();
            foreach (var g in groups)
            {
                var res = await _passage.GenerateAsync(new PassageRequest
                {
                    Title = lesson.Title,
                    Topic = g.Key,
                    LevelName = lesson.Level?.Name,
                    UseAi = useAi,
                    Words = g.Value.Select(ToRow).ToList(),
                    // chủ đề thường: cho AI dùng thêm các từ nhóm OTHERS
                    ExtraWords = IsOthers(g.Key) ? new() : others.Select(ToRow).ToList()
                });
                if (res.Error != null || string.IsNullOrWhiteSpace(res.Passage))
                {
                    errors.Add($"{g.Key ?? "Chung"}: {res.Error}");
                    if (useAi && res.Error != null && res.Error.Contains("API key")) break;   // sai key thì dừng luôn
                    continue;                                                               // giữ nguyên đoạn văn cũ
                }

                var p = lesson.Passages.FirstOrDefault(x => SameTopic(x.Topic, g.Key));
                if (p == null)
                {
                    p = new LessonPassage { LessonId = lesson.Id, Topic = g.Key, SortOrder = lesson.Passages.Count == 0 ? 0 : lesson.Passages.Max(x => x.SortOrder) + 1 };
                    lesson.Passages.Add(p);
                    _db.LessonPassages.Add(p);
                }
                p.Content = res.Passage;
                p.Translation = res.Translation;
                made++;
            }
            _db.SaveChanges();

            if (made > 0) TempData["Success"] = $"Đã {(useAi ? "dùng AI viết" : "tạo")} {made} đoạn văn.";
            else if (errors.Count == 0) TempData["Success"] = "Tất cả chủ đề đều đã có đoạn văn.";
            if (errors.Count > 0) TempData["Error"] = string.Join(" · ", errors.Distinct().Take(3));
            return Redirect(Url.Action(nameof(Details), new { id = lessonId }) + "#reading");
        }

        private static bool IsOthers(string? topic) =>
            topic != null && new[] { "OTHERS", "OTHER", "KHÁC", "KHAC" }.Contains(topic.Trim().ToUpperInvariant());

        // POST: sửa đoạn văn của 1 chủ đề (để trống nội dung = xoá đoạn văn)
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult SavePassage(int lessonId, string? topic, string? content, string? translation)
        {
            var lesson = _db.Lessons.Include(l => l.Passages).FirstOrDefault(l => l.Id == lessonId);
            if (lesson == null) return NotFound();
            var key = string.IsNullOrWhiteSpace(topic) ? null : topic.Trim();
            var p = lesson.Passages.FirstOrDefault(x => SameTopic(x.Topic, key));

            if (string.IsNullOrWhiteSpace(content))
            {
                if (p != null) _db.LessonPassages.Remove(p);
                TempData["Success"] = "Đã xoá đoạn văn.";
            }
            else
            {
                if (p == null)
                {
                    p = new LessonPassage { LessonId = lessonId, Topic = key, SortOrder = lesson.Passages.Count };
                    _db.LessonPassages.Add(p);
                }
                p.Content = content.Trim();
                p.Translation = string.IsNullOrWhiteSpace(translation) ? null : translation.Trim();
                TempData["Success"] = "Đã lưu đoạn văn.";
            }
            _db.SaveChanges();
            return Redirect(Url.Action(nameof(Details), new { id = lessonId }) + "#reading");
        }

        // ================================================================ THÊM / SỬA / XOÁ TỪ VỰNG
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult SaveWord(WordFormVM f)
        {
            var lesson = _db.Lessons.Include(l => l.Words).FirstOrDefault(l => l.Id == f.LessonId);
            if (lesson == null) return NotFound();

            var word = Clean(f.Word, 150);
            var meaning = Clean(f.Meaning, 300);
            if (word == null || meaning == null)
            {
                TempData["Error"] = "Cần nhập đủ \"Từ vựng\" và \"Ý nghĩa\".";
                return BackToLesson(f.LessonId, f.ReturnTab);
            }

            VocabWord? w;
            if (f.Id == 0)
            {
                if (lesson.Words.Any(x => string.Equals(x.Word, word, StringComparison.OrdinalIgnoreCase)))
                {
                    TempData["Error"] = $"Từ \"{word}\" đã có trong bài này.";
                    return BackToLesson(f.LessonId, f.ReturnTab);
                }
                w = new VocabWord { LessonId = lesson.Id, SortOrder = lesson.Words.Count == 0 ? 0 : lesson.Words.Max(x => x.SortOrder) + 1 };
                lesson.Words.Add(w);
                _db.VocabWords.Add(w);
            }
            else
            {
                w = lesson.Words.FirstOrDefault(x => x.Id == f.Id);
                if (w == null) return NotFound();
            }

            w.Topic = Clean(f.Topic, 100);
            w.Word = word;
            w.PartOfSpeech = Clean(f.PartOfSpeech?.Trim('(', ')', ' '), 20);
            w.Meaning = meaning;
            w.ExampleEn = Clean(f.ExampleEn, 500);
            w.ExampleVi = Clean(f.ExampleVi, 500);
            _db.SaveChanges();

            TempData["Success"] = f.Id == 0 ? $"Đã thêm từ \"{word}\"." : $"Đã cập nhật từ \"{word}\".";
            return BackToLesson(f.LessonId, f.ReturnTab);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult DeleteWord(int id, string? returnTab)
        {
            var w = _db.VocabWords.Find(id);
            if (w == null) return NotFound();
            int lessonId = w.LessonId;
            _db.VocabWords.Remove(w);
            _db.SaveChanges();
            TempData["Success"] = $"Đã xoá từ \"{w.Word}\".";
            return BackToLesson(lessonId, returnTab);
        }

        private IActionResult BackToLesson(int lessonId, string? tab) =>
            Redirect(Url.Action(nameof(Details), new { id = lessonId }) + "#" + (tab == "reading" ? "reading" : "words"));

        private static List<KeyValuePair<string?, List<VocabWord>>> GroupByTopic(IEnumerable<VocabWord> words) =>
            words.GroupBy(w => string.IsNullOrWhiteSpace(w.Topic) ? null : w.Topic!.Trim(), StringComparer.OrdinalIgnoreCase)
                 .Select(g => new KeyValuePair<string?, List<VocabWord>>(g.Key, g.ToList()))
                 .ToList();

        private static bool SameTopic(string? a, string? b) =>
            string.Equals(string.IsNullOrWhiteSpace(a) ? null : a.Trim(), string.IsNullOrWhiteSpace(b) ? null : b.Trim(), StringComparison.OrdinalIgnoreCase);

        private static WordRowVM ToRow(VocabWord w) => new()
        {
            Topic = w.Topic,
            Word = w.Word,
            PartOfSpeech = w.PartOfSpeech,
            Meaning = w.Meaning,
            ExampleEn = w.ExampleEn,
            ExampleVi = w.ExampleVi
        };

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Rename(int id, string title)
        {
            var lesson = _db.Lessons.Find(id);
            if (lesson == null) return NotFound();
            if (!string.IsNullOrWhiteSpace(title)) lesson.Title = title.Trim();
            _db.SaveChanges();
            return RedirectToAction(nameof(Index), new { levelId = lesson.LevelId });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var lesson = _db.Lessons.Find(id);
            if (lesson == null) return NotFound();
            int levelId = lesson.LevelId;
            _db.Lessons.Remove(lesson);
            _db.SaveChanges();
            TempData["Success"] = $"Đã xoá bài \"{lesson.Title}\".";
            return RedirectToAction(nameof(Index), new { levelId });
        }

        // ================================================================ TRẮC NGHIỆM + LỊCH SỬ
        private static bool ValidMode(string? mode) => mode == "en-vi" || mode == "vi-en";

        // POST (AJAX): nộp bài → chấm điểm trên server → lưu lịch sử
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult SubmitQuiz([FromBody] SubmitQuizRequest req)
        {
            if (req == null || !ValidMode(req.Mode)) return BadRequest();
            var lesson = _db.Lessons.Include(l => l.Words).FirstOrDefault(l => l.Id == req.LessonId);
            if (lesson == null) return NotFound();

            var words = lesson.Words.ToDictionary(w => w.Id);
            var attempt = new QuizAttempt
            {
                LessonId = lesson.Id,
                Mode = req.Mode,
                DurationSeconds = Math.Clamp(req.DurationSeconds, 0, 24 * 3600),
                SubmittedAt = DateTime.Now
            };
            attempt.StartedAt = attempt.SubmittedAt.AddSeconds(-attempt.DurationSeconds);

            int order = 0;
            foreach (var a in req.Answers ?? new())
            {
                if (!words.TryGetValue(a.WordId, out var w)) continue;
                bool enVi = req.Mode == "en-vi";
                var question = enVi ? w.Word : w.Meaning;
                var correct = enVi ? w.Meaning : w.Word;
                var selected = string.IsNullOrWhiteSpace(a.Selected) ? null : a.Selected.Trim();
                attempt.Answers.Add(new QuizAnswer
                {
                    Question = Cut(question, 300),
                    CorrectAnswer = Cut(correct, 300),
                    SelectedAnswer = selected == null ? null : Cut(selected, 300),
                    IsCorrect = selected != null && string.Equals(selected, correct.Trim(), StringComparison.OrdinalIgnoreCase),
                    SortOrder = order++
                });
            }
            if (attempt.Answers.Count == 0) return BadRequest();

            attempt.TotalQuestions = attempt.Answers.Count;
            attempt.AnsweredCount = attempt.Answers.Count(x => x.SelectedAnswer != null);
            attempt.CorrectCount = attempt.Answers.Count(x => x.IsCorrect);
            _db.QuizAttempts.Add(attempt);
            _db.SaveChanges();

            return Json(AttemptJson(attempt, true));
        }

        // GET (AJAX): lịch sử làm bài của 1 bài học theo dạng bài
        public IActionResult History(int lessonId, string mode)
        {
            if (!ValidMode(mode)) return BadRequest();
            var list = _db.QuizAttempts
                .Where(a => a.LessonId == lessonId && a.Mode == mode)
                .OrderByDescending(a => a.SubmittedAt).ThenByDescending(a => a.Id)
                .Take(50)
                .ToList()
                .Select(a => AttemptJson(a, false));
            return Json(list);
        }

        // GET (AJAX): chi tiết 1 lần làm bài
        public IActionResult Attempt(int id)
        {
            var a = _db.QuizAttempts.Include(x => x.Answers).FirstOrDefault(x => x.Id == id);
            if (a == null) return NotFound();
            return Json(AttemptJson(a, true));
        }

        // POST (AJAX): xoá lịch sử của 1 dạng bài
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult ClearHistory(int lessonId, string mode)
        {
            if (!ValidMode(mode)) return BadRequest();
            var list = _db.QuizAttempts.Where(a => a.LessonId == lessonId && a.Mode == mode).ToList();
            foreach (var a in list) _db.QuizAttempts.Remove(a);
            _db.SaveChanges();
            return Json(new { deleted = list.Count });
        }

        private static object AttemptJson(QuizAttempt a, bool withAnswers) => new
        {
            id = a.Id,
            mode = a.Mode,
            total = a.TotalQuestions,
            answered = a.AnsweredCount,
            correct = a.CorrectCount,
            score = a.TotalQuestions == 0 ? 0 : a.CorrectCount * 100 / a.TotalQuestions,
            duration = a.DurationSeconds,
            submittedAt = a.SubmittedAt.ToString("dd/MM/yyyy HH:mm"),
            answers = withAnswers
                ? a.Answers.OrderBy(x => x.SortOrder).Select(x => new
                {
                    question = x.Question,
                    correctAnswer = x.CorrectAnswer,
                    selected = x.SelectedAnswer,
                    isCorrect = x.IsCorrect
                }).ToList<object>()
                : null
        };

        private static string Cut(string s, int max) => s.Length > max ? s[..max] : s;

        private static string? Clean(string? s, int max)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            s = System.Text.RegularExpressions.Regex.Replace(s.Trim(), @"\s+", " ");
            return s.Length > max ? s[..max] : s;
        }
    }
}

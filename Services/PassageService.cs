using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using VocabApp.ViewModels;

namespace VocabApp.Services
{
    /// <summary>
    /// Tạo đoạn văn đọc hiểu cho 1 chủ đề của bài học.
    ///  - Viết bằng AI (Gemini, cần Gemini:ApiKey trong appsettings.json): khoảng 200 từ, dùng từ của chủ đề
    ///    + các từ nhóm OTHERS, kèm bản dịch tiếng Việt.
    ///  - Ghép từ câu ví dụ: luôn chạy được, không cần mạng, nhưng ngắn (bằng tổng các câu ví dụ).
    /// </summary>
    public class PassageService
    {
        private readonly HttpClient _http;
        private readonly IConfiguration _config;
        private readonly ILogger<PassageService> _logger;

        public PassageService(HttpClient http, IConfiguration config, ILogger<PassageService> logger)
        {
            _http = http;
            _config = config;
            _logger = logger;
        }

        public bool AiEnabled => !string.IsNullOrWhiteSpace(_config["Gemini:ApiKey"]);

        public async Task<PassageResult> GenerateAsync(PassageRequest req)
        {
            var words = req.Words.Where(w => !string.IsNullOrWhiteSpace(w.Word)).ToList();
            if (words.Count == 0)
                return new PassageResult { Error = "Chưa có từ vựng nào để tạo đoạn văn." };

            if (!req.UseAi) return ComposeFromExamples(words);

            if (!AiEnabled)
                return new PassageResult { Error = "Chưa cấu hình Gemini:ApiKey trong appsettings.json nên chưa dùng được AI." };
            try
            {
                return await GenerateWithGeminiAsync(req, words);
            }
            catch (GeminiException ex)
            {
                return new PassageResult { Error = ex.Message };
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Gọi Gemini lỗi");
                return new PassageResult { Error = "Không kết nối được AI (Gemini). Kiểm tra mạng rồi thử lại." };
            }
        }

        // ------------------------------------------------------------ ghép từ câu ví dụ
        public static PassageResult ComposeFromExamples(List<WordRowVM> words)
        {
            string[] enLinks = { "", "Also, ", "In addition, ", "Then, ", "Besides, ", "After that, " };
            string[] viLinks = { "", "Ngoài ra, ", "Thêm vào đó, ", "Sau đó, ", "Bên cạnh đó, ", "Tiếp theo, " };

            var groups = words.GroupBy(w => string.IsNullOrWhiteSpace(w.Topic) ? "" : w.Topic!.Trim()).ToList();
            var topics = groups.Select(g => g.Key).Where(k => k != "").Select(k => k.ToLowerInvariant()).ToList();

            var en = new StringBuilder();
            var vi = new StringBuilder();
            if (topics.Count > 0)
            {
                en.Append($"This text is about {JoinEn(topics)}. ");
                vi.Append($"Đoạn văn này nói về {JoinVi(topics)}. ");
            }

            int link = 0;
            foreach (var g in groups)
            {
                foreach (var w in g)
                {
                    if (CountWords(en.ToString()) >= 190) break;
                    var s = w.ExampleEn?.Trim();
                    if (string.IsNullOrEmpty(s)) s = $"The word \"{w.Word}\" means \"{w.Meaning}\".";
                    var sv = w.ExampleVi?.Trim();

                    en.Append(WithLink(enLinks[link % enLinks.Length], s)).Append(' ');
                    if (!string.IsNullOrEmpty(sv)) vi.Append(WithLink(viLinks[link % viLinks.Length], sv)).Append(' ');
                    link++;
                }
            }

            if (CountWords(en.ToString()) < 150)
            {
                en.Append("All of these words are useful in daily life, and they often appear in the IELTS test. ");
                en.Append("Try to read this text again and use each new word in a sentence of your own.");
                vi.Append("Tất cả những từ này đều hữu ích trong cuộc sống hằng ngày và thường xuất hiện trong bài thi IELTS. ");
                vi.Append("Hãy đọc lại đoạn văn và tự đặt một câu với mỗi từ mới.");
            }

            var passage = en.ToString().Trim();
            return new PassageResult
            {
                Passage = passage,
                Translation = vi.ToString().Trim(),
                Source = "Ghép từ câu ví dụ",
                WordCount = CountWords(passage)
            };
        }

        private static string WithLink(string link, string sentence)
        {
            if (link == "" || sentence.Length == 0) return sentence;
            // giữ nguyên chữ hoa cho "I" và từ viết hoa toàn bộ
            var first = sentence.Split(' ')[0];
            bool keep = first == "I" || first.All(c => !char.IsLetter(c) || char.IsUpper(c)) && first.Length > 1;
            var body = keep ? sentence : char.ToLowerInvariant(sentence[0]) + sentence[1..];
            return link + body;
        }

        private static string JoinEn(List<string> items) =>
            items.Count == 1 ? items[0] : string.Join(", ", items.Take(items.Count - 1)) + " and " + items[^1];

        private static string JoinVi(List<string> items) =>
            items.Count == 1 ? items[0] : string.Join(", ", items.Take(items.Count - 1)) + " và " + items[^1];

        public static int CountWords(string s) => Regex.Matches(s, @"[\p{L}\p{N}'-]+").Count;

        // ------------------------------------------------------------ Gemini
        private static string? _autoModel;   // model tự dò được (dùng chung cho mọi request)

        private string BaseUrl => (_config["Gemini:BaseUrl"] ?? "https://generativelanguage.googleapis.com/v1beta").TrimEnd('/');

        private async Task<PassageResult> GenerateWithGeminiAsync(PassageRequest req, List<WordRowVM> words)
        {
            var extra = req.ExtraWords.Where(w => !string.IsNullOrWhiteSpace(w.Word)
                                                  && !words.Any(x => string.Equals(x.Word, w.Word, StringComparison.OrdinalIgnoreCase))).ToList();
            string List(IEnumerable<WordRowVM> ws) => string.Join("\n", ws.Select(w =>
                $"- {w.Word}{(string.IsNullOrWhiteSpace(w.PartOfSpeech) ? "" : $" ({w.PartOfSpeech})")}: {w.Meaning}"));

            var topic = string.IsNullOrWhiteSpace(req.Topic) ? "daily life" : req.Topic!.Trim().ToLowerInvariant();
            var prompt =
$@"You are an English teacher for Vietnamese learners at {(string.IsNullOrWhiteSpace(req.LevelName) ? "IELTS 3.5-5.5" : req.LevelName)} level.
Write ONE coherent reading passage of about 200 words (between 180 and 220 words) about the topic ""{topic}"".
Use simple, natural English that fits the level. Give the passage a clear beginning, middle and end (like a short story or article), not a list of sentences.

MUST use ALL of these topic words (you may change the word form, e.g. plural or past tense):
{List(words)}
{(extra.Count > 0 ? $@"
You MAY also use some of these extra words, but ONLY those that fit the topic naturally
(aim for {Math.Min(2, extra.Count)}-{Math.Min(5, extra.Count)} of them; skip any word that would sound forced):
{List(extra)}
" : "")}
Then translate the passage into natural Vietnamese.
Return ONLY JSON: {{""passage"": ""..."", ""translation"": ""...""}}";

            var json = await CallGeminiAsync(prompt);

            using var doc = JsonDocument.Parse(json);
            var parts = doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts");
            var text = string.Concat(parts.EnumerateArray()
                .Where(p => !(p.TryGetProperty("thought", out var t) && t.ValueKind == JsonValueKind.True))
                .Select(p => p.TryGetProperty("text", out var t) ? t.GetString() : ""));
            text = Regex.Replace(text.Trim(), @"^```(json)?|```$", "").Trim();

            using var inner = JsonDocument.Parse(text);
            var passage = inner.RootElement.GetProperty("passage").GetString() ?? "";
            var translation = inner.RootElement.TryGetProperty("translation", out var tr) ? tr.GetString() : null;
            if (passage.Trim().Length == 0) throw new GeminiException("AI không trả về đoạn văn, hãy thử lại.");

            return new PassageResult
            {
                Passage = passage.Trim(),
                Translation = translation?.Trim(),
                Source = "AI (Gemini)",
                WordCount = CountWords(passage)
            };
        }

        /// <summary>Gửi prompt tới Gemini. Nếu tên model không còn tồn tại (404) thì tự dò model "flash" mới nhất rồi gửi lại.</summary>
        private async Task<string> CallGeminiAsync(string prompt)
        {
            var configured = _config["Gemini:Model"];
            // đã từng dò ra model thay thế thì dùng luôn, khỏi gọi lại model cũ bị 404
            var model = _autoModel ?? (!string.IsNullOrWhiteSpace(configured) ? configured.Trim() : "gemini-3.5-flash-lite");

            var (status, body) = await PostAsync(model, prompt);
            if (status == 404)
            {
                // Google thường gợi ý model thay thế ngay trong câu báo lỗi ("... use models/gemini-x-flash ...")
                var hint = Regex.Match(body, @"use models/([\w.\-]+)");
                var found = hint.Success ? hint.Groups[1].Value : await FindFlashModelAsync();
                if (found != null && found != model)
                {
                    _logger.LogInformation("Model Gemini {Old} không còn, chuyển sang {New}", model, found);
                    _autoModel = found;
                    (status, body) = await PostAsync(found, prompt);
                }
            }

            // 503/500/429 = Google đang quá tải: chờ một chút rồi thử lại, xen kẽ model dự phòng (Gemini:FallbackModel)
            var fallback = _config["Gemini:FallbackModel"];
            if (string.IsNullOrWhiteSpace(fallback)) fallback = "gemini-3-flash-preview";
            for (int attempt = 1; attempt <= 3 && (status == 429 || status >= 500); attempt++)
            {
                await Task.Delay(TimeSpan.FromSeconds(1.5 * attempt));
                var retryModel = attempt % 2 == 1 ? fallback.Trim() : model;
                _logger.LogInformation("Gemini báo {Status}, thử lại lần {N} với {Model}", status, attempt, retryModel);
                (status, body) = await PostAsync(retryModel, prompt);
            }

            if (status == 200) return body;
            _logger.LogWarning("Gemini trả về {Status}: {Body}", status, body);
            throw new GeminiException(status switch
            {
                400 when body.Contains("API_KEY", StringComparison.OrdinalIgnoreCase) => "API key Gemini không hợp lệ. Kiểm tra lại Gemini:ApiKey trong appsettings.json.",
                401 or 403 => "API key Gemini không hợp lệ hoặc chưa được bật. Kiểm tra lại Gemini:ApiKey trong appsettings.json.",
                429 => "AI đang hết lượt dùng miễn phí trong lúc này. Đợi khoảng 1 phút rồi thử lại.",
                404 => "Không tìm thấy model Gemini phù hợp. Thử xoá giá trị Gemini:Model trong appsettings.json.",
                >= 500 => "Máy chủ Gemini đang bận, thử lại sau ít phút.",
                _ => $"Gemini báo lỗi (mã {status})."
            });
        }

        private async Task<(int status, string body)> PostAsync(string model, string prompt)
        {
            var name = model.StartsWith("models/") ? model : "models/" + model;
            var body = new
            {
                contents = new[] { new { role = "user", parts = new[] { new { text = prompt } } } },
                generationConfig = new { responseMimeType = "application/json", temperature = 0.8 }
            };
            using var msg = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}/{name}:generateContent")
            {
                Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
            };
            msg.Headers.Add("x-goog-api-key", _config["Gemini:ApiKey"]);
            using var res = await _http.SendAsync(msg);
            return ((int)res.StatusCode, await res.Content.ReadAsStringAsync());
        }

        /// <summary>Lấy danh sách model của tài khoản, chọn bản "flash" có số phiên bản cao nhất (ưu tiên bản chính thức).</summary>
        private async Task<string?> FindFlashModelAsync()
        {
            try
            {
                using var msg = new HttpRequestMessage(HttpMethod.Get, $"{BaseUrl}/models?pageSize=200");
                msg.Headers.Add("x-goog-api-key", _config["Gemini:ApiKey"]);
                using var res = await _http.SendAsync(msg);
                if (!res.IsSuccessStatusCode) return null;
                using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
                var skip = new[] { "lite", "image", "tts", "audio", "live", "embedding", "vision", "thinking" };
                return doc.RootElement.GetProperty("models").EnumerateArray()
                    .Where(m => m.TryGetProperty("supportedGenerationMethods", out var g)
                                && g.EnumerateArray().Any(x => x.GetString() == "generateContent"))
                    .Select(m => m.GetProperty("name").GetString() ?? "")
                    .Where(n => n.Contains("flash") && !skip.Any(k => n.Contains(k)))
                    .OrderBy(n => n.Contains("preview") || n.Contains("exp") ? 1 : 0)
                    .ThenByDescending(n => { var v = Regex.Match(n, @"gemini-(\d+(\.\d+)?)"); return v.Success ? double.Parse(v.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) : 0; })
                    .FirstOrDefault();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Không lấy được danh sách model Gemini");
                return null;
            }
        }
    }
}

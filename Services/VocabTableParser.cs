using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using VocabApp.Services.Pdf;

namespace VocabApp.Services
{
    /// <summary>
    /// Đọc bảng từ vựng dạng: CHỦ ĐỀ | TỪ VỰNG | Ý NGHĨA | VÍ DỤ.
    /// Không phụ thuộc thư viện PDF nào: chỉ cần danh sách chữ (có toạ độ) và các đường kẻ.
    /// </summary>
    public static class VocabTableParser
    {
        private enum Role { Topic, Word, Meaning, Example }

        private class Column
        {
            public double Left, Right;
            public Role Role;
        }

        private static readonly Regex VietChars = new(
            "[àáạảãâầấậẩẫăằắặẳẵèéẹẻẽêềếệểễìíịỉĩòóọỏõôồốộổỗơờớợởỡùúụủũưừứựửữỳýỵỷỹđ]",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex WordPos = new(@"^(.*?)\s*\(([^()]*)\)\s*$", RegexOptions.Compiled);

        public static VocabParseResult Parse(IList<PdfPageData> pages)
        {
            var result = new VocabParseResult();
            List<Column>? layout = null;      // bố cục cột dùng lại cho trang không có tiêu đề/đường kẻ dọc
            string currentTopic = "";
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int p = 0; p < pages.Count; p++)
            {
                var page = pages[p];
                if (page.Words.Count == 0) continue;
                page.Boxes = page.Boxes.Where(b => !(b.Width > page.Width * 0.8 && b.Height > page.Height * 0.5)).ToList();
                result.SuggestedTitle ??= DetectTitle(page);
                page = WithoutPageLabels(page);

                var cols = DetectColumns(page, layout) ?? layout;
                if (cols == null)
                {
                    result.Warnings.Add($"Trang {p + 1}: không nhận ra cột của bảng, đã bỏ qua.");
                    continue;
                }
                layout = cols;

                var rows = ExtractRows(page, cols, ref currentTopic, out bool usedFallback);
                if (usedFallback)
                    result.Warnings.Add($"Trang {p + 1}: không thấy đường kẻ bảng, đã ghép hàng theo vị trí chữ — hãy rà soát kỹ.");

                foreach (var r in rows)
                {
                    if (string.IsNullOrWhiteSpace(r.Word)) continue;
                    var key = r.Word.Trim().ToLowerInvariant();
                    if (!seen.Add(key)) continue;            // file mẫu lặp lại trang 1 ở trang 2
                    result.Items.Add(r);
                }
            }

            if (result.Items.Count == 0)
                result.Warnings.Add("Không đọc được từ vựng nào. File có thể là ảnh scan hoặc không đúng cấu trúc bảng.");
            return result;
        }

        // ---------------------------------------------------------------- cột
        private static List<Column>? DetectColumns(PdfPageData page, List<Column>? previous)
        {
            // 1) Đường kẻ dọc
            var vertical = new List<(double x, double len)>();
            foreach (var b in page.Boxes)
            {
                if (b.Width <= 2.5 && b.Height >= 8) vertical.Add(((b.Left + b.Right) / 2, b.Height));
                else if (b.Width >= 20 && b.Height >= 8)      // ô vẽ bằng khung chữ nhật
                {
                    vertical.Add((b.Left, b.Height));
                    vertical.Add((b.Right, b.Height));
                }
            }

            List<double> xs = new();
            if (vertical.Count > 0)
            {
                var clusters = Cluster(vertical.Select(v => (v.x, v.len)), 3.0);
                double max = clusters.Max(c => c.weight);
                xs = clusters.Where(c => c.weight >= max * 0.3).Select(c => c.pos).OrderBy(x => x).ToList();
            }

            List<Column>? cols = null;
            if (xs.Count >= 4)
            {
                cols = new();
                for (int i = 0; i < xs.Count - 1; i++)
                    cols.Add(new Column { Left = xs[i], Right = xs[i + 1] });
            }

            // 2) Không có đường kẻ dọc: dùng lại bố cục trang trước, nếu chưa có thì dựa vào vị trí bắt đầu dòng chữ
            if (cols == null && previous != null) return null;
            cols ??= ColumnsFromTextStarts(page);
            if (cols == null) return null;

            if (!AssignRoles(page, cols, out bool fromHeader)) return previous;
            if (!fromHeader && previous != null)
            {
                // trang tiếp theo không có tiêu đề cột: nếu đường kẻ khớp với trang trước thì dùng lại bố cục cũ
                bool matches = previous.All(pc => cols.Any(c => Math.Abs(c.Left - pc.Left) < 4 || Math.Abs(c.Right - pc.Left) < 4));
                if (matches) return previous;
            }
            return cols;
        }

        private static List<Column>? ColumnsFromTextStarts(PdfPageData page)
        {
            var lines = GroupLines(page.Words);
            var starts = new List<(double x, double w)>();
            foreach (var line in lines)
            {
                // mỗi "cụm" chữ cách nhau > 15pt coi như bắt đầu ô mới
                PdfWordBox? prev = null;
                foreach (var w in line)
                {
                    if (prev == null || w.Left - prev.Right > 15) starts.Add((w.Left, 1));
                    prev = w;
                }
            }
            if (starts.Count == 0) return null;
            var clusters = Cluster(starts, 6.0);
            double max = clusters.Max(c => c.weight);
            var xs = clusters.Where(c => c.weight >= Math.Max(2, max * 0.15))
                             .Select(c => c.pos - 4).OrderBy(x => x).ToList();
            if (xs.Count < 3) return null;
            var cols = new List<Column>();
            for (int i = 0; i < xs.Count; i++)
                cols.Add(new Column { Left = xs[i], Right = i + 1 < xs.Count ? xs[i + 1] : page.Width });
            return cols;
        }

        private static bool AssignRoles(PdfPageData page, List<Column> cols, out bool fromHeader)
        {
            fromHeader = false;
            // Ưu tiên tiêu đề cột nếu có
            var found = new Dictionary<Role, Column>();
            foreach (var line in GroupLines(page.Words))
            {
                var text = Normalize(string.Join(" ", line.Select(w => w.Text)));
                var keys = new[] { ("CHU DE", Role.Topic), ("TU VUNG", Role.Word), ("Y NGHIA", Role.Meaning), ("VI DU", Role.Example) };
                if (keys.Count(k => text.Contains(k.Item1)) < 3) continue;   // không phải dòng tiêu đề bảng
                foreach (var (key, role) in keys)
                {
                    if (!text.Contains(key)) continue;
                    // tìm cột chứa cụm tiêu đề
                    for (int i = 0; i < line.Count; i++)
                    {
                        var joined = Normalize(string.Join(" ", line.Skip(i).Take(2).Select(w => w.Text)));
                        if (!joined.StartsWith(key)) continue;
                        var cx = line[i].CenterX;
                        var col = cols.FirstOrDefault(c => cx >= c.Left && cx < c.Right);
                        if (col != null) found[role] = col;
                        break;
                    }
                }
            }

            if (found.ContainsKey(Role.Word) && found.ContainsKey(Role.Meaning) && found.ContainsKey(Role.Example))
            {
                foreach (var c in cols) c.Role = (Role)(-1);
                foreach (var kv in found) kv.Value.Role = kv.Key;
                cols.RemoveAll(c => (int)c.Role == -1);
                fromHeader = true;
                return true;
            }

            // Không có tiêu đề: theo thứ tự cột
            if (cols.Count >= 4)
            {
                var last4 = cols.Skip(cols.Count - 4).ToList();
                cols.Clear(); cols.AddRange(last4);
                cols[0].Role = Role.Topic; cols[1].Role = Role.Word; cols[2].Role = Role.Meaning; cols[3].Role = Role.Example;
                return true;
            }
            if (cols.Count == 3)
            {
                cols[0].Role = Role.Word; cols[1].Role = Role.Meaning; cols[2].Role = Role.Example;
                return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- hàng
        private static List<ParsedVocab> ExtractRows(PdfPageData page, List<Column> cols, ref string currentTopic, out bool usedFallback)
        {
            usedFallback = false;
            var wordCol = cols.First(c => c.Role == Role.Word);
            double tableLeft = cols.Min(c => c.Left), tableRight = cols.Max(c => c.Right);

            // Đường kẻ ngang
            var hsegs = new List<(double y, double l, double r)>();
            foreach (var b in page.Boxes)
            {
                if (b.Height <= 2.5 && b.Width >= 15) hsegs.Add(((b.Top + b.Bottom) / 2, b.Left, b.Right));
                else if (b.Height > 2.5 && b.Width >= 15)
                {
                    hsegs.Add((b.Top, b.Left, b.Right));
                    hsegs.Add((b.Bottom, b.Left, b.Right));
                }
            }

            List<double> SeparatorsFor(Column c) =>
                MergeSorted(hsegs.Where(s => Overlap(s.l, s.r, c.Left, c.Right) >= (c.Right - c.Left) * 0.5)
                                 .Select(s => s.y));

            var wordSeps = SeparatorsFor(wordCol);

            // Chữ thuộc bảng (theo cột)
            var tableWords = page.Words.Where(w => w.CenterX >= tableLeft && w.CenterX <= tableRight).ToList();
            Column? ColOf(PdfWordBox w) => cols.FirstOrDefault(c => w.CenterX >= c.Left && w.CenterX < c.Right);

            var rows = new List<(double top, double bottom, List<PdfWordBox> wordWords)>();

            if (wordSeps.Count >= 2)
            {
                double tTop = wordSeps.First(), tBottom = wordSeps.Last();
                tableWords = tableWords.Where(w => w.CenterY > tTop && w.CenterY < tBottom).ToList();
                for (int i = 0; i < wordSeps.Count - 1; i++)
                {
                    double a = wordSeps[i], b = wordSeps[i + 1];
                    if (b - a < 4) continue;
                    var ws = tableWords.Where(w => ColOf(w) == wordCol && w.CenterY > a && w.CenterY < b).ToList();
                    rows.Add((a, b, ws));
                }
            }
            else
            {
                usedFallback = true;
                // bỏ dòng tiêu đề bảng và mọi thứ phía trên nó
                var header = GroupLines(tableWords).FirstOrDefault(l =>
                {
                    var t = Normalize(string.Join(" ", l.Select(w => w.Text)));
                    return t.Contains("TU VUNG") && (t.Contains("Y NGHIA") || t.Contains("VI DU"));
                });
                if (header != null)
                {
                    double hb = header.Max(w => w.Bottom);
                    tableWords = tableWords.Where(w => w.Top > hb).ToList();
                }
                rows = FallbackRows(tableWords.Where(w => ColOf(w) == wordCol).ToList());
            }

            // Bỏ hàng tiêu đề / hàng trống
            rows = rows.Where(r => r.wordWords.Count > 0 && Normalize(JoinCell(r.wordWords, wordCol, false)) != "TU VUNG").ToList();

            // Ô chủ đề (có thể gộp nhiều hàng)
            var topicCol = cols.FirstOrDefault(c => c.Role == Role.Topic);
            var topicCells = new List<(double top, double bottom, string text)>();
            if (topicCol != null)
            {
                var tw = tableWords.Where(w => ColOf(w) == topicCol).ToList();
                var tSeps = usedFallback ? new List<double>() : SeparatorsFor(topicCol);
                // ô chủ đề có thể kéo sang trang sau (không có đường kẻ đáy/đỉnh) → lấy đỉnh/đáy bảng làm biên
                if (tSeps.Count > 0 && wordSeps.Count >= 2)
                    tSeps = MergeSorted(tSeps.Append(wordSeps.First()).Append(wordSeps.Last())
                                             .Where(y => y >= wordSeps.First() - 1 && y <= wordSeps.Last() + 1));
                if (tSeps.Count >= 2)
                {
                    for (int i = 0; i < tSeps.Count - 1; i++)
                    {
                        double a = tSeps[i], b = tSeps[i + 1];
                        var ws = tw.Where(w => w.CenterY > a && w.CenterY < b).ToList();
                        topicCells.Add((a, b, JoinCell(ws, topicCol, true)));
                    }
                }
                else
                {
                    // không có đường kẻ: mỗi khối chữ IN HOA gán cho hàng gần nhất
                    foreach (var block in TextBlocks(tw.Where(w => IsUpper(w.Text))))
                        topicCells.Add((block.Min(w => w.Top), block.Max(w => w.Bottom), JoinCell(block, topicCol, true)));
                }
            }

            bool fallback = usedFallback;
            var list = new List<ParsedVocab>();
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                double center = (r.top + r.bottom) / 2;
                List<PdfWordBox> InRow(Role role)
                {
                    var c = cols.FirstOrDefault(x => x.Role == role);
                    if (c == null) return new();
                    if (!fallback)
                        return tableWords.Where(w => ColOf(w) == c && w.CenterY > r.top && w.CenterY < r.bottom).ToList();
                    // fallback: gom các dòng gần nhau thành khối, gán cả khối cho hàng gần nhất
                    return TextBlocks(tableWords.Where(w => ColOf(w) == c))
                           .Where(b => NearestRow(rows, (b.Min(w => w.Top) + b.Max(w => w.Bottom)) / 2) == i)
                           .SelectMany(b => b).ToList();
                }

                // chủ đề
                if (topicCol != null)
                {
                    string? t = null;
                    if (!usedFallback)
                        t = topicCells.FirstOrDefault(tc => center > tc.top && center < tc.bottom).text;
                    else
                    {
                        var mine = topicCells.Where(tc => NearestRow(rows, (tc.top + tc.bottom) / 2) == i).ToList();
                        if (mine.Count > 0) t = string.Join(" ", mine.Select(m => m.text));
                    }
                    if (!string.IsNullOrWhiteSpace(t) && Normalize(t) != "CHU DE") currentTopic = t.Trim();
                }

                var wordText = JoinCell(r.wordWords, wordCol, false);
                var item = new ParsedVocab
                {
                    Topic = currentTopic,
                    Meaning = JoinCell(InRow(Role.Meaning), null, false),
                };
                var m = WordPos.Match(wordText);
                if (m.Success && m.Groups[1].Value.Length > 0)
                {
                    item.Word = m.Groups[1].Value.Trim();
                    item.PartOfSpeech = m.Groups[2].Value.Trim();
                }
                else item.Word = wordText.Trim();

                SplitExample(JoinCell(InRow(Role.Example), null, false), out var en, out var vi);
                item.ExampleEn = en; item.ExampleVi = vi;
                list.Add(item);
            }
            return list;
        }

        private static List<(double top, double bottom, List<PdfWordBox> wordWords)> FallbackRows(List<PdfWordBox> wordColWords)
        {
            var rows = new List<(double top, double bottom, List<PdfWordBox> wordWords)>();
            List<PdfWordBox>? cur = null;
            foreach (var line in GroupLines(wordColWords))
            {
                bool startNew = cur == null
                    || WordPos.IsMatch(string.Join(" ", cur.Select(w => w.Text)))     // hàng trước đã có (n)/(v)...
                    || line.Min(w => w.Top) - cur.Max(w => w.Bottom) > 20;
                if (startNew)
                {
                    if (cur != null) rows.Add((cur.Min(w => w.Top), cur.Max(w => w.Bottom), cur));
                    cur = new List<PdfWordBox>();
                }
                cur!.AddRange(line);
            }
            if (cur != null && cur.Count > 0) rows.Add((cur.Min(w => w.Top), cur.Max(w => w.Bottom), cur));
            return rows;
        }

        /// <summary>Gom các dòng liên tiếp (khoảng cách nhỏ) thành một khối = một ô.</summary>
        private static List<List<PdfWordBox>> TextBlocks(IEnumerable<PdfWordBox> words)
        {
            var blocks = new List<List<PdfWordBox>>();
            double lastBottom = double.MinValue;
            foreach (var line in GroupLines(words))
            {
                double top = line.Min(w => w.Top);
                if (blocks.Count == 0 || top - lastBottom > 12) blocks.Add(new List<PdfWordBox>());
                blocks[^1].AddRange(line);
                lastBottom = line.Max(w => w.Bottom);
            }
            return blocks;
        }

        private static int NearestRow(List<(double top, double bottom, List<PdfWordBox> wordWords)> rows, double y)
        {
            int best = -1; double bestD = double.MaxValue;
            for (int i = 0; i < rows.Count; i++)
            {
                double d = y < rows[i].top ? rows[i].top - y : y > rows[i].bottom ? y - rows[i].bottom : 0;
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        private static readonly Regex PageLabel = new(@"\|\s*(Page|Trang)\b|^\s*(Page|Trang)\s*\d+\s*$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <summary>Tên bài lấy từ header/footer dạng "Listening Lesson 2 | Page 1".</summary>
        private static string? DetectTitle(PdfPageData page)
        {
            foreach (var line in GroupLines(page.Words))
            {
                var text = string.Join(" ", line.Select(w => w.Text));
                if (!PageLabel.IsMatch(text)) continue;
                var title = text.Split('|')[0].Trim();
                if (title.Length > 0) return title;
            }
            return null;
        }

        private static PdfPageData WithoutPageLabels(PdfPageData page)
        {
            var drop = GroupLines(page.Words)
                .Where(l => PageLabel.IsMatch(string.Join(" ", l.Select(w => w.Text))))
                .SelectMany(l => l).ToHashSet();
            if (drop.Count == 0) return page;
            return new PdfPageData { Width = page.Width, Height = page.Height, Boxes = page.Boxes, Words = page.Words.Where(w => !drop.Contains(w)).ToList() };
        }

        // ---------------------------------------------------------------- tiện ích
        private static string JoinCell(List<PdfWordBox> words, Column? col, bool isTopic)
        {
            var sb = new StringBuilder();
            PdfWordBox? prevLast = null;
            foreach (var line in GroupLines(words))
            {
                var lineText = string.Join(" ", line.Select(w => w.Text));
                if (sb.Length > 0)
                {
                    // chữ IN HOA bị ngắt giữa chừng do chạm mép ô: ENVIRONM + ENT
                    bool glue = isTopic && col != null && prevLast != null
                                && (prevLast.Right - prevLast.Left) >= (col.Right - col.Left - 10) * 0.8
                                && IsUpper(prevLast.Text) && IsUpper(line[0].Text);
                    if (!glue) sb.Append(' ');
                }
                sb.Append(lineText);
                prevLast = line[^1];
            }
            return Regex.Replace(sb.ToString(), @"\s+", " ").Trim();
        }

        private static bool IsUpper(string s) => s.Any(char.IsLetter) && s.Where(char.IsLetter).All(char.IsUpper);

        /// <summary>
        /// Gom chữ thành từng dòng. Không so sánh mép trên vì chữ có dấu (Chúng, Ữ) cao hơn chữ không dấu (xe, ca):
        /// một chữ thuộc dòng nếu phần cao của nó trùng ít nhất một nửa với "dải" trung bình của dòng.
        /// </summary>
        private static List<List<PdfWordBox>> GroupLines(IEnumerable<PdfWordBox> words)
        {
            var lines = new List<(List<PdfWordBox> words, double top, double bottom)>();
            foreach (var w in words.OrderBy(w => w.CenterY).ThenBy(w => w.Left))
            {
                int idx = -1;
                for (int i = lines.Count - 1; i >= 0 && i >= lines.Count - 2; i--)
                {
                    var (_, t, b) = lines[i];
                    double overlap = Math.Min(b, w.Bottom) - Math.Max(t, w.Top);
                    double minH = Math.Max(1, Math.Min(b - t, w.Bottom - w.Top));
                    if (overlap >= minH * 0.5) { idx = i; break; }
                }
                if (idx < 0) lines.Add((new List<PdfWordBox> { w }, w.Top, w.Bottom));
                else
                {
                    var (ws, _, _) = lines[idx];
                    ws.Add(w);
                    lines[idx] = (ws, ws.Average(x => x.Top), ws.Average(x => x.Bottom));
                }
            }
            var result = lines.OrderBy(l => l.top).Select(l => l.words).ToList();
            foreach (var l in result) l.Sort((a, b) => a.Left.CompareTo(b.Left));
            return result;
        }

        private static void SplitExample(string text, out string en, out string vi)
        {
            var sentences = Regex.Split(text, @"(?<=[.!?])\s+").Where(s => s.Trim().Length > 0).ToList();
            int firstVi = sentences.FindIndex(s => VietChars.IsMatch(s));
            if (firstVi < 0) { en = text.Trim(); vi = ""; return; }
            en = string.Join(" ", sentences.Take(firstVi)).Trim();
            vi = string.Join(" ", sentences.Skip(firstVi)).Trim();
        }

        private static double Overlap(double a1, double a2, double b1, double b2) => Math.Max(0, Math.Min(a2, b2) - Math.Max(a1, b1));

        private static List<double> MergeSorted(IEnumerable<double> ys)
        {
            var res = new List<double>();
            foreach (var y in ys.OrderBy(v => v))
                if (res.Count == 0 || y - res[^1] > 1.5) res.Add(y);
            return res;
        }

        private static List<(double pos, double weight)> Cluster(IEnumerable<(double x, double w)> items, double tol)
        {
            var res = new List<(double sumXW, double weight, double last)>();
            foreach (var (x, w) in items.OrderBy(i => i.x))
            {
                if (res.Count > 0 && x - res[^1].last <= tol)
                {
                    var c = res[^1];
                    res[^1] = (c.sumXW + x * w, c.weight + w, x);
                }
                else res.Add((x * w, w, x));
            }
            return res.Select(c => (c.sumXW / c.weight, c.weight)).ToList();
        }

        /// <summary>Bỏ dấu + IN HOA để so sánh tiêu đề cột.</summary>
        public static string Normalize(string s)
        {
            var d = s.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (var ch in d)
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark) sb.Append(ch);
            return Regex.Replace(sb.ToString().Replace('đ', 'd').Replace('Đ', 'D').ToUpperInvariant(), @"\s+", " ").Trim();
        }
    }
}

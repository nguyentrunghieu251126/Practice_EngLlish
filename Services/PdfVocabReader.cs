using System.Collections;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using VocabApp.Services.Pdf;

namespace VocabApp.Services
{
    /// <summary>
    /// Đọc file PDF bằng thư viện PdfPig rồi chuyển cho VocabTableParser xử lý.
    /// </summary>
    public class PdfVocabReader
    {
        public VocabParseResult Read(Stream pdfStream)
        {
            using var ms = new MemoryStream();
            pdfStream.CopyTo(ms);

            var pages = new List<PdfPageData>();
            using (var doc = PdfDocument.Open(ms.ToArray()))
            {
                foreach (Page page in doc.GetPages())
                {
                    double h = page.Height;
                    var data = new PdfPageData { Width = page.Width, Height = h };

                    // PdfPig dùng toạ độ PDF (gốc ở DƯỚI) → đổi sang gốc ở TRÊN
                    foreach (var w in page.GetWords())
                    {
                        if (string.IsNullOrWhiteSpace(w.Text)) continue;
                        var b = w.BoundingBox;
                        data.Words.Add(new PdfWordBox(w.Text, b.Left, b.Right, h - b.Top, h - b.Bottom));
                    }

                    foreach (var r in GetPathRectangles(page))
                        data.Boxes.Add(new PdfBox(r.Left, h - r.Top, r.Right, h - r.Bottom));

                    pages.Add(data);
                }
            }

            return VocabTableParser.Parse(pages);
        }

        /// <summary>
        /// Lấy khung bao của các đường kẻ/hình vẽ trên trang.
        /// API đường vẽ của PdfPig khác nhau giữa các phiên bản (Page.Paths hoặc Page.ExperimentalAccess.Paths)
        /// nên dùng reflection cho chắc. Nếu không lấy được, bộ đọc vẫn chạy bằng chế độ dự phòng.
        /// </summary>
        private static IEnumerable<PdfRectangle> GetPathRectangles(Page page)
        {
            var result = new List<PdfRectangle>();
            try
            {
                object? paths = page.GetType().GetProperty("Paths")?.GetValue(page);
                if (paths == null)
                {
                    var exp = page.GetType().GetProperty("ExperimentalAccess")?.GetValue(page);
                    paths = exp?.GetType().GetProperty("Paths")?.GetValue(exp);
                }
                if (paths is not IEnumerable list) return result;

                foreach (var path in list)
                {
                    if (path == null) continue;
                    if (path.GetType().GetProperty("IsClipping")?.GetValue(path) is true) continue;

                    bool addedSub = false;
                    if (path is IEnumerable subpaths)          // PdfPath = danh sách PdfSubpath (bản mới)
                    {
                        foreach (var sub in subpaths)
                        {
                            var r = BoundingBox(sub);
                            if (r != null) { result.Add(r.Value); addedSub = true; }
                        }
                    }
                    if (!addedSub)
                    {
                        var r = BoundingBox(path);
                        if (r != null) result.Add(r.Value);
                    }
                }
            }
            catch
            {
                // bỏ qua – parser sẽ dùng chế độ không có đường kẻ
            }
            return result;
        }

        private static PdfRectangle? BoundingBox(object? o)
        {
            if (o == null) return null;
            var m = o.GetType().GetMethod("GetBoundingRectangle", Type.EmptyTypes);
            return m?.Invoke(o, null) is PdfRectangle r ? r : null;
        }
    }
}

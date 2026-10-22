using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace EPU.Research.UI.WinForms.Services;

/// <summary>Một mục nội dung của tài liệu PDF xuất ra.</summary>
public sealed class PdfSection
{
    public string Heading { get; init; } = "";
    public (string Key, string Value)[] Fields { get; init; } = Array.Empty<(string, string)>();
    public string[] Paragraphs { get; init; } = Array.Empty<string>();
}

/// <summary>Kết quả xuất PDF: đường dẫn, chuỗi ký số SHA-256, số trang.</summary>
public sealed record PdfExportResult(string FilePath, string Sha256, int Pages);

/// <summary>
/// Bộ xuất PDF thuần .NET (không phụ thuộc thư viện ngoài) cho FR-REPORT-02:
/// • A4 nhiều trang, nhúng font TrueType hệ thống (Arial/Segoe UI; Linux fallback DejaVu)
///   qua Identity-H + CIDFontType2 → hiển thị đầy đủ dấu tiếng Việt.
/// • Khối "ký số" SHA-256: băm toàn bộ nội dung (content streams + metadata) —
///   mô phỏng chuỗi ký số phục vụ đối soát tính toàn vẹn của Phiếu điểm/Báo cáo
///   (tích hợp HSM/ký số PKI là hạng mục lộ trình).
/// Dùng cho: Xuất tóm tắt ấn phẩm (Màn hình 4), PDF hàng loạt (Màn hình 3),
/// Phiếu điểm MCDA (Màn hình 6), Báo cáo tổng hợp (Màn hình 9).
/// </summary>
public static class EpuPdfExporter
{
    private const float PageW = 595.28f;   // A4 (point)
    private const float PageH = 841.89f;
    private const float Margin = 56f;
    private const float BottomLimit = 64f;

    // ------------------------------------------------------------------
    // API công khai
    // ------------------------------------------------------------------
    public static PdfExportResult Export(
        string filePath, string title, string subtitle, string subject,
        IReadOnlyList<PdfSection> sections, string? footerNote = null)
    {
        ArgumentNullException.ThrowIfNull(filePath);
        ArgumentNullException.ThrowIfNull(sections);

        var regular = TrueTypeFont.Load(FontCandidates.Regular);
        var bold = FontCandidates.Bold is null ? regular : TrueTypeFont.Load(FontCandidates.Bold);

        var doc = new PdfDoc(regular, bold);
        doc.DrawHeader(title, subtitle);

        foreach (var s in sections)
        {
            if (!string.IsNullOrEmpty(s.Heading)) doc.Heading(s.Heading);
            foreach (var (k, v) in s.Fields) doc.Field(k, v);
            foreach (var p in s.Paragraphs) doc.Paragraph(p);
            doc.Gap(6);
        }

        // ----- Khối ký số -----
        string payload = doc.BuildHashPayload() + title + "|" + subject + "|" + footerNote;
        string sha = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload)));
        doc.SignatureBlock(sha, subject, footerNote);

        int pages = doc.Write(filePath);
        return new PdfExportResult(filePath, sha, pages);
    }

    /// <summary>Chọn font TrueType hệ thống khả dụng (ưu tiên Windows, fallback Linux để test).</summary>
    private static class FontCandidates
    {
        private static readonly (string Reg, string? Bold)[] Candidates =
        {
            (@"C:\Windows\Fonts\arial.ttf", @"C:\Windows\Fonts\arialbd.ttf"),
            (@"C:\Windows\Fonts\segoeui.ttf", @"C:\Windows\Fonts\segoeuib.ttf"),
            (@"C:\Windows\Fonts\times.ttf", @"C:\Windows\Fonts\timesbd.ttf"),
            (@"C:\Windows\Fonts\calibri.ttf", @"C:\Windows\Fonts\calibrib.ttf"),
            ("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"),
            ("/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf", "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf")
        };

        public static (string Regular, string? Bold) Current =>
            Candidates.FirstOrDefault(c => File.Exists(c.Reg)) is { } hit
                ? (hit.Reg, File.Exists(hit.Bold ?? "") ? hit.Bold : null)
                : throw new FileNotFoundException(
                    "Không tìm thấy font TrueType hệ thống để nhúng vào PDF (arial.ttf / DejaVuSans.ttf).");

        public static string Regular => Current.Regular;
        public static string? Bold => Current.Bold;
    }

    // ------------------------------------------------------------------
    // Bộ đọc TTF tối giản: cmap (format 4/12) + hmtx + head + maxp + hhea
    // ------------------------------------------------------------------
    private sealed class TrueTypeFont
    {
        public byte[] Raw = null!;
        public ushort UnitsPerEm = 1000;
        public ushort NumGlyphs;
        public ushort NumHMetrics;
        public short Ascender = 800;
        public short Descender = -200;
        public int XMin, YMin, XMax, YMax;

        private readonly Dictionary<uint, ushort> _cmap = new();
        private readonly Dictionary<ushort, ushort> _adv = new();
        private readonly Dictionary<char, ushort> _gidCache = new();

        public static TrueTypeFont Load(string path)
        {
            var f = new TrueTypeFont { Raw = File.ReadAllBytes(path) };
            f.Parse();
            return f;
        }

        private void Parse()
        {
            var tables = new Dictionary<string, uint>();
            ushort numTables = U16(4);
            for (int i = 0; i < numTables; i++)
            {
                int off = 12 + i * 16;
                string tag = Encoding.ASCII.GetString(Raw, off, 4);
                tables[tag] = U32((uint)(off + 8));
            }

            if (tables.TryGetValue("head", out uint headOff))
            {
                UnitsPerEm = U16(headOff + 18u);
                XMin = S16(headOff + 36u); YMin = S16(headOff + 38u);
                XMax = S16(headOff + 40u); YMax = S16(headOff + 42u);
            }
            if (UnitsPerEm == 0) UnitsPerEm = 1000;

            if (tables.TryGetValue("maxp", out uint maxpOff)) NumGlyphs = U16(maxpOff + 4u);

            if (tables.TryGetValue("hhea", out uint hheaOff))
            {
                Ascender = (short)S16(hheaOff + 4u);
                Descender = (short)S16(hheaOff + 6u);
                NumHMetrics = U16(hheaOff + 34u);
            }
            if (NumHMetrics == 0) NumHMetrics = NumGlyphs;
            if (tables.TryGetValue("hmtx", out uint hmtxOff))
            {
                ushort last = 0;
                for (int g = 0; g < NumGlyphs; g++)
                {
                    if (g < NumHMetrics) last = U16(hmtxOff + (uint)g * 4);
                    _adv[(ushort)g] = last;
                }
            }

            if (tables.TryGetValue("cmap", out uint cmapOff))
            {
                ushort n = U16(cmapOff + 2u);
                uint best = 0; int bestScore = -1;
                for (int i = 0; i < n; i++)
                {
                    uint rec = cmapOff + 4u + (uint)(i * 8);
                    int pid = U16(rec), eid = U16(rec + 2u);
                    uint off = cmapOff + U32(rec + 4u);
                    int score = (pid, eid) switch { (3, 1) => 5, (3, 10) => 4, (0, _) => 3, _ => 0 };
                    if (score > bestScore) { bestScore = score; best = off; }
                }
                if (bestScore >= 0) ParseCmap(best);
            }
        }

        private void ParseCmap(uint off)
        {
            ushort format = U16(off);
            if (format == 4)
            {
                ushort segCountX2 = U16(off + 6u);
                int segCount = segCountX2 / 2;
                uint endOff = off + 14u;
                uint startOff = endOff + (uint)segCountX2 + 2u;
                uint deltaOff = startOff + (uint)segCountX2;
                uint rangeOff = deltaOff + (uint)segCountX2;
                for (int s = 0; s < segCount; s++)
                {
                    ushort end = U16(endOff + (uint)(s * 2));
                    ushort start = U16(startOff + (uint)(s * 2));
                    short delta = (short)U16(deltaOff + (uint)(s * 2));
                    ushort range = U16(rangeOff + (uint)(s * 2));
                    if (start == 0xFFFF) continue;
                    for (int c = start; c <= end; c++)
                    {
                        ushort gid;
                        if (range == 0) gid = (ushort)((c + delta) & 0xFFFF);
                        else
                        {
                            uint idx = rangeOff + (uint)(s * 2) + range + (uint)((c - start) * 2);
                            gid = U16(idx);
                            if (gid != 0) gid = (ushort)((gid + delta) & 0xFFFF);
                        }
                        if (gid != 0) _cmap[(uint)c] = gid;
                    }
                }
            }
            else if (format == 12)
            {
                uint nGroups = U32(off + 12u);
                uint g = off + 16u;
                for (uint i = 0; i < nGroups; i++, g += 12u)
                {
                    uint startChar = U32(g), endChar = U32(g + 4u), startGid = U32(g + 8u);
                    for (uint c = startChar; c <= endChar && c - startChar < 65536u; c++)
                        if (startGid + (c - startChar) != 0) _cmap[c] = (ushort)(startGid + (c - startChar));
                }
            }
        }

        public ushort Glyph(char ch)
        {
            if (_gidCache.TryGetValue(ch, out ushort gid)) return gid;
            _cmap.TryGetValue(ch, out gid);
            _gidCache[ch] = gid;
            return gid;
        }

        public ushort Advance(ushort gid) => _adv.TryGetValue(gid, out var w) ? w : (ushort)0;

        public float AdvancePt(char ch, float sizePt) => Advance(Glyph(ch)) * sizePt / UnitsPerEm;

        public float MeasurePt(string text, float sizePt)
        {
            float w = 0;
            foreach (var ch in text) w += AdvancePt(ch, sizePt);
            return w;
        }

        private ushort U16(uint off) => (ushort)((Raw[off] << 8) | Raw[off + 1]);
        private short S16(uint off) => (short)U16(off);
        private uint U32(uint off) =>
            ((uint)Raw[off] << 24) | ((uint)Raw[off + 1] << 16) | ((uint)Raw[off + 2] << 8) | Raw[off + 3];
    }

    // ------------------------------------------------------------------
    // Dựng tài liệu PDF
    // ------------------------------------------------------------------
    private sealed class PdfDoc
    {
        private static readonly (float r, float g, float b) Navy = (0.00f, 0.125f, 0.271f);
        private static readonly (float r, float g, float b) Blue = (0.07f, 0.30f, 0.55f);
        private static readonly (float r, float g, float b) Gray = (0.42f, 0.45f, 0.50f);
        private static readonly (float r, float g, float b) Dark = (0.13f, 0.15f, 0.18f);

        private readonly TrueTypeFont _f1;
        private readonly TrueTypeFont _f2;
        private readonly List<string> _pages = new();
        private readonly List<string> _ops = new();
        private readonly HashSet<ushort> _used1 = new();  // glyph đã dùng với font thường (F1)
        private readonly HashSet<ushort> _used2 = new();  // glyph đã dùng với font đậm (F2)
        private readonly Dictionary<ushort, char> _map1 = new(); // gid → ký tự gốc (dựng ToUnicode CMap)
        private readonly Dictionary<ushort, char> _map2 = new();
        private float _y;
        private string _hashTail = "";

        public PdfDoc(TrueTypeFont regular, TrueTypeFont bold)
        {
            _f1 = regular;
            _f2 = bold;
            NewPage();
        }

        private void NewPage()
        {
            if (_ops.Count > 0) _pages.Add(string.Join("\n", _ops));
            _ops.Clear();
            _y = PageH - Margin;
        }

        private void Ensure(float need)
        {
            if (_y - need < BottomLimit) NewPage();
        }

        private static string Col((float r, float g, float b) c) => $"{N(c.r)} {N(c.g)} {N(c.b)} rg";
        private static string N(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);

        public void DrawHeader(string title, string subtitle)
        {
            _ops.Add(Col(Navy));
            _ops.Add($"0 {N(PageH - 66)} {N(PageW)} 66 re f");
            _ops.Add("1 1 1 rg");
            Text(title, Margin, PageH - 34, 15, bold: true);
            if (!string.IsNullOrWhiteSpace(subtitle))
                Text(subtitle, Margin, PageH - 54, 8.5f);
            _ops.Add(Col(Dark));
            _y = PageH - 66 - 30;
        }

        public void Heading(string text)
        {
            Ensure(34);
            _y -= 6;
            _ops.Add(Col(Blue));
            Text(text, Margin, _y - 11, 12.5f, bold: true);
            _y -= 18;
            _ops.Add($"{N(Blue.r)} {N(Blue.g)} {N(Blue.b)} RG 0.6 w");
            _ops.Add($"{N(Margin)} {N(_y)} m {N(PageW - Margin)} {N(_y)} l S");
            _y -= 8;
            _ops.Add(Col(Dark));
        }

        public void Field(string key, string value)
        {
            const float size = 10f;
            _ops.Add(Col(Gray));
            Text(key, Margin, _y - size, size);
            _ops.Add(Col(Dark));
            var wrapped = Wrap(value ?? "", PageW - 2 * Margin - 190, size);
            for (int i = 0; i < wrapped.Count; i++)
            {
                if (i > 0) { Ensure(size * 1.6f); _y -= size * 1.5f; }
                Text(wrapped[i], Margin + 190, _y - size, size);
            }
            _y -= size * 1.5f;
        }

        public void Paragraph(string text)
        {
            const float size = 10f;
            foreach (var line in Wrap(text, PageW - 2 * Margin, size))
            {
                Ensure(size * 1.6f);
                _ops.Add(Col(Dark));
                Text(line, Margin, _y - size, size);
                _y -= size * 1.5f;
            }
        }

        public void Gap(float h) => _y -= h;

        public void SignatureBlock(string sha256, string subject, string? footerNote)
        {
            Ensure(130);
            _y -= 10;
            _ops.Add($"{N(Gray.r)} {N(Gray.g)} {N(Gray.b)} RG 0.8 w");
            _ops.Add($"{N(Margin)} {N(_y)} m {N(PageW - Margin)} {N(_y)} l S");
            _y -= 18;

            _ops.Add(Col(Blue));
            Text("CHỨNG THƯ TÍNH TOÀN VẸN — CHUỖI KÝ SỐ SHA-256", Margin, _y - 9, 9.5f, bold: true);
            _y -= 16;

            _ops.Add(Col(Gray));
            const float size = 7.5f;
            foreach (var line in ChunkHash(sha256))
            {
                Ensure(size * 1.7f);
                Text(line, Margin, _y - size, size);
                _y -= size * 1.6f;
            }

            string meta = $"Thời điểm ký: {DateTime.Now:dd/MM/yyyy HH:mm:ss}  •  Hệ thống: EPU Research Hub v1.0.0  •  Phạm vi: {subject}";
            foreach (var line in Wrap(meta, PageW - 2 * Margin, size))
            {
                Ensure(size * 1.7f);
                Text(line, Margin, _y - size, size);
                _y -= size * 1.6f;
            }
            if (!string.IsNullOrWhiteSpace(footerNote))
            {
                foreach (var line in Wrap(footerNote, PageW - 2 * Margin, size))
                {
                    Ensure(size * 1.7f);
                    Text(line, Margin, _y - size, size);
                    _y -= size * 1.6f;
                }
            }
        }

        /// <summary>Chia chuỗi hash 64 ký tự thành 2 dòng 32 ký tự cho dễ đọc.</summary>
        private static List<string> ChunkHash(string sha)
        {
            var res = new List<string>();
            for (int i = 0; i < sha.Length; i += 32) res.Add(sha.Substring(i, Math.Min(32, sha.Length - i)));
            return res;
        }

        /// <summary>Chuỗi PDF hex UTF-16BE (dùng cho chuỗi có dấu trong Info dictionary).</summary>
        private static string Utf16Hex(string s) =>
            Convert.ToHexString(Encoding.BigEndianUnicode.GetBytes(s));

        /// <summary>Chuỗi hash payload: toàn bộ ops hiện tại (nội dung đã vẽ) + đuôi ký số.</summary>
        public string BuildHashPayload() =>
            string.Join("\u0001", _pages) + "\u0001" + string.Join("\u0002", _ops) + "\u0001" + _hashTail;

        /// <summary>Gọi trước khi tính SHA để đưa metadata bổ sung vào phạm vi băm.</summary>
        public void AddToHash(string s) => _hashTail += "\u0003" + s;

        private void Text(string text, float x, float baselineY, float size, bool bold = false)
        {
            var f = bold ? _f2 : _f1;
            var used = bold ? _used2 : _used1;
            var map = bold ? _map2 : _map1;
            var sb = new StringBuilder("/F").Append(bold ? 2 : 1)
                .Append(' ').Append(N(size)).Append(" Tf ")
                .Append(N(x)).Append(' ').Append(N(baselineY)).Append(" Td <");
            foreach (var ch in text)
            {
                ushort gid = f.Glyph(ch);
                used.Add(gid);
                if (!map.ContainsKey(gid)) map[gid] = ch;
                sb.Append(gid.ToString("X4"));
            }
            sb.Append("> Tj ET");
            _ops.Add(sb.ToString());
        }

        private List<string> Wrap(string text, float maxWidth, float size)
        {
            var lines = new List<string>();
            if (string.IsNullOrEmpty(text)) { lines.Add(""); return lines; }
            foreach (var rawLine in text.Replace("\r\n", "\n").Split('\n'))
            {
                if (rawLine.Length == 0) { lines.Add(""); continue; }
                string cur = "";
                foreach (var word in rawLine.Split(' '))
                {
                    string probe = cur.Length == 0 ? word : cur + " " + word;
                    if (_f1.MeasurePt(probe, size) <= maxWidth)
                    {
                        cur = probe;
                    }
                    else if (cur.Length == 0)
                    {
                        // từ đơn quá dài → cắt theo ký tự
                        foreach (var ch in word)
                        {
                            if (_f1.MeasurePt(cur + ch, size) > maxWidth && cur.Length > 0)
                            {
                                lines.Add(cur);
                                cur = ch.ToString();
                            }
                            else cur += ch;
                        }
                    }
                    else { lines.Add(cur); cur = word; }
                }
                if (cur.Length > 0) lines.Add(cur);
            }
            return lines;
        }

        // ----- xuất file: bố trí object theo ID cố định -----
        // 1 Catalog | 2 Pages | 3..6 font reg | 7..10 font bold
        // | 11..10+n Pages | 11+n..10+2n Contents | 11+2n ToUnicode reg | 12+2n ToUnicode bold | 13+2n Info
        public int Write(string path)
        {
            _pages.Add(string.Join("\n", _ops));
            _ops.Clear();

            using var outStream = new MemoryStream();
            var offsets = new List<long>();
            void TextObj(string body)
            {
                offsets.Add(outStream.Position);
                outStream.Write(Encoding.ASCII.GetBytes(body));
                outStream.Write(Encoding.ASCII.GetBytes("\n"));
            }
            void StreamObj(string dict, byte[] data)
            {
                offsets.Add(outStream.Position);
                outStream.Write(Encoding.ASCII.GetBytes(dict + "\nstream\n"));
                outStream.Write(data);
                outStream.Write(Encoding.ASCII.GetBytes("\nendstream\nendobj\n"));
            }

            int nPages = _pages.Count;
            const int FirstPage = 11;
            int toUni1Id = FirstPage + 2 * nPages;
            int toUni2Id = toUni1Id + 1;
            int infoId = toUni2Id + 1;

            // Header PDF — bắt buộc ở dòng đầu tiên của file + dòng nhị phân comment (byte >127)
            outStream.Write(new byte[]
            {
                (byte)'%', (byte)'P', (byte)'D', (byte)'F', (byte)'-', (byte)'1', (byte)'.', (byte)'7', (byte)'\n',
                (byte)'%', 0xE2, 0xE3, 0xCF, 0xD3, (byte)'\n'
            });

            TextObj("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj");
            var kids = string.Join(" ", Enumerable.Range(0, nPages).Select(i => $"{FirstPage + i} 0 R"));
            TextObj($"2 0 obj\n<< /Type /Pages /Kids [{kids}] /Count {nPages} >>\nendobj");

            WriteFont(outStream, offsets, 3, _f1, "EpuSans", _used1, toUni1Id);
            WriteFont(outStream, offsets, 7, _f2, ReferenceEquals(_f2, _f1) ? "EpuSans" : "EpuSans-Bold", _used2, toUni2Id);

            for (int i = 0; i < nPages; i++)
            {
                TextObj($"{FirstPage + i} 0 obj\n<< /Type /Page /Parent 2 0 R " +
                        $"/MediaBox [0 0 {N(PageW)} {N(PageH)}] " +
                        $"/Resources << /Font << /F1 3 0 R /F2 7 0 R >> >> " +
                        $"/Contents {FirstPage + nPages + i} 0 R >>\nendobj");
            }
            for (int i = 0; i < nPages; i++)
            {
                var bytes = Encoding.ASCII.GetBytes(_pages[i]);
                StreamObj($"{FirstPage + nPages + i} 0 obj\n<< /Length {bytes.Length} >>", bytes);
            }

            // ToUnicode CMap: giúp copy/search/extract text chuẩn Unicode (giữ dấu tiếng Việt)
            StreamObj($"{toUni1Id} 0 obj\n<< /Length {BuildToUnicode(_map1).Length} >>", BuildToUnicode(_map1));
            StreamObj($"{toUni2Id} 0 obj\n<< /Length {BuildToUnicode(_map2).Length} >>", BuildToUnicode(_map2));

            string InfoTitle = Utf16Hex("EPU Research Hub — Báo cáo");
            TextObj($"{infoId} 0 obj\n<< /Title <{InfoTitle}> " +
                    "/Producer (EPU.Research.UI.WinForms.Services.EpuPdfExporter) /Creator (EPU Research Hub) >>\nendobj");

            long xrefPos = outStream.Position;
            int size = infoId; // ID lớn nhất (Info)
            var xref = new StringBuilder();
            xref.Append("xref\n0 ").Append(size + 1).Append('\n');
            xref.Append("0000000000 65535 f \n");
            foreach (var off in offsets) xref.Append(off.ToString("D10", CultureInfo.InvariantCulture)).Append(" 00000 n \n");
            xref.Append("trailer\n<< /Size ").Append(size + 1)
                .Append(" /Root 1 0 R /Info ").Append(infoId).Append(" 0 R >>\n");
            xref.Append("startxref\n").Append(xrefPos.ToString(CultureInfo.InvariantCulture)).Append("\n%%EOF");
            outStream.Write(Encoding.ASCII.GetBytes(xref.ToString()));

            File.WriteAllBytes(path, outStream.ToArray());
            return nPages;
        }

        /// <summary>Dựng ToUnicode CMap (bfchar) cho ánh xạ glyph → Unicode.</summary>
        private static byte[] BuildToUnicode(Dictionary<ushort, char> map)
        {
            var sb = new StringBuilder();
            sb.Append("/CIDInit /ProcSet findresource begin\n12 dict begin\nbegincmap\n");
            sb.Append("/CIDSystemInfo << /Registry (Adobe) /Ordering (UCS) /Supplement 0 >> def\n");
            sb.Append("/CMapName /Adobe-Identity-UCS def\n/CMapType 2 def\n");
            sb.Append("1 begincodespacerange\n<0000> <FFFF>\nendcodespacerange\n");
            var items = map.Where(kv => kv.Value != '\0').OrderBy(kv => kv.Key).ToList();
            for (int i = 0; i < items.Count; i += 100)
            {
                sb.Append("beginbfchar\n");
                foreach (var (gid, ch) in items.Skip(i).Take(100))
                    sb.Append('<').Append(gid.ToString("X4"))
                      .Append("> <").Append(((int)ch).ToString("X4")).Append(">\n");
                sb.Append("endbfchar\n");
            }
            sb.Append("endcmap\nCMapName currentdict /CMap defineresource pop\nend\nend");
            return Encoding.ASCII.GetBytes(sb.ToString());
        }

        /// <summary>Ghi 4 object của một font tại các ID liên tiếp: Type0, CIDFontType2, FontDescriptor, FontFile2.</summary>
        private static void WriteFont(MemoryStream outStream, List<long> offsets, int startId, TrueTypeFont f,
            string name, ISet<ushort> used, int toUnicodeId)
        {
            float scale = 1000f / f.UnitsPerEm;

            void TextObjAt(int id, string body)
            {
                offsets.Add(outStream.Position);
                outStream.Write(Encoding.ASCII.GetBytes($"{id} 0 obj\n{body}\nendobj\n"));
            }

            // W array cho đúng các glyph font này đã dùng khi vẽ
            var wSb = new StringBuilder("[ ");
            foreach (var gid in used.OrderBy(g => g))
                wSb.Append(gid).Append(" [ ").Append(Math.Round(f.Advance(gid) * scale).ToString(CultureInfo.InvariantCulture)).Append(" ] ");
            wSb.Append(']');

            TextObjAt(startId,
                $"<< /Type /Font /Subtype /Type0 /BaseFont /{name} /Encoding /Identity-H /DescendantFonts [{startId + 1} 0 R] /ToUnicode {toUnicodeId} 0 R >>");
            TextObjAt(startId + 1,
                $"<< /Type /Font /Subtype /CIDFontType2 /BaseFont /{name} " +
                "/CIDSystemInfo << /Registry (Adobe) /Ordering (Identity) /Supplement 0 >> " +
                $"/FontDescriptor {startId + 2} 0 R /DW 1000 /W {wSb} >>");
            TextObjAt(startId + 2,
                $"<< /Type /FontDescriptor /FontName /{name} /Flags 32 " +
                $"/FontBBox [{Math.Round(f.XMin * scale)} {Math.Round(f.YMin * scale)} {Math.Round(f.XMax * scale)} {Math.Round(f.YMax * scale)}] " +
                $"/ItalicAngle 0 /Ascent {Math.Round(f.Ascender * scale)} /Descent {Math.Round(f.Descender * scale)} " +
                $"/CapHeight 700 /StemV 80 /FontFile2 {startId + 3} 0 R >>");

            offsets.Add(outStream.Position);
            string header = $"{startId + 3} 0 obj\n<< /Length {f.Raw.Length} /Length1 {f.Raw.Length} >>\nstream\n";
            outStream.Write(Encoding.ASCII.GetBytes(header));
            outStream.Write(f.Raw);
            outStream.Write(Encoding.ASCII.GetBytes("\nendstream\nendobj\n"));
        }
    }
}

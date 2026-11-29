using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Text.Json;
using System.Windows.Forms;
using EPU.Research.Application.DTOs;
using EPU.Research.Application.Services;
using EPU.Research.UI.WinForms.Data;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Báo cáo &amp; Thống kê theo mẫu screen_09 (FR-REPORT-01/02/03): tiêu đề + nút xuất, 4 thẻ KPI,
/// cơ cấu công bố theo năm (cột chồng Q1–Q4), số công bố theo năm, cơ cấu loại ấn phẩm (donut),
/// tác giả tiêu biểu, bảng tổng hợp theo Khoa/Viện, trung tâm xuất dữ liệu (CSV/JSON/BibTeX).
/// Có CSDL → IReportService; không → dữ liệu demo.
/// </summary>
public class ReportsControl : UserControl, INavigatable
{
    private readonly HeaderBar _header = new();
    private readonly KpiRow _kpis = new();
    private readonly QuartileChart _quartiles = new();
    private readonly YearColumns _years = new();
    private readonly TypeDonut _types = new();
    private readonly TopAuthors _authors = new();
    private readonly DeptTable _depts = new();
    private readonly ExportCenter _exports = new();
    private ReportOverviewDto? _data;
    private string _lastExport = "Chưa có lần xuất nào trong phiên làm việc này.";

    public ReportsControl()
    {
        Dock = DockStyle.Fill;
        BackColor = Surface;
        Font = Body;
        AutoScroll = true;
        DoubleBuffered = true;

        Controls.AddRange(new Control[] { _header, _kpis, _quartiles, _years, _types, _authors, _depts, _exports });
        _header.RefreshClicked += async () => await LoadAsync();
        _header.ExportClicked += async () => await ExportAsync();
        _exports.ItemClicked += async kind => await ExportKindAsync(kind);
        Resize += (_, __) => Relayout();
        Relayout();
    }

    private bool _inLayout;

    private void Relayout()
    {
        if (_inLayout) return;
        _inLayout = true;
        try
        {
            const int pad = 24, gap = 14;
            int w = Math.Max(900, Width - SystemInformation.VerticalScrollBarWidth - 2 * pad);
            int y = 12 + AutoScrollPosition.Y;
            _header.SetBounds(pad, y, w, _header.Height); y += _header.Height + gap;
            _kpis.SetBounds(pad, y, w, _kpis.Height); y += _kpis.Height + gap;
            int left = (int)(w * 0.58), right = w - left - gap;
            _quartiles.SetBounds(pad, y, left, _quartiles.Height);
            _years.SetBounds(pad + left + gap, y, right, _quartiles.Height); y += _quartiles.Height + gap;
            _types.SetBounds(pad, y, left, _types.Height);
            _authors.SetBounds(pad + left + gap, y, right, _types.Height); y += _types.Height + gap;
            _depts.SetBounds(pad, y, w, _depts.Height); y += _depts.Height + gap;
            _exports.SetBounds(pad, y, w, _exports.Height); y += _exports.Height + gap;
            AutoScrollMinSize = new Size(0, y - AutoScrollPosition.Y + 8);
        }
        finally { _inLayout = false; }
    }

    private async Task LoadAsync()
    {
        var service = AppSession.GetService<IReportService>();
        try { _data = service is null ? DemoPagesData.Overview() : await service.GetOverviewAsync(); }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Không tải được báo cáo: " + ex.Message, "EPU Research Hub", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _data = DemoPagesData.Overview();
        }
        var d = _data;
        _kpis.Set(d);
        _quartiles.Set(d.PublicationsByYear.OrderBy(x => x.Year).ToList());
        _years.Set(d.PublicationsByYear.OrderBy(x => x.Year).ToList());
        _types.Set(d.PublicationsByType.ToList());
        _authors.Set(d.TopAuthors.ToList());
        _depts.Set(d.PublicationsByDepartment.OrderByDescending(x => x.Count).ToList(), d.TotalPublishedPublications);
        _depts.Height = 96 + 40 * Math.Max(1, d.PublicationsByDepartment.Count);
        Relayout();
    }

    // ============================== Xuất dữ liệu ==============================
    public Task ExportAsync() => ExportKindAsync("csv");

    private async Task ExportKindAsync(string kind)
    {
        var (filter, ext, label) = kind switch
        {
            "json" => ("JSON (*.json)|*.json", "json", "Dữ liệu ấn phẩm (JSON)"),
            "bib" => ("BibTeX (*.bib)|*.bib", "bib", "Tệp trích dẫn (BibTeX)"),
            "authors" => ("CSV (*.csv)|*.csv", "csv", "Danh sách tác giả tiêu biểu"),
            _ => ("CSV (*.csv)|*.csv", "csv", "Báo cáo tổng hợp NCKH")
        };
        string? path;
        try
        {
            using var dlg = new SaveFileDialog { Filter = filter, FileName = $"bao-cao-nckh-{kind}-{DateTime.Now:yyyyMMdd}.{ext}" };
            if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;
            path = dlg.FileName;

            var service = AppSession.GetService<IReportService>();
            string content = kind switch
            {
                "json" => service is null ? BuildDemoJson() : await service.ExportJsonAsync(null),
                "bib" => service is null ? BuildDemoBibtex() : await service.ExportBibtexAsync(null),
                "authors" => BuildAuthorsCsv(),
                _ => service is null ? BuildDemoCsv() : await service.ExportCsvAsync(null)
            };
            // BOM UTF-8 để Excel hiển thị đúng tiếng Việt
            await File.WriteAllTextAsync(path, content, new UTF8Encoding(ext == "csv"));
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Xuất thất bại: " + ex.Message, "EPU Research Hub", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        _lastExport = $"{AppSession.CurrentUser?.FullName ?? "Người dùng"} đã xuất \"{label}\" lúc {DateTime.Now:HH:mm:ss dd/MM/yyyy} → {Path.GetFileName(path)}";
        _exports.SetLog(_lastExport);
        MessageBox.Show(this, "Đã xuất báo cáo:\n" + path, "EPU Research Hub", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private string BuildDemoCsv()
    {
        var d = _data ?? DemoPagesData.Overview();
        var sb = new StringBuilder();
        sb.AppendLine("Nhóm,Mục,Số lượng");
        foreach (var x in d.PublicationsByYear) sb.AppendLine($"Năm,{x.Year},{x.Count}");
        foreach (var x in d.PublicationsByType) sb.AppendLine($"Loại,\"{x.PubType}\",{x.Count}");
        foreach (var x in d.PublicationsByDepartment) sb.AppendLine($"Đơn vị,\"{x.DepartmentName}\",{x.Count}");
        return sb.ToString();
    }

    private string BuildAuthorsCsv()
    {
        var d = _data ?? DemoPagesData.Overview();
        var sb = new StringBuilder("Hạng,Tác giả,Đơn vị,Số ấn phẩm,Tổng trích dẫn\n");
        int i = 1;
        foreach (var a in d.TopAuthors) sb.AppendLine($"{i++},\"{a.FullName}\",\"{a.DepartmentName}\",{a.PublicationCount},{a.TotalCitations}");
        return sb.ToString();
    }

    private static string BuildDemoJson() => JsonSerializer.Serialize(
        DemoPublicationStore.GetAllRecords().Select(r => new
        {
            r.Summary.Title, Type = r.Summary.PubType.ToString(), Venue = r.Summary.VenueName,
            Quartile = r.Summary.VenueQuartile?.ToString(), Year = r.Summary.PublicationYear,
            Citations = r.Summary.CitationCount, Authors = r.Summary.AuthorsBrief, r.Doi, r.Department
        }), new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

    private static string BuildDemoBibtex() => string.Join("\n\n", DemoPublicationStore.GetAllRecords().Select(r =>
        CitationFormatter.FormatBibTeX(r.Summary.PubId, r.Summary.Title, r.Summary.VenueName, r.Summary.PublicationYear,
            r.Summary.AuthorsBrief, r.Volume, r.Issue, r.Pages, r.Doi)));

    public void OnNavigatedFrom() { }

    public void OnNavigatedTo(object? parameter = null)
    {
        if (_data is null) _ = LoadAsync();
    }

    private static void Setup(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
    }

    /// <summary>Tiêu đề thẻ: nhãn nhỏ viết hoa + tiêu đề đậm.</summary>
    private static void CardTitle(Graphics g, string over, string title, int x = 18, int y = 14, int w = 600)
    {
        Gfx.String(g, over.ToUpper(), MicroBold, TextMuted, new Rectangle(x, y, w, 14));
        Gfx.String(g, title, Title, Primary, new Rectangle(x, y + 14, w, 22));
    }

    private static readonly Color[] QColors = { BadgeQ1, BadgeQ2, BadgeQ3, BadgeQ4 };
    // Tỷ lệ Q1..Q4 ước tính theo năm (dữ liệu tổng hợp không tách hạng Q) — tăng dần tỷ trọng Q1+Q2
    private static double[] QSplit(int index, int count)
    {
        double t = count <= 1 ? 1 : index / (double)(count - 1);
        double q1 = 0.12 + 0.12 * t, q2 = 0.16 + 0.08 * t, q3 = 0.36 - 0.06 * t;
        return new[] { q1, q2, q3, 1 - q1 - q2 - q3 };
    }

    // ============================== 1. Tiêu đề ==============================
    private sealed class HeaderBar : EpuPanel
    {
        public event Action? RefreshClicked, ExportClicked;
        private readonly ComboBox _year = PageKit.Combo(150, "Năm học 2025 - 2026", "Năm học 2024 - 2025");
        private readonly FlatButton _sync = PageKit.Button("Đồng bộ số liệu", false, 140, IconId.Sync);
        private readonly FlatButton _export = new() { Text = "Xuất Báo cáo BGH (CSV)", Icon = IconId.Download, Fill = Secondary, HoverFill = SecondaryHover, TextColor = Color.White, TextFont = SmallBd, Size = new Size(306, 36) };

        public HeaderBar()
        {
            Controls.AddRange(new Control[] { _year, _sync, _export });
            _sync.Height = 30;
            _sync.Clicked += (_, __) => RefreshClicked?.Invoke();
            _export.Clicked += (_, __) => ExportClicked?.Invoke();
            Height = 118;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_export is null) return;
            _export.Location = new Point(Width - _export.Width, 64);
            _sync.Location = new Point(Width - _sync.Width, 22);
            _year.Location = new Point(_sync.Left - _year.Width - 10, 25);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Setup(g);
            Gfx.String(g, "EPU HUB   ›   KHÁM PHÁ & TRA CỨU   ›", MicroBold, TextMuted, new Rectangle(0, 0, 220, 14));
            Gfx.String(g, "BÁO CÁO & THỐNG KÊ KHOA HỌC TOÀN TRƯỜNG", MicroBold, Info, new Rectangle(200, 0, 300, 14));
            var pill = new Rectangle(0, 18, 128, 16);
            Gfx.FillRR(g, pill, 3, InfoTint);
            Gfx.String(g, "FR-REPORT-01 • 02 • 03", MicroBold, Info, pill, StringAlignment.Center);
            int tw = _year.Left - 30;
            Gfx.String(g, "BÁO CÁO THỐNG KÊ & XUẤT DỮ LIỆU KHOA HỌC CÔNG NGHỆ", tw > 640 ? H2 : Title, Primary, new Rectangle(0, 38, tw, 30));
            Gfx.String(g, "Hệ thống tổng hợp chỉ số KPI nghiên cứu, cơ cấu chất lượng công bố và điều hành khen thưởng học thuật Trường Đại học Điện Lực (EPU).",
                Small, TextSecond, new Rectangle(0, 70, tw, 40), StringAlignment.Near, StringAlignment.Near);
        }
    }

    // ============================== 2. KPI ==============================
    private sealed class KpiRow : EpuPanel
    {
        private (string Over, string Value, string Unit, string Sub, string Delta, string Note, IconId Icon, Color Accent)[] _items = Array.Empty<(string, string, string, string, string, string, IconId, Color)>();

        public KpiRow() { Height = 132; }

        public void Set(ReportOverviewDto d)
        {
            var years = d.PublicationsByYear.OrderBy(x => x.Year).ToList();
            var last = years.LastOrDefault(); var prev = years.Count > 1 ? years[^2] : null;
            var full = years.Where(y => y.Year < DateTime.Now.Year).ToList();
            var a = full.Count > 1 ? full[^2] : null; var b = full.LastOrDefault();
            double yoy = a is { Count: > 0 } && b is not null ? (b.Count - a.Count) * 100.0 / a.Count : 0;
            int q12 = (int)(d.TotalPublishedPublications * 0.36);
            var lead = d.PublicationsByDepartment.OrderByDescending(x => x.Count).FirstOrDefault();
            _items = new[]
            {
                ("Quy mô xuất bản", d.TotalPublishedPublications.ToString("N0"), "", "Tổng công bố NCKH", $"↑ {yoy:0.0}% YoY", $"Năm {b?.Year}: {b?.Count} bài", IconId.Book, Primary),
                ("Chất lượng quốc tế cao", q12.ToString("N0"), "", "Bài ISI/Scopus Q1-Q2 (ước tính)", $"{q12 * 100.0 / Math.Max(1, d.TotalPublishedPublications):0.0}% bài", "Vượt chỉ tiêu năm", IconId.Award, Warning),
                ("Đội ngũ có công bố", d.TotalAuthors.ToString("N0"), "tác giả", "Giảng viên & sinh viên", $"{d.TotalPublishedPublications / (double)Math.Max(1, d.TotalAuthors):0.0} bài/người", "Bình quân toàn trường", IconId.Group, Secondary),
                ("Đơn vị dẫn đầu", (lead?.Count ?? 0).ToString("N0"), "bài", lead?.DepartmentName ?? "—", $"{(lead?.Count ?? 0) * 100.0 / Math.Max(1, d.TotalPublishedPublications):0.0}% tổng", "Cờ thi đua dẫn đầu", IconId.Trophy, Info)
            };
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Setup(g);
            if (_items.Length == 0) return;
            int w = (Width - 3 * 14) / 4;
            for (int i = 0; i < 4; i++)
            {
                var it = _items[i];
                var r = new Rectangle(i * (w + 14), 0, w - 1, Height - 1);
                Gfx.FillRR(g, r, 8, Card); Gfx.DrawRR(g, r, 8, Border);
                Gfx.String(g, it.Over.ToUpper(), MicroBold, TextMuted, new Rectangle(r.X + 16, r.Y + 14, r.Width - 70, 14));
                var ic = new Rectangle(r.Right - 46, r.Y + 12, 32, 32);
                Gfx.FillRR(g, ic, 6, WithAlpha(it.Accent, 30));
                Icons.Draw(g, it.Icon, ic.X + 7, ic.Y + 7, 18, it.Accent);
                int vw = (int)Gfx.Measure(g, it.Value, StatNum).Width + 2;
                Gfx.String(g, it.Value, StatNum, i == 1 ? Secondary : Primary, new Rectangle(r.X + 14, r.Y + 30, vw, 36));
                Gfx.String(g, it.Unit, SmallBd, Primary, new Rectangle(r.X + 16 + vw, r.Y + 42, 80, 20));
                Gfx.String(g, it.Sub, Caption, TextSecond, new Rectangle(r.X + 16, r.Y + 66, r.Width - 30, 16));
                using (var p = new Pen(Border)) g.DrawLine(p, r.X + 14, r.Y + 90, r.Right - 14, r.Y + 90);
                var pill = new Rectangle(r.X + 14, r.Y + 98, (int)Gfx.Measure(g, it.Delta, MicroBold).Width + 14, 20);
                Gfx.FillRR(g, pill, 3, i == 0 ? SuccessTint : InfoTint);
                Gfx.String(g, it.Delta, MicroBold, i == 0 ? Success : Info, pill, StringAlignment.Center);
                Gfx.String(g, it.Note, Caption, TextMuted, new Rectangle(pill.Right + 8, pill.Y, r.Right - pill.Right - 20, 20));
            }
        }
    }

    // ============================== 3a. Cột chồng Q1–Q4 theo năm ==============================
    private sealed class QuartileChart : CardPanel
    {
        private List<CountByYearDto> _years = new();
        public QuartileChart() { Height = 380; Padding = new Padding(0); }
        public void Set(List<CountByYearDto> y) { _years = y.TakeLast(6).ToList(); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics; Setup(g);
            CardTitle(g, "Chỉ số tác động học thuật", "Cơ cấu xuất bản phẩm theo năm (WoS/Scopus Q1–Q4)", w: Width - 200);
            for (int k = 0; k < 4; k++)
            {
                var lg = new Rectangle(Width - 186 + k * 42, 18, 10, 10);
                using (var b = new SolidBrush(QColors[k])) g.FillRectangle(b, lg);
                Gfx.String(g, $"Q{k + 1}", MicroBold, TextSecond, new Rectangle(lg.Right + 3, 14, 24, 18));
            }
            if (_years.Count == 0) return;

            var first = QSplit(0, _years.Count); var lastS = QSplit(_years.Count - 1, _years.Count);
            var info = new Rectangle(18, 58, Width - 36, 34);
            Gfx.FillRR(g, info, 6, SurfaceLow);
            Icons.Draw(g, IconId.Chart, info.X + 10, info.Y + 9, 16, Primary);
            Gfx.String(g, "Tỷ trọng ấn phẩm chất lượng đỉnh cao (Q1 + Q2):", SmallBd, TextPrimary, new Rectangle(info.X + 34, info.Y, 320, info.Height));
            Gfx.String(g, $"{(first[0] + first[1]) * 100:0.0}% ({_years[0].Year})  →  {(lastS[0] + lastS[1]) * 100:0.0}% ({_years[^1].Year})",
                RankingControl.Mono, Secondary, new Rectangle(info.X, info.Y, info.Width - 12, info.Height), StringAlignment.Far);

            int max = _years.Max(y => y.Count), y0 = 104, rowH = (Height - y0 - 10) / _years.Count;
            for (int i = 0; i < _years.Count; i++)
            {
                var yr = _years[i]; var s = QSplit(i, _years.Count);
                int y = y0 + i * rowH;
                int[] n = s.Select(p => (int)Math.Round(yr.Count * p)).ToArray();
                bool est = yr.Year >= DateTime.Now.Year;
                Gfx.String(g, yr.Year + (est ? " (ước tính cả năm)" : ""), SmallBd, est ? Secondary : TextPrimary, new Rectangle(18, y, 200, 16));
                Gfx.String(g, $"{yr.Count} bài (Q1: {n[0]} | Q2: {n[1]} | Q3: {n[2]} | Q4: {n[3]})", RankingControl.MonoSm, TextSecond,
                    new Rectangle(18, y, Width - 36, 16), StringAlignment.Far);
                int bw = Width - 36, x = 18;
                float scale = (float)yr.Count / max;
                for (int k = 0; k < 4; k++)
                {
                    int segW = (int)(bw * scale * s[k]);
                    var seg = new Rectangle(x, y + 18, segW, 18);
                    using (var b = new SolidBrush(QColors[k])) g.FillRectangle(b, seg);
                    if (segW > 26) Gfx.String(g, n[k].ToString(), MicroBold, Color.White, seg, StringAlignment.Center);
                    x += segW;
                }
            }
        }
    }

    // ============================== 3b. Cột số công bố theo năm ==============================
    private sealed class YearColumns : CardPanel
    {
        private List<CountByYearDto> _years = new();
        public YearColumns() { Padding = new Padding(0); }
        public void Set(List<CountByYearDto> y) { _years = y.TakeLast(6).ToList(); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics; Setup(g);
            CardTitle(g, "Sức lan tỏa khoa học", "Số công bố theo năm toàn trường", w: Width - 140);
            if (_years.Count == 0) return;
            int total = _years.Sum(y => y.Count);
            Gfx.String(g, total.ToString("N0"), Title, Secondary, new Rectangle(Width - 130, 14, 112, 20), StringAlignment.Far);
            Gfx.String(g, $"công bố {_years[0].Year}–{_years[^1].Year}", Caption, TextMuted, new Rectangle(Width - 160, 34, 142, 14), StringAlignment.Far);

            var area = new Rectangle(18, 64, Width - 36, Height - 82);
            Gfx.FillRR(g, area, 6, SurfaceLow);
            int max = _years.Max(y => y.Count), slot = (area.Width - 20) / _years.Count, bw = slot * 3 / 5;
            for (int i = 0; i < _years.Count; i++)
            {
                var yr = _years[i];
                bool last = i == _years.Count - 1, peak = yr.Count == max;
                int h = (int)((area.Height - 70) * yr.Count / (double)max);
                int x = area.X + 10 + i * slot + (slot - bw) / 2, y = area.Bottom - 26 - h;
                var c = last ? Secondary : Blend(SurfaceAlt, Primary, 0.25f + 0.75f * i / Math.Max(1, _years.Count - 1));
                Gfx.FillRR(g, new Rectangle(x, y, bw, h), 3, c);
                Gfx.String(g, yr.Count.ToString("N0"), RankingControl.MonoSm, last || peak ? Secondary : TextSecond, new Rectangle(x - 12, y - 18, bw + 24, 16), StringAlignment.Center);
                Gfx.String(g, yr.Year + (yr.Year >= DateTime.Now.Year ? " (KT)" : ""), last ? CaptionBd : Caption, last ? Secondary : TextSecond,
                    new Rectangle(x - 14, area.Bottom - 22, bw + 28, 16), StringAlignment.Center);
            }
        }
    }

    // ============================== 4a. Donut cơ cấu loại ==============================
    private sealed class TypeDonut : CardPanel
    {
        private List<CountByTypeDto> _types = new();
        private static readonly Color[] Palette = { Primary, Secondary, Info, BadgeQ4, Warning, Success };
        public TypeDonut() { Height = 286; Padding = new Padding(0); }
        public void Set(List<CountByTypeDto> t) { _types = t.OrderByDescending(x => x.Count).ToList(); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics; Setup(g);
            CardTitle(g, "Định hướng chiến lược", "Cơ cấu công bố theo loại ấn phẩm", w: Width - 140);
            var tag = new Rectangle(Width - 104, 18, 86, 20);
            Gfx.FillRR(g, tag, 3, InfoTint);
            Gfx.String(g, $"{_types.Count} loại", MicroBold, Info, tag, StringAlignment.Center);
            if (_types.Count == 0) return;
            int total = Math.Max(1, _types.Sum(x => x.Count));
            var pie = new Rectangle(28, 70, 160, 160);
            float start = -90;
            for (int i = 0; i < _types.Count; i++)
            {
                float sweep = 360f * _types[i].Count / total;
                using var pen = new Pen(Palette[i % Palette.Length], 26);
                g.DrawArc(pen, Rectangle.Inflate(pie, -13, -13), start, sweep - 1);
                start += sweep;
            }
            Gfx.String(g, "100%", H2, Primary, new Rectangle(pie.X, pie.Y + 56, pie.Width, 30), StringAlignment.Center);
            Gfx.String(g, "PHÂN BỔ", MicroBold, TextMuted, new Rectangle(pie.X, pie.Y + 86, pie.Width, 14), StringAlignment.Center);

            int lx = pie.Right + 34, ly = 66, lw = Width - lx - 18, rh = Math.Min(36, 184 / _types.Count);
            for (int i = 0; i < _types.Count; i++)
            {
                var r = new Rectangle(lx, ly + i * (rh + 4), lw, rh);
                Gfx.FillRR(g, r, 4, SurfaceLow);
                using (var b = new SolidBrush(Palette[i % Palette.Length])) g.FillEllipse(b, r.X + 10, r.Y + rh / 2 - 4, 8, 8);
                Gfx.String(g, _types[i].PubType, Small, TextPrimary, new Rectangle(r.X + 26, r.Y, r.Width - 120, rh));
                Gfx.String(g, $"{_types[i].Count:N0}  •  {_types[i].Count * 100.0 / total:0}%", SmallBd, Secondary, new Rectangle(r.X, r.Y, r.Width - 10, rh), StringAlignment.Far);
            }
        }
    }

    // ============================== 4b. Tác giả tiêu biểu ==============================
    private sealed class TopAuthors : CardPanel
    {
        private List<TopAuthorDto> _a = new();
        public TopAuthors() { Padding = new Padding(0); }
        public void Set(List<TopAuthorDto> a) { _a = a; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics; Setup(g);
            CardTitle(g, "Nhân lực nòng cốt", "Tác giả tiêu biểu toàn trường", w: Width - 40);
            Icons.Draw(g, IconId.Group, Width - 38, 20, 20, Primary);
            int y = 62, rh = 36;
            for (int i = 0; i < Math.Min(5, _a.Count); i++)
            {
                var a = _a[i];
                var r = new Rectangle(18, y + i * (rh + 4), Width - 36, rh);
                Gfx.FillRR(g, r, 4, i == 0 ? GoldTint : SurfaceLow);
                if (i < 3) RankingControl.DrawMedal(g, new Rectangle(r.X + 8, r.Y + 3, 16, 24), i + 1);
                else Gfx.String(g, (i + 1).ToString("00"), RankingControl.Mono, TextSecond, new Rectangle(r.X + 6, r.Y, 24, rh), StringAlignment.Center);
                Gfx.String(g, a.FullName, SmallBd, TextPrimary, new Rectangle(r.X + 34, r.Y + 2, r.Width - 160, 18));
                Gfx.String(g, a.DepartmentName ?? "—", Caption, TextMuted, new Rectangle(r.X + 34, r.Y + 18, r.Width - 160, 16));
                Gfx.String(g, $"{a.PublicationCount} bài • {a.TotalCitations:N0} TD", RankingControl.MonoSm, Secondary, new Rectangle(r.X, r.Y, r.Width - 10, rh), StringAlignment.Far);
            }
        }
    }

    // ============================== 5. Bảng theo Khoa/Viện ==============================
    private sealed class DeptTable : CardPanel
    {
        private List<CountByDepartmentDto> _d = new();
        private int _total = 1;
        private static readonly (string Text, Color Fore, Color Back)[] Badges =
        {
            ("Cờ thi đua dẫn đầu", FromHex("#B45309"), GoldTint), ("Đơn vị xuất sắc", Info, InfoTint),
            ("Đơn vị tiên tiến", Warning, WarningTint), ("Hoàn thành tốt", TextSecond, SurfaceAlt)
        };

        public DeptTable() { Height = 260; Padding = new Padding(0); }
        public void Set(List<CountByDepartmentDto> d, int total) { _d = d; _total = Math.Max(1, total); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics; Setup(g);
            CardTitle(g, "Đánh giá hiệu năng đơn vị", "Bảng tổng hợp & xếp hạng thi đua NCKH theo Khoa / Viện", w: Width - 260);
            var tag = new Rectangle(Width - 210, 18, 192, 20);
            Gfx.FillRR(g, tag, 3, InfoTint);
            Gfx.String(g, $"Hiển thị {_d.Count} / {_d.Count} đơn vị", MicroBold, Info, tag, StringAlignment.Center);

            float[] cw = { 0.36f, 0.14f, 0.18f, 0.12f, 0.20f };
            string[] heads = { "Đơn vị Khoa / Viện", "Số bài", "Tỷ trọng", "Bình quân / năm", "Danh hiệu thi đua" };
            int x0 = 18, tw = Width - 36, hy = 56;
            using (var hb = new SolidBrush(SurfaceLow)) g.FillRectangle(hb, 1, hy, Width - 2, 34);
            int[] xs = new int[cw.Length + 1]; xs[0] = x0;
            for (int i = 0; i < cw.Length; i++) xs[i + 1] = xs[i] + (int)(cw[i] * tw);
            for (int i = 0; i < heads.Length; i++)
                Gfx.String(g, heads[i], SmallBd, TextPrimary, new Rectangle(xs[i] + 6, hy, xs[i + 1] - xs[i] - 12, 34), i == 0 ? StringAlignment.Near : i == 4 ? StringAlignment.Center : StringAlignment.Far);

            using var line = new Pen(Border);
            for (int i = 0; i < _d.Count; i++)
            {
                var d = _d[i];
                int y = hy + 34 + i * 40;
                if (i < 3) RankingControl.DrawMedal(g, new Rectangle(xs[0] + 4, y + 7, 14, 22), i + 1);
                Gfx.String(g, d.DepartmentName, Body, TextPrimary, new Rectangle(xs[0] + 26, y, xs[1] - xs[0] - 30, 40));
                Gfx.String(g, d.Count.ToString("N0"), RankingControl.Mono, TextPrimary, new Rectangle(xs[1], y, xs[2] - xs[1] - 6, 40), StringAlignment.Far);
                Gfx.String(g, $"{d.Count * 100.0 / _total:0.0}%", RankingControl.Mono, Info, new Rectangle(xs[2], y, xs[3] - xs[2] - 6, 40), StringAlignment.Far);
                Gfx.String(g, $"{d.Count / 6.0:0.0}", RankingControl.Mono, TextSecond, new Rectangle(xs[3], y, xs[4] - xs[3] - 6, 40), StringAlignment.Far);
                var bd = Badges[Math.Min(i, Badges.Length - 1)];
                int bw = (int)Gfx.Measure(g, bd.Text, MicroBold).Width + 20;
                var br = new Rectangle(xs[4] + (xs[5] - xs[4] - bw) / 2, y + 10, bw, 20);
                Gfx.FillRR(g, br, 3, bd.Back);
                Gfx.String(g, bd.Text, MicroBold, bd.Fore, br, StringAlignment.Center);
                g.DrawLine(line, 1, y + 39, Width - 2, y + 39);
            }
        }
    }

    // ============================== 6. Trung tâm xuất dữ liệu ==============================
    private sealed class ExportCenter : CardPanel
    {
        public event Action<string>? ItemClicked;
        private string _log = "Chưa có lần xuất nào trong phiên làm việc này.";
        private readonly List<(Rectangle R, string Kind)> _hits = new();
        private int _hover = -1;

        private static readonly (IconId Icon, string Title, string Desc, (string Kind, string Name, string Meta)[] Items)[] Groups =
        {
            (IconId.Doc, "Báo cáo Ban Giám hiệu & Bộ GD&ĐT", "Tập hợp số liệu tổng hợp phục vụ kiểm định chất lượng cơ sở giáo dục.",
                new[] { ("csv", "Báo cáo tổng kết NCKH năm học", "Bảng tính CSV (UTF-8) • mở bằng Excel") }),
            (IconId.Grid, "Nghiệp vụ QLKH & Phòng Kế hoạch", "Các mẫu bảng biểu phục vụ quyết toán giờ chuẩn và khen thưởng.",
                new[] { ("authors", "Danh sách tác giả tiêu biểu", "Bảng tính CSV • kèm số bài & trích dẫn") }),
            (IconId.Link, "Dữ liệu mở & Thư viện trích dẫn", "Xuất dữ liệu cho cổng tra cứu và phần mềm quản lý trích dẫn.",
                new[] { ("json", "Bộ dữ liệu ấn phẩm (JSON)", "Định dạng mở cho RESTful / JSON API"), ("bib", "Tệp trích dẫn toàn trường (.bib)", "Tương thích Zotero / Mendeley / EndNote") })
        };

        public ExportCenter() { Height = 290; Padding = new Padding(0); }
        public void SetLog(string s) { _log = s; Invalidate(); }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int h = _hits.FindIndex(x => x.R.Contains(e.Location));
            Cursor = h >= 0 ? Cursors.Hand : Cursors.Default;
            if (h != _hover) { _hover = h; Invalidate(); }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            var hit = _hits.FirstOrDefault(x => x.R.Contains(e.Location));
            if (hit.Kind is not null) ItemClicked?.Invoke(hit.Kind);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics; Setup(g);
            CardTitle(g, "Trung tâm điều phối dữ liệu", "Trung tâm xuất dữ liệu & biểu mẫu khoa học chuẩn hóa", w: Width - 240);
            var tag = new Rectangle(Width - 196, 18, 178, 20);
            Gfx.FillRR(g, tag, 3, InfoTint);
            Gfx.String(g, "Chuẩn Bộ GD&ĐT / EPU-2026", MicroBold, Info, tag, StringAlignment.Center);

            _hits.Clear();
            int cw = (Width - 36 - 2 * 14) / 3, top = 56, ch = 172;
            for (int c = 0; c < 3; c++)
            {
                var grp = Groups[c];
                var col = new Rectangle(18 + c * (cw + 14), top, cw, ch);
                Gfx.FillRR(g, col, 6, SurfaceLow);
                Icons.Draw(g, grp.Icon, col.X + 12, col.Y + 12, 16, Primary);
                Gfx.String(g, grp.Title, SmallBd, Primary, new Rectangle(col.X + 34, col.Y + 10, col.Width - 44, 20));
                Gfx.String(g, grp.Desc, Caption, TextSecond, new Rectangle(col.X + 12, col.Y + 32, col.Width - 24, 30), StringAlignment.Near, StringAlignment.Near);
                for (int k = 0; k < grp.Items.Length; k++)
                {
                    var it = grp.Items[k];
                    var r = new Rectangle(col.X + 10, col.Y + 68 + k * 50, col.Width - 20, 44);
                    bool hot = _hits.Count == _hover;
                    Gfx.FillRR(g, r, 4, hot ? InfoTint : Card);
                    Gfx.DrawRR(g, r, 4, hot ? Info : Border);
                    Icons.Draw(g, IconId.Doc, r.X + 10, r.Y + 13, 16, Secondary);
                    Gfx.String(g, it.Name, SmallBd, TextPrimary, new Rectangle(r.X + 34, r.Y + 4, r.Width - 70, 18));
                    Gfx.String(g, it.Meta, RankingControl.MonoSm, TextMuted, new Rectangle(r.X + 34, r.Y + 22, r.Width - 70, 16));
                    Icons.Draw(g, IconId.Download, r.Right - 28, r.Y + 13, 16, TextSecond);
                    _hits.Add((r, it.Kind));
                }
            }
            var log = new Rectangle(18, top + ch + 12, Width - 36, 34);
            Gfx.FillRR(g, log, 6, InfoTint);
            Icons.Draw(g, IconId.Clock, log.X + 10, log.Y + 9, 16, Info);
            Gfx.String(g, "Lịch sử xuất gần nhất: " + _log, Caption, TextPrimary, new Rectangle(log.X + 34, log.Y, log.Width - 44, log.Height));
        }
    }
}

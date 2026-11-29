using System.Drawing;
using System.Text;
using System.Windows.Forms;
using EPU.Research.Application.DTOs;
using EPU.Research.Application.Services;
using EPU.Research.UI.WinForms.Data;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Báo cáo &amp; Thống kê (FR-REPORT-01/02): 4 chỉ số tổng quan, biểu đồ theo năm và theo loại,
/// bảng tác giả tiêu biểu, xuất CSV. Có CSDL → IReportService; không → dữ liệu demo.
/// </summary>
public class ReportsControl : UserControl, INavigatable
{
    private readonly KpiStrip _kpis = new();
    private readonly BarChart _byYear = new("Số ấn phẩm theo năm", vertical: true);
    private readonly BarChart _byType = new("Theo loại ấn phẩm", vertical: false);
    private readonly BarChart _byDept = new("Theo đơn vị", vertical: false);
    private readonly DataGridView _top = PageKit.Grid();
    private ReportOverviewDto? _data;

    public ReportsControl()
    {
        Dock = DockStyle.Fill;
        BackColor = Surface;
        Font = Body;
        Padding = PageKit.PagePadding;

        var export = PageKit.Button("Xuất CSV", true, 120, IconId.Doc);
        export.Clicked += async (_, __) => await ExportAsync();
        var reload = PageKit.Button("Làm mới", false, 100);
        reload.Clicked += async (_, __) => await LoadAsync();

        // Lưới biểu đồ 3 cột
        var charts = new TableLayoutPanel { Dock = DockStyle.Top, Height = 250, ColumnCount = 3, BackColor = Surface };
        for (int i = 0; i < 3; i++) charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
        foreach (var (c, i) in new Control[] { _byYear, _byType, _byDept }.Select((c, i) => (c, i)))
        {
            var card = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(i == 0 ? 0 : 8, 0, i == 2 ? 0 : 8, 0) };
            c.Dock = DockStyle.Fill;
            card.Controls.Add(c);
            charts.Controls.Add(card, i, 0);
        }

        _top.Col("#", 30, true); _top.Col("Tác giả", 200); _top.Col("Đơn vị", 180);
        _top.Col("Số ấn phẩm", 80, true); _top.Col("Tổng trích dẫn", 90, true);
        var topCard = new CardPanel { Dock = DockStyle.Fill };
        topCard.Controls.Add(_top);
        topCard.Controls.Add(new Label { Text = "Tác giả tiêu biểu", Font = Title, ForeColor = Primary, Dock = DockStyle.Top, Height = 30 });

        Controls.Add(PageKit.Header("Báo cáo & Thống kê", "Tổng quan hoạt động công bố khoa học toàn trường."));
        Controls.Add(PageKit.Toolbar(export, reload));
        Controls.Add(_kpis);
        Controls.Add(charts);
        Controls.Add(new Panel { Dock = DockStyle.Top, Height = 16 });
        Controls.Add(topCard);
        PageKit.FinishLayout(this);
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
        var lastYear = d.PublicationsByYear.OrderBy(x => x.Year).LastOrDefault();
        var leadDept = d.PublicationsByDepartment.OrderByDescending(x => x.Count).FirstOrDefault();
        _kpis.Set(new[]
        {
            ("Ấn phẩm đã công bố", d.TotalPublishedPublications.ToString("N0"), Primary),
            ("Tác giả có công bố", d.TotalAuthors.ToString("N0"), Info),
            ($"Ấn phẩm năm {lastYear?.Year}", (lastYear?.Count ?? 0).ToString("N0"), Success),
            ("Đơn vị dẫn đầu", leadDept?.DepartmentName ?? "—", Secondary)
        });
        _byYear.SetData(d.PublicationsByYear.OrderBy(x => x.Year).Select(x => (x.Year.ToString(), x.Count)).ToList());
        _byType.SetData(d.PublicationsByType.Select(x => (x.PubType, x.Count)).ToList());
        _byDept.SetData(d.PublicationsByDepartment.Select(x => (x.DepartmentName, x.Count)).ToList());

        _top.Rows.Clear();
        int rank = 1;
        foreach (var a in d.TopAuthors)
            _top.Rows.Add(rank++, a.FullName, a.DepartmentName ?? "—", a.PublicationCount, a.TotalCitations);
    }

    private async Task ExportAsync()
    {
        using var dlg = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = $"bao-cao-nckh-{DateTime.Now:yyyyMMdd}.csv" };
        if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;
        try
        {
            var service = AppSession.GetService<IReportService>();
            string csv = service is null ? BuildDemoCsv() : await service.ExportCsvAsync(null);
            // BOM UTF-8 để Excel hiển thị đúng tiếng Việt
            await File.WriteAllTextAsync(dlg.FileName, csv, new UTF8Encoding(true));
            MessageBox.Show(this, "Đã xuất báo cáo:\n" + dlg.FileName, "EPU Research Hub", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Xuất thất bại: " + ex.Message, "EPU Research Hub", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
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

    public void OnNavigatedFrom() { }

    public void OnNavigatedTo(object? parameter = null)
    {
        if (_data is null) _ = LoadAsync();
    }

    /// <summary>Hàng 4 ô chỉ số.</summary>
    private sealed class KpiStrip : EpuPanel
    {
        private (string Label, string Value, Color Accent)[] _items = Array.Empty<(string, string, Color)>();
        public KpiStrip() { Dock = DockStyle.Top; Height = 104; }
        public void Set((string, string, Color)[] items) { _items = items; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            if (_items.Length == 0) return;
            int w = (Width - Gap * (_items.Length - 1)) / _items.Length;
            for (int i = 0; i < _items.Length; i++)
            {
                var (label, value, accent) = _items[i];
                var r = new Rectangle(i * (w + Gap), 0, w - 1, Height - Gap - 1);
                Gfx.FillRR(g, r, RadiusCard, Card);
                Gfx.DrawRR(g, r, RadiusCard, Border);
                Gfx.FillRR(g, new Rectangle(r.X, r.Y + 14, 4, r.Height - 28), 2, accent);
                Gfx.String(g, label, Small, TextMuted, new Rectangle(r.X + 18, r.Y + 12, r.Width - 30, 18));
                var font = value.Length > 12 ? Title : StatNum;
                Gfx.String(g, value, font, accent, new Rectangle(r.X + 18, r.Y + 34, r.Width - 30, 40));
            }
        }
    }

    /// <summary>Biểu đồ cột GDI+ tối giản (dọc theo năm, ngang theo nhóm).</summary>
    private sealed class BarChart : EpuPanel
    {
        private readonly string _title;
        private readonly bool _vertical;
        private List<(string Label, int Value)> _data = new();

        public BarChart(string title, bool vertical) { _title = title; _vertical = vertical; BackColor = Card; }
        public void SetData(List<(string, int)> data) { _data = data; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Card);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            Gfx.String(g, _title, Title, Primary, new Rectangle(0, 0, Width, 26));
            if (_data.Count == 0) return;
            int max = Math.Max(1, _data.Max(x => x.Value));
            var area = new Rectangle(0, 36, Width, Height - 40);

            if (_vertical)
            {
                int slot = area.Width / _data.Count, barW = Math.Max(8, slot * 3 / 5);
                for (int i = 0; i < _data.Count; i++)
                {
                    var (label, v) = _data[i];
                    int h = (int)((area.Height - 40) * (v / (double)max));
                    int x = area.X + i * slot + (slot - barW) / 2, y = area.Bottom - 20 - h;
                    Gfx.FillRR(g, new Rectangle(x, y, barW, Math.Max(h, 2)), 4, i == _data.Count - 1 ? Secondary : PrimaryCont);
                    Gfx.String(g, v.ToString(), CaptionBd, TextSecond, new Rectangle(x - 10, y - 18, barW + 20, 16), StringAlignment.Center);
                    Gfx.String(g, label, Caption, TextMuted, new Rectangle(x - 10, area.Bottom - 18, barW + 20, 16), StringAlignment.Center);
                }
            }
            else
            {
                int rowH = Math.Min(34, area.Height / _data.Count), labelW = Math.Min(150, area.Width / 2);
                for (int i = 0; i < _data.Count; i++)
                {
                    var (label, v) = _data[i];
                    int y = area.Y + i * rowH;
                    Gfx.String(g, label, Small, TextSecond, new Rectangle(0, y, labelW - 6, rowH));
                    int full = area.Width - labelW - 44, w = (int)(full * (v / (double)max));
                    Gfx.FillRR(g, new Rectangle(labelW, y + rowH / 2 - 6, full, 12), 6, SurfaceAlt);
                    Gfx.FillRR(g, new Rectangle(labelW, y + rowH / 2 - 6, Math.Max(w, 4), 12), 6, Info);
                    Gfx.String(g, v.ToString(), CaptionBd, TextSecond, new Rectangle(labelW + full + 4, y, 40, rowH));
                }
            }
        }
    }
}

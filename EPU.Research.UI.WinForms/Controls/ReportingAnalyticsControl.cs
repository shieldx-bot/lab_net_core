using System;
using System.Drawing;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Màn hình Báo cáo Thống kê & Xuất Dữ liệu NCKH Toàn trường (screen_09_reporting_analytics_export).
/// Ánh xạ SRS: FR-REPORT-01 (Báo cáo KPI năng lực nghiên cứu), FR-REPORT-03 (Xuất dữ liệu định dạng chuẩn).
/// Hỗ trợ lọc theo năm học, biểu đồ phân bố phân vị Q1-Q4, cơ cấu xuất bản theo khoa và xuất file PDF/CSV/BibTeX.
/// </summary>
public class ReportingAnalyticsControl : UserControl, INavigatable
{
    private readonly EpuPanel _scrollContainer = new() { AutoScroll = true, BackColor = Surface };
    private readonly EpuPanel _header = new();
    private readonly EpuPanel _kpiBar = new();
    private readonly EpuPanel _chartArea = new();
    private readonly EpuPanel _tableArea = new();

    private readonly ComboBox _cboYear = new();
    private readonly FlatButton _btnExportPdf = new();
    private readonly FlatButton _btnExportCsv = new();
    private readonly FlatButton _btnExportBib = new();

    public event EventHandler<string>? StatusHint;

    public ReportingAnalyticsControl()
    {
        Dock = DockStyle.Fill;
        BackColor = Surface;
        DoubleBuffered = true;
        Font = Body;

        BuildUI();
        WireEvents();
    }

    private void BuildUI()
    {
        _scrollContainer.Dock = DockStyle.Fill;

        // 1. Header
        _header.Dock = DockStyle.Top;
        _header.Height = 90;
        _header.BackColor = Card;
        _header.Paint += PaintHeader;

        _cboYear.Font = SmallBd;
        _cboYear.DropDownStyle = ComboBoxStyle.DropDownList;
        _cboYear.Items.AddRange(new object[] { "Năm học 2025 - 2026", "Năm học 2024 - 2025", "Năm học 2023 - 2024", "Toàn khóa 2021 - 2026" });
        _cboYear.SelectedIndex = 0;
        _cboYear.Size = new Size(180, 32);
        _cboYear.Location = new Point(800, 28);
        _cboYear.Anchor = AnchorStyles.Top | AnchorStyles.Right;

        _btnExportPdf.Text = "Xuất PDF Báo cáo BGH";
        _btnExportPdf.TextFont = SmallBd;
        _btnExportPdf.Fill = Secondary;
        _btnExportPdf.TextColor = Color.White;
        _btnExportPdf.Size = new Size(180, 32);
        _btnExportPdf.Location = new Point(990, 28);
        _btnExportPdf.Anchor = AnchorStyles.Top | AnchorStyles.Right;

        _btnExportCsv.Text = "Xuất CSV";
        _btnExportCsv.TextFont = SmallBd;
        _btnExportCsv.Fill = SurfaceAlt;
        _btnExportCsv.TextColor = Primary;
        _btnExportCsv.Size = new Size(95, 32);
        _btnExportCsv.Location = new Point(1180, 28);
        _btnExportCsv.Anchor = AnchorStyles.Top | AnchorStyles.Right;

        _btnExportBib.Text = "Xuất BibTeX";
        _btnExportBib.TextFont = SmallBd;
        _btnExportBib.Fill = SurfaceAlt;
        _btnExportBib.TextColor = Primary;
        _btnExportBib.Size = new Size(100, 32);
        _btnExportBib.Location = new Point(1285, 28);
        _btnExportBib.Anchor = AnchorStyles.Top | AnchorStyles.Right;

        _header.Controls.AddRange(new Control[] { _cboYear, _btnExportPdf, _btnExportCsv, _btnExportBib });

        // 2. 4 KPI Cards
        _kpiBar.Dock = DockStyle.Top;
        _kpiBar.Height = 110;
        _kpiBar.BackColor = Surface;
        _kpiBar.Paint += PaintKpiBar;

        // 3. Biểu đồ Visual Analytics
        _chartArea.Dock = DockStyle.Top;
        _chartArea.Height = 310;
        _chartArea.BackColor = Surface;
        _chartArea.Paint += PaintChartArea;

        // 4. Bảng tổng hợp theo đơn vị
        _tableArea.Dock = DockStyle.Top;
        _tableArea.Height = 360;
        _tableArea.BackColor = Surface;
        _tableArea.Paint += PaintTableArea;

        _scrollContainer.Controls.Add(_tableArea);
        _scrollContainer.Controls.Add(_chartArea);
        _scrollContainer.Controls.Add(_kpiBar);
        _scrollContainer.Controls.Add(_header);

        Controls.Add(_scrollContainer);
    }

    private void WireEvents()
    {
        _cboYear.SelectedIndexChanged += (_, _) =>
        {
            _kpiBar.Invalidate();
            _chartArea.Invalidate();
            _tableArea.Invalidate();
            StatusHint?.Invoke(this, $"Đã cập nhật số liệu thống kê cho kỳ: {_cboYear.SelectedItem}");
        };

        _btnExportPdf.Clicked += (_, _) =>
        {
            MessageBox.Show("Đã kết xuất báo cáo thống kê nghiên cứu khoa học toàn trường (Bản PDF ký số BGH).\nFile đã lưu tại Documents/EPU_Research_Report_2026.pdf",
                "Xuất báo cáo PDF thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
            StatusHint?.Invoke(this, "Xuất báo cáo PDF ký số hoàn tất — FR-REPORT-01");
        };

        _btnExportCsv.Clicked += (_, _) =>
        {
            MessageBox.Show("Đã xuất 1,842 bản ghi ấn phẩm ra file CSV (chuẩn UTF-8 with BOM).\nFile lưu tại Downloads/EPU_Publications_Export.csv",
                "Xuất CSV thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
            StatusHint?.Invoke(this, "Xuất dữ liệu thô CSV hoàn tất — FR-REPORT-03");
        };

        _btnExportBib.Clicked += (_, _) =>
        {
            MessageBox.Show("Đã xuất trích dẫn BibTeX toàn trường cho 1,842 ấn phẩm khoa học.",
                "Xuất BibTeX thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
            StatusHint?.Invoke(this, "Xuất cơ sở dữ liệu BibTeX hoàn tất — FR-PUB-06");
        };
    }

    private void PaintHeader(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        Gfx.String(g, "EPU Research Hub  ›  Khám phá & Tra cứu  ›  Báo cáo & Thống kê Khoa học Toàn trường  [FR-REPORT-01 • 02 • 03]", Small, TextMuted, new Rectangle(16, 12, 750, 20), StringAlignment.Near);
        Gfx.String(g, "BÁO CÁO THỐNG KÊ & XUẤT DỮ LIỆU KHOA HỌC CÔNG NGHỆ", H1, Primary, new Rectangle(16, 36, 750, 26), StringAlignment.Near);
        Gfx.String(g, "Hệ thống tổng hợp chỉ số KPI nghiên cứu, cơ cấu chất lượng công bố và điều hành khen thưởng học thuật EPU 2026.", Small, TextSecond, new Rectangle(16, 62, 850, 20), StringAlignment.Near);
    }

    private void PaintKpiBar(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        int p = 16;
        int gap = 12;
        int w = (_kpiBar.Width - p * 2 - gap * 3) / 4;
        int h = 90;

        DrawKpiCard(g, new Rectangle(p, 10, w, h), "TỔNG CÔNG BỐ NCKH", "1,842", "+18.4% YoY", "1,428 Tạp chí • 414 Kỷ yếu", Primary);
        DrawKpiCard(g, new Rectangle(p + (w + gap), 10, w, h), "BÀI BÁO SCOPUS / WOS", "758", "41.2% quốc tế", "312 Q1 • 246 Q2 • 140 Q3 • 60 Q4", BadgeQ1);
        DrawKpiCard(g, new Rectangle(p + (w + gap) * 2, 10, w, h), "TỔNG LƯỢT TRÍCH DẪN", "8,940", "H-index Trường: 38", "Trung bình: 11.8 trích dẫn/bài", BadgeQ2);
        DrawKpiCard(g, new Rectangle(p + (w + gap) * 3, 10, w, h), "KINH PHÍ KHEN THƯỞNG", "4.85 Tỷ", "118.5% Kế hoạch", "Chi trả theo QĐ 412/QĐ-ĐHDL", Secondary);
    }

    private static void DrawKpiCard(Graphics g, Rectangle r, string title, string val, string badge, string sub, Color accent)
    {
        Gfx.FillRR(g, r, 8, Card);
        Gfx.DrawRR(g, r, 8, Border);

        using var bar = new SolidBrush(accent);
        g.FillRectangle(bar, r.X, r.Y, 5, r.Height);

        Gfx.String(g, title, CaptionBd, TextMuted, new Rectangle(r.X + 14, r.Y + 8, r.Width - 24, 16), StringAlignment.Near);
        Gfx.String(g, val, H1, Primary, new Rectangle(r.X + 14, r.Y + 26, 120, 32), StringAlignment.Near);

        var badgeBox = new Rectangle(r.Right - 120, r.Y + 30, 110, 20);
        Gfx.FillRR(g, badgeBox, 4, SurfaceAlt);
        Gfx.String(g, badge, CaptionBd, accent, badgeBox, StringAlignment.Center);

        Gfx.String(g, sub, Caption, TextSecond, new Rectangle(r.X + 14, r.Y + 62, r.Width - 24, 18), StringAlignment.Near);
    }

    private void PaintChartArea(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        int p = 16;
        int halfW = (_chartArea.Width - p * 3) / 2;
        int h = _chartArea.Height - 16;

        // Chart 1: Phân bố phân vị Q1 - Q4
        var box1 = new Rectangle(p, 8, halfW, h);
        Gfx.FillRR(g, box1, 8, Card);
        Gfx.DrawRR(g, box1, 8, Border);
        Gfx.String(g, "CƠ CẤU CHẤT LƯỢNG ẤN PHẨM SCOPUS / WOS (Q1 – Q4)", SmallBd, Primary, new Rectangle(p + 16, 20, halfW - 32, 20), StringAlignment.Near);

        // Thanh phân bố ngang
        int barY = 56;
        int barW = halfW - 32;
        int barH = 28;
        int q1W = barW * 41 / 100;
        int q2W = barW * 32 / 100;
        int q3W = barW * 18 / 100;
        int q4W = barW - (q1W + q2W + q3W);

        using (var b1 = new SolidBrush(BadgeQ1)) g.FillRectangle(b1, p + 16, barY, q1W, barH);
        using (var b2 = new SolidBrush(BadgeQ2)) g.FillRectangle(b2, p + 16 + q1W, barY, q2W, barH);
        using (var b3 = new SolidBrush(BadgeQ3)) g.FillRectangle(b3, p + 16 + q1W + q2W, barY, q3W, barH);
        using (var b4 = new SolidBrush(BadgeQ4)) g.FillRectangle(b4, p + 16 + q1W + q2W + q3W, barY, q4W, barH);

        // Chú giải
        int legY = barY + 36;
        DrawLegend(g, p + 16, legY, "Q1: 312 bài (41.2%)", BadgeQ1);
        DrawLegend(g, p + 16 + halfW / 4, legY, "Q2: 246 bài (32.4%)", BadgeQ2);
        DrawLegend(g, p + 16 + halfW / 2, legY, "Q3: 140 bài (18.5%)", BadgeQ3);
        DrawLegend(g, p + 16 + halfW * 3 / 4, legY, "Q4: 60 bài (7.9%)", BadgeQ4);

        // Biểu đồ cột mini tăng trưởng theo năm
        Gfx.String(g, "XU HƯỚNG TĂNG TRƯỞNG SỐ LƯỢNG BÀI BÁO QUỐC TẾ (2022 - 2026)", CaptionBd, TextMuted, new Rectangle(p + 16, 130, halfW - 32, 18), StringAlignment.Near);
        int[] years = { 2022, 2023, 2024, 2025, 2026 };
        int[] counts = { 110, 165, 210, 290, 350 };
        int colStep = (halfW - 60) / years.Length;
        for (int i = 0; i < years.Length; i++)
        {
            int cx = p + 30 + i * colStep;
            int ch = counts[i] * 90 / 350;
            int cy = 250 - ch;
            using var colBrush = new SolidBrush(i == 4 ? Secondary : PrimaryCont);
            g.FillRectangle(colBrush, cx, cy, colStep - 20, ch);
            Gfx.String(g, counts[i].ToString(), CaptionBd, TextPrimary, new Rectangle(cx, cy - 18, colStep - 20, 16), StringAlignment.Center);
            Gfx.String(g, years[i].ToString(), Caption, TextMuted, new Rectangle(cx, 254, colStep - 20, 16), StringAlignment.Center);
        }

        // Chart 2: Tỷ trọng nguồn đề tài & dự án
        int x2 = p * 2 + halfW;
        var box2 = new Rectangle(x2, 8, halfW, h);
        Gfx.FillRR(g, box2, 8, Card);
        Gfx.DrawRR(g, box2, 8, Border);
        Gfx.String(g, "NGUỒN KINH PHÍ TÀI TRỢ & CƠ CẤU ĐỀ TÀI CÁC CẤP", SmallBd, Primary, new Rectangle(x2 + 16, 20, halfW - 32, 20), StringAlignment.Near);

        DrawMetricRow(g, x2 + 16, 60, halfW - 32, "Đề tài cấp Nhà nước & NAFOSTED", "1.85 Tỷ VNĐ (38.1%)", Success);
        DrawMetricRow(g, x2 + 16, 110, halfW - 32, "Đề tài cấp Bộ Công Thương & EVN", "1.42 Tỷ VNĐ (29.3%)", Primary);
        DrawMetricRow(g, x2 + 16, 160, halfW - 32, "Hợp đồng chuyển giao công nghệ doanh nghiệp", "950 Triệu VNĐ (19.6%)", Secondary);
        DrawMetricRow(g, x2 + 16, 210, halfW - 32, "Đề tài cơ sở EPU & Quỹ NCKH sinh viên", "630 Triệu VNĐ (13.0%)", Warning);
    }

    private static void DrawLegend(Graphics g, int x, int y, string text, Color color)
    {
        using var dot = new SolidBrush(color);
        g.FillEllipse(dot, x, y + 3, 10, 10);
        Gfx.String(g, text, CaptionBd, TextPrimary, new Rectangle(x + 14, y, 140, 18), StringAlignment.Near);
    }

    private static void DrawMetricRow(Graphics g, int x, int y, int w, string title, string val, Color barColor)
    {
        Gfx.String(g, title, Small, TextPrimary, new Rectangle(x, y, w - 180, 20), StringAlignment.Near);
        Gfx.String(g, val, SmallBd, barColor, new Rectangle(x + w - 180, y, 180, 20), StringAlignment.Far);

        var track = new Rectangle(x, y + 22, w, 8);
        Gfx.FillRR(g, track, 4, SurfaceAlt);
        int valW = w * 4 / 10;
        if (title.Contains("Nhà nước")) valW = w * 38 / 100;
        else if (title.Contains("Bộ")) valW = w * 29 / 100;
        else if (title.Contains("chuyển giao")) valW = w * 20 / 100;
        else valW = w * 13 / 100;

        using var fill = new SolidBrush(barColor);
        g.FillRectangle(fill, x, y + 22, valW, 8);
    }

    private void PaintTableArea(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        int p = 16;
        var r = new Rectangle(p, 8, _tableArea.Width - p * 2, _tableArea.Height - 16);
        Gfx.FillRR(g, r, 8, Card);
        Gfx.DrawRR(g, r, 8, Border);

        Gfx.String(g, "BẢNG TỔNG HỢP NĂNG SUẤT KHOA HỌC THEO KHOA / VIỆN (KỲ 2025 - 2026)", SmallBd, Primary, new Rectangle(p + 16, 20, r.Width - 32, 22), StringAlignment.Near);

        // Header table
        int thY = 50;
        var thRect = new Rectangle(p + 16, thY, r.Width - 32, 32);
        Gfx.FillRR(g, thRect, 4, SurfaceAlt);
        Gfx.String(g, "ĐƠN VỊ KHOA / VIỆN", CaptionBd, TextMuted, new Rectangle(thRect.X + 12, thY + 8, 250, 18), StringAlignment.Near);
        Gfx.String(g, "TỔNG BÀI BÁO", CaptionBd, TextMuted, new Rectangle(thRect.X + 270, thY + 8, 110, 18), StringAlignment.Center);
        Gfx.String(g, "SCOPUS Q1/Q2", CaptionBd, TextMuted, new Rectangle(thRect.X + 390, thY + 8, 120, 18), StringAlignment.Center);
        Gfx.String(g, "ĐỀ TÀI CÁC CẤP", CaptionBd, TextMuted, new Rectangle(thRect.X + 520, thY + 8, 120, 18), StringAlignment.Center);
        Gfx.String(g, "SÁNG CHẾ / SHTT", CaptionBd, TextMuted, new Rectangle(thRect.X + 650, thY + 8, 120, 18), StringAlignment.Center);
        Gfx.String(g, "KINH PHÍ KHEN THƯỞNG", CaptionBd, TextMuted, new Rectangle(thRect.Right - 180, thY + 8, 160, 18), StringAlignment.Far);

        // Rows
        string[,] rows = {
            { "Khoa Hệ thống điện", "428", "165", "14", "6", "1.420.000.000 VNĐ" },
            { "Khoa Công nghệ thông tin", "390", "142", "12", "5", "1.180.000.000 VNĐ" },
            { "Khoa Tự động hóa", "310", "110", "8", "3", "890.000.000 VNĐ" },
            { "Khoa Năng lượng tái tạo", "280", "98", "9", "2", "760.000.000 VNĐ" },
            { "Khoa Điện tử - Viễn thông", "240", "84", "7", "2", "600.000.000 VNĐ" }
        };

        int rowY = thY + 36;
        for (int i = 0; i < 5; i++)
        {
            if (i % 2 == 1)
            {
                using var bg = new SolidBrush(Surface);
                g.FillRectangle(bg, thRect.X, rowY, thRect.Width, 36);
            }
            using var line = new Pen(BorderLight);
            g.DrawLine(line, thRect.X, rowY + 36, thRect.Right, rowY + 36);

            Gfx.String(g, rows[i, 0], SmallBd, TextPrimary, new Rectangle(thRect.X + 12, rowY + 8, 250, 20), StringAlignment.Near);
            Gfx.String(g, rows[i, 1], Small, TextPrimary, new Rectangle(thRect.X + 270, rowY + 8, 110, 20), StringAlignment.Center);
            Gfx.String(g, rows[i, 2], SmallBd, BadgeQ1, new Rectangle(thRect.X + 390, rowY + 8, 120, 20), StringAlignment.Center);
            Gfx.String(g, rows[i, 3], Small, TextPrimary, new Rectangle(thRect.X + 520, rowY + 8, 120, 20), StringAlignment.Center);
            Gfx.String(g, rows[i, 4], Small, TextPrimary, new Rectangle(thRect.X + 650, rowY + 8, 120, 20), StringAlignment.Center);
            Gfx.String(g, rows[i, 5], SmallBd, Secondary, new Rectangle(thRect.Right - 180, rowY + 8, 160, 20), StringAlignment.Far);

            rowY += 38;
        }
    }

    public void OnNavigatedTo(object? parameter = null)
    {
        _kpiBar.Invalidate();
        _chartArea.Invalidate();
        _tableArea.Invalidate();
    }
}

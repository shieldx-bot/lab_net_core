using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Data;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Minh chứng Toàn văn &amp; Xem trước Bản thảo PDF: mô phỏng trang bản in IEEE
/// (header tạp chí, tiêu đề, tác giả, 2 cột nội dung, watermark "EPU ARCHIVE
/// VERIFIED", footer trang 1/14) kèm thanh zoom 70%–130%.
/// </summary>
public sealed class FulltextPreviewBlock : EpuPanel
{
    private PublicationDetailModel _m = new();
    private int _layoutW;
    private int _zoom = 100;                       // 70..130, bước 10
    private Rectangle _zoomOutRect, _zoomInRect, _zoomFullRect;

    /// <summary>Báo cho control cha biết chiều cao đổi (sau khi zoom) để reflow.</summary>
    public event Action? HeightChanged;
    public event Action<string>? Hint;
    public event Action? FullscreenClicked;

    public void SetModel(PublicationDetailModel m)
    {
        _m = m;
        if (_layoutW > 0) ComputeHeight(_layoutW);
        Invalidate();
    }

    public int ComputeHeight(int width)
    {
        _layoutW = width;
        int canvasW = width - 48;
        int sheetW = Math.Min(canvasW - 56, 780) * _zoom / 100;
        int sheetH = 430 * _zoom / 100;
        Height = 16 + 24 + 10      // header
               + sheetH + 32       // canvas chứa sheet
               + 16;
        return Height;
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (_zoomOutRect.Contains(e.Location)) SetZoom(_zoom - 10, "Thu nhỏ bản thảo");
        else if (_zoomInRect.Contains(e.Location)) SetZoom(_zoom + 10, "Phóng to bản thảo");
        else if (_zoomFullRect.Contains(e.Location))
        {
            FullscreenClicked?.Invoke();
            Hint?.Invoke("Xem toàn màn hình bản thảo PDF (14 trang)");
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Cursor = _zoomOutRect.Contains(e.Location) || _zoomInRect.Contains(e.Location)
              || _zoomFullRect.Contains(e.Location) ? Cursors.Hand : Cursors.Default;
    }

    private void SetZoom(int value, string hint)
    {
        int clamped = Math.Clamp(value, 70, 130);
        if (clamped == _zoom) return;
        _zoom = clamped;
        Hint?.Invoke($"{hint} — {_zoom}%");
        ComputeHeight(_layoutW);
        Invalidate();
        HeightChanged?.Invoke();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        Gfx.FillRR(g, new Rectangle(0, 0, Width - 1, Height - 1), 12, Card);
        Gfx.DrawRR(g, new Rectangle(0, 0, Width - 1, Height - 1), 12, Border);

        // ----- Header + thanh zoom -----
        Icons.Draw(g, IconId.Eye, 24, 20, 17, Primary);
        Gfx.String(g, $"MINH CHỨNG TOÀN VĂN & XEM TRƯỚC BẢN THẢO PDF ({_m.TotalPages} TRANG)",
            SmallBd, Primary, new Rectangle(50, 18, Width - 280, 22), StringAlignment.Near);

        int zx = Width - 24;
        _zoomFullRect = new Rectangle(zx - 24, 16, 24, 24);
        Icons.Draw(g, IconId.Expand, _zoomFullRect.X + 4, 20, 16, TextMuted);
        zx -= 34;
        _zoomInRect = new Rectangle(zx - 24, 16, 24, 24);
        Icons.Draw(g, IconId.ZoomIn, _zoomInRect.X + 4, 20, 16, TextMuted);
        zx -= 30;
        string zoomTxt = $"{_zoom}%";
        Gfx.String(g, zoomTxt, SmallBd, Primary, new Rectangle(zx - 44, 16, 44, 24), StringAlignment.Far, StringAlignment.Center);
        zx -= 50;
        _zoomOutRect = new Rectangle(zx - 24, 16, 24, 24);
        Icons.Draw(g, IconId.ZoomOut, _zoomOutRect.X + 4, 20, 16, TextMuted);

        // ----- Canvas + trang bản thảo -----
        int canvasY = 50;
        var canvas = new Rectangle(24, canvasY, Width - 48, Height - canvasY - 16);
        Gfx.FillRR(g, canvas, 8, SurfaceAlt);

        int sheetW = Math.Min(canvas.Width - 56, 780) * _zoom / 100;
        int sheetH = 430 * _zoom / 100;
        var sheet = new Rectangle(canvas.X + (canvas.Width - sheetW) / 2, canvas.Y + 16, sheetW, sheetH);
        Gfx.FillRR(g, sheet, 4, Card);
        using (var shadow = new Pen(WithAlpha(TextPrimary, 24), 1f))
            Gfx.DrawRR(g, sheet, 4, shadow.Color);

        // Watermark xoay chéo
        TextFlow.DrawWatermark(g, "EPU ARCHIVE VERIFIED", Hero, Primary, sheet);

        // Header tạp chí 2 bên
        int pad = Math.Max(10, sheet.Width / 24);
        var headY = sheet.Y + 12;
        Gfx.String(g, _m.PreviewHeaderLeft, Micro, TextMuted, new Rectangle(sheet.X + pad, headY, sheet.Width - 2 * pad, 16), StringAlignment.Near);
        Gfx.String(g, _m.PreviewHeaderRight, Micro, TextMuted, new Rectangle(sheet.X + pad, headY, sheet.Width - 2 * pad, 16), StringAlignment.Far);

        // Tiêu đề + tác giả căn giữa
        using var img = new Bitmap(1, 1);
        using (var mg = Graphics.FromImage(img))
        {
            var titleLines = TextFlow.Wrap(mg, _m.TitleEn, SmallBd, sheet.Width - 2 * pad);
            int ty = headY + 22;
            foreach (var line in titleLines)
            {
                Gfx.String(g, line, SmallBd, Primary, new Rectangle(sheet.X + pad, ty, sheet.Width - 2 * pad, 17), StringAlignment.Center);
                ty += 17;
            }
            ty += 4;
            var authorLines = TextFlow.Wrap(mg, _m.PreviewAuthorsLine, Micro, sheet.Width - 2 * pad);
            foreach (var line in authorLines)
            {
                Gfx.String(g, line, Micro, TextSecond, new Rectangle(sheet.X + pad, ty, sheet.Width - 2 * pad, 14), StringAlignment.Center);
                ty += 14;
            }

            // ----- 2 cột nội dung -----
            ty += 8;
            int colGap = Math.Max(8, sheet.Width / 34);
            int colW = (sheet.Width - 2 * pad - colGap) / 2;
            int bodyH = sheet.Bottom - ty - 30;
            var leftCol = new Rectangle(sheet.X + pad, ty, colW, bodyH);
            var rightCol = new Rectangle(sheet.X + pad + colW + colGap, ty, colW, bodyH);

            float fs = _zoom / 100f;
            var sectFont = new Font("Segoe UI", Math.Max(7f, 9f * fs), FontStyle.Bold, GraphicsUnit.Pixel);
            var bodyFont = new Font("Georgia", Math.Max(6.5f, 8.5f * fs), FontStyle.Regular, GraphicsUnit.Pixel);
            try
            {
                int ly = leftCol.Y;
                Gfx.String(g, "I. INTRODUCTION", sectFont, Primary, new Rectangle(leftCol.X, ly, colW, 13), StringAlignment.Near);
                ly += 15;
                var introLines = TextFlow.Wrap(mg, _m.PreviewIntro, bodyFont, colW);
                foreach (var line in introLines)
                {
                    if (ly > leftCol.Bottom - 60) break;
                    Gfx.String(g, line, bodyFont, TextSecond, new Rectangle(leftCol.X, ly, colW, (int)bodyFont.Size + 6), StringAlignment.Near);
                    ly += (int)bodyFont.Size + 6;
                }

                // Hộp Fig 1 minh họa
                int figH = Math.Min(64, leftCol.Bottom - 34 - ly);
                if (figH > 34)
                {
                    var figRect = new Rectangle(leftCol.X, ly + 6, colW, figH);
                    Gfx.FillRR(g, figRect, 4, SurfaceLow);
                    Icons.Draw(g, IconId.Flask, figRect.X + figRect.Width / 2 - 10, figRect.Y + 6, 20, Primary);
                    var capLines = TextFlow.Wrap(mg, _m.PreviewFigCaption, bodyFont, colW - 10);
                    int cy = figRect.Y + 30;
                    foreach (var line in capLines)
                    {
                        if (cy > figRect.Bottom - 12) break;
                        Gfx.String(g, line, bodyFont, TextMuted, new Rectangle(figRect.X + 5, cy, colW - 10, 12), StringAlignment.Center);
                        cy += 12;
                    }
                }

                int ryy = rightCol.Y;
                Gfx.String(g, "II. REAL-TIME LAB BENCHMARK", sectFont, Primary, new Rectangle(rightCol.X, ryy, colW, 13), StringAlignment.Near);
                ryy += 15;
                var labLines = TextFlow.Wrap(mg, _m.PreviewLabNote, bodyFont, colW);
                foreach (var line in labLines)
                {
                    if (ryy > rightCol.Bottom - 12) break;
                    Gfx.String(g, line, bodyFont, TextSecond, new Rectangle(rightCol.X, ryy, colW, (int)bodyFont.Size + 6), StringAlignment.Near);
                    ryy += (int)bodyFont.Size + 6;
                }
            }
            finally { sectFont.Dispose(); bodyFont.Dispose(); }
        }

        // Footer trang bản in
        Gfx.String(g, _m.PreviewFooterLeft, Micro, TextMuted, new Rectangle(sheet.X + pad, sheet.Bottom - 24, sheet.Width - 2 * pad, 15), StringAlignment.Near);
        Gfx.String(g, $"Trang 1 / {_m.TotalPages}", MicroBold, TextSecond, new Rectangle(sheet.X + pad, sheet.Bottom - 24, sheet.Width - 2 * pad, 15), StringAlignment.Far);
    }
}

/// <summary>Thông số Metadata xuất bản chi tiết (Bibliographic Records) — 8 ô nhãn/giá trị.</summary>
public sealed class MetadataBlock : EpuPanel
{
    private IReadOnlyList<(string Label, string Value)> _rows = Array.Empty<(string, string)>();
    private int _layoutW;

    public void SetModel(PublicationDetailModel m)
    {
        _rows = m.MetadataRows;
        if (_layoutW > 0) ComputeHeight(_layoutW);
        Invalidate();
    }

    public int ComputeHeight(int width)
    {
        _layoutW = width;
        int rowCount = (_rows.Count + 1) / 2;
        Height = 16 + 24 + 12 + rowCount * 34 + 16;
        return Height;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        Gfx.FillRR(g, new Rectangle(0, 0, Width - 1, Height - 1), 12, Card);
        Gfx.DrawRR(g, new Rectangle(0, 0, Width - 1, Height - 1), 12, Border);

        Icons.Draw(g, IconId.Database, 24, 20, 17, Primary);
        Gfx.String(g, "THÔNG SỐ METADATA XUẤT BẢN CHI TIẾT (BIBLIOGRAPHIC RECORDS)",
            SmallBd, Primary, new Rectangle(50, 18, Width - 80, 22), StringAlignment.Near);

        int gap = 16;
        int colW = (Width - 48 - gap) / 2;
        int y = 52;
        for (int i = 0; i < _rows.Count; i++)
        {
            int col = i % 2, row = i / 2;
            var cell = new Rectangle(24 + col * (colW + gap), y + row * 34, colW, 28);
            Gfx.FillRR(g, cell, 4, SurfaceLow);
            Gfx.String(g, _rows[i].Label, Caption, TextMuted, new Rectangle(cell.X + 10, cell.Y, cell.Width - 20, 28), StringAlignment.Near, StringAlignment.Center);
            Gfx.String(g, _rows[i].Value, Caption, i is 0 or 7 ? Primary : TextPrimary, new Rectangle(cell.X + 10, cell.Y, cell.Width - 20, 28), StringAlignment.Far, StringAlignment.Center);
        }
    }
}

/// <summary>
/// Chỉ số Tác động Học thuật: 2 ô số lớn (trích dẫn, Altmetric), biểu đồ cột
/// tăng trưởng trích dẫn theo quý, danh sách liên kết học thuật (Crossref,
/// IEEE Xplore, Google Scholar).
/// </summary>
public sealed class ImpactBlock : EpuPanel
{
    private PublicationDetailModel _m = new();
    private int _layoutW;

    public event Action<string>? LinkClicked;

    public void SetModel(PublicationDetailModel m)
    {
        _m = m;
        if (_layoutW > 0) ComputeHeight(_layoutW);
        Invalidate();
    }

    public int ComputeHeight(int width)
    {
        _layoutW = width;
        return 16 + 24 + 10      // header
             + 96 + 12           // 2 ô số
             + 178 + 12          // biểu đồ
             + _m.Links.Count * 34 + 16;
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        int y = 50 + 96 + 12 + 178 + 8;
        foreach (var link in _m.Links)
        {
            var r = new Rectangle(24, y, Width - 48, 32);
            if (r.Contains(e.Location))
            {
                LinkClicked?.Invoke(link.Title);
                break;
            }
            y += 34;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int y = 50 + 96 + 12 + 178 + 8;
        bool over = false;
        foreach (var _ in _m.Links)
        {
            if (new Rectangle(24, y, Width - 48, 32).Contains(e.Location)) { over = true; break; }
            y += 34;
        }
        Cursor = over ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        Gfx.FillRR(g, new Rectangle(0, 0, Width - 1, Height - 1), 12, Card);
        Gfx.DrawRR(g, new Rectangle(0, 0, Width - 1, Height - 1), 12, Border);

        Icons.Draw(g, IconId.TrendUp, 24, 20, 17, Secondary);
        Gfx.String(g, "CHỈ SỐ TÁC ĐỘNG HỌC THUẬT", SmallBd, Primary, new Rectangle(50, 18, Width - 100, 22), StringAlignment.Near);
        using (var dot = new SolidBrush(BadgeQ3))
            g.FillEllipse(dot, Width - 36, 24, 7, 7); // "Live Synced"

        // ----- 2 ô số -----
        int gap = 12;
        int tileW = (Width - 48 - gap) / 2;
        PaintTile(g, new Rectangle(24, 50, tileW, 96), "TỔNG TRÍCH DẪN",
            _m.TotalCitations.ToString(), _m.CitationDelta, BadgeQ3, Primary, "Scopus & Clarivate WoS");
        PaintTile(g, new Rectangle(24 + tileW + gap, 50, tileW, 96), "ALTMETRIC SCORE",
            _m.AltmetricScore.ToString(), _m.AltmetricNote, TextMuted, Secondary, "X / LinkedIn / News");

        // ----- Biểu đồ cột theo quý -----
        var chart = new Rectangle(24, 50 + 96 + 12, Width - 48, 178);
        Gfx.FillRR(g, chart, 8, SurfaceLow);
        Gfx.String(g, "Tăng trưởng Trích dẫn", Small, TextBody, new Rectangle(chart.X + 14, chart.Y + 8, 220, 18), StringAlignment.Near);
        Gfx.String(g, $"{_m.TotalCitations} lượt", SmallBd, Primary, new Rectangle(chart.Right - 110, chart.Y + 8, 96, 18), StringAlignment.Far);

        if (_m.Quarters.Count > 0)
        {
            int maxVal = 1;
            foreach (var q in _m.Quarters) maxVal = Math.Max(maxVal, q.Value);
            int plotTop = chart.Y + 32;
            int plotBottom = chart.Bottom - 22;
            int plotH = plotBottom - plotTop;
            int barAreaW = chart.Width - 28;
            int barW = Math.Min(38, barAreaW / _m.Quarters.Count - 10);
            int x = chart.X + 14;
            foreach (var q in _m.Quarters)
            {
                int h = Math.Max(4, plotH * q.Value / maxVal);
                var barRect = new Rectangle(x + (barAreaW / _m.Quarters.Count - barW) / 2, plotBottom - h, barW, h);
                using (var bb = new SolidBrush(q.Highlight ? Secondary : WithAlpha(Primary, q.Value * 226 / maxVal)))
                    Gfx.FillRR(g, barRect, 3, bb.Color);
                Gfx.String(g, q.Value.ToString(), Micro, q.Highlight ? Secondary : TextMuted,
                    new Rectangle(barRect.X - 6, barRect.Y - 14, barRect.Width + 12, 13), StringAlignment.Center);
                Gfx.String(g, q.Label, Micro, q.Highlight ? Secondary : TextMuted,
                    new Rectangle(barRect.X - 10, plotBottom + 4, barRect.Width + 20, 13), StringAlignment.Center);
                x += barAreaW / _m.Quarters.Count;
            }
        }

        // ----- Liên kết học thuật -----
        int ly = chart.Bottom + 8;
        foreach (var link in _m.Links)
        {
            var row = new Rectangle(24, ly, Width - 48, 32);
            Gfx.FillRR(g, row, 6, SurfaceLow);
            Icons.Draw(g, link.RightBadge is not null ? IconId.CheckCircle : IconId.Link,
                row.X + 10, ly + 8, 15, link.RightBadge is not null ? BadgeQ3 : Primary);
            Gfx.String(g, link.Title, Small, Primary, new Rectangle(row.X + 34, ly, row.Width - 150, 32), StringAlignment.Near, StringAlignment.Center);
            if (link.RightBadge is { } badge)
            {
                int bw = (int)Gfx.Measure(g, badge, MicroBold).Width + 12;
                var brr = new Rectangle(row.Right - bw - 10, ly + 7, bw, 18);
                Gfx.FillRR(g, brr, 3, SurfaceAlt);
                Gfx.String(g, badge, MicroBold, BadgeQ3, brr, StringAlignment.Center);
            }
            else
            {
                Icons.Draw(g, IconId.ArrowRight, row.Right - 24, ly + 9, 14, TextMuted);
            }
            ly += 34;
        }
    }

    private static void PaintTile(Graphics g, Rectangle tile, string label, string number, string delta, Color deltaColor, Color numColor, string sub)
    {
        Gfx.FillRR(g, tile, 8, SurfaceLow);
        Gfx.String(g, label, MicroBold, TextMuted, new Rectangle(tile.X + 12, tile.Y + 10, tile.Width - 24, 13), StringAlignment.Near);
        Gfx.String(g, number, StatNum, numColor, new Rectangle(tile.X + 12, tile.Y + 24, tile.Width - 24, 34), StringAlignment.Near);
        int nw = (int)Gfx.Measure(g, number, StatNum).Width;
        Gfx.String(g, delta, MicroBold, deltaColor, new Rectangle(tile.X + 20 + nw, tile.Y + 38, tile.Width - nw - 32, 14), StringAlignment.Near);
        Gfx.String(g, sub, Micro, TextMuted, new Rectangle(tile.X + 12, tile.Bottom - 22, tile.Width - 24, 14), StringAlignment.Near);
    }
}

/// <summary>
/// Quy đổi Định mức &amp; Khen thưởng EPU: giờ chuẩn NCKH, mức thưởng Q1,
/// điểm thi đua MCDA + banner trạng thái giải ngân tài chính (FR-WORK-01..04).
/// </summary>
public sealed class GovernanceBlock : EpuPanel
{
    private PublicationDetailModel _m = new();
    private int _layoutW;

    public void SetModel(PublicationDetailModel m)
    {
        _m = m;
        if (_layoutW > 0) ComputeHeight(_layoutW);
        Invalidate();
    }

    public int ComputeHeight(int width)
    {
        _layoutW = width;
        using var img = new Bitmap(1, 1);
        using var g = Graphics.FromImage(img);
        int bannerTextH = TextFlow.Wrap(g, _m.DisbursementText, Caption, width - 120).Count * 16;
        return 16 + 24 + 10
             + 3 * 62 + 2 * 10
             + 16 + bannerTextH + 20 + 16;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        Gfx.FillRR(g, new Rectangle(0, 0, Width - 1, Height - 1), 12, Card);
        Gfx.DrawRR(g, new Rectangle(0, 0, Width - 1, Height - 1), 12, Border);

        Icons.Draw(g, IconId.Award, 24, 20, 17, Secondary);
        Gfx.String(g, "QUY ĐỔI ĐỊNH MỨC & KHEN THƯỞNG EPU", SmallBd, Primary,
            new Rectangle(50, 18, Width - 200, 22), StringAlignment.Near);
        Gfx.String(g, _m.GovDecision, MicroBold, Secondary, new Rectangle(Width - 150, 20, 126, 18), StringAlignment.Far);

        int y = 50;
        y = PaintMetricRow(g, y, "Giờ chuẩn NCKH ghi nhận:", _m.GovHoursNote, _m.GovHours, _m.GovHoursBadge, Primary, BadgeQ3);
        y = PaintMetricRow(g, y, "Mức thưởng công bố ISI/Scopus:", _m.GovRewardNote, _m.GovReward, _m.GovRewardBadge, Secondary, Secondary);
        y = PaintMetricRow(g, y, "Điểm thi đua thuật toán MCDA:", _m.GovMcdaNote, _m.GovMcda, _m.GovMcdaBadge, Primary, Primary);

        // ----- Banner giải ngân -----
        y += 6;
        var img2 = new Bitmap(1, 1);
        using (var mg = Graphics.FromImage(img2))
        {
            var lines = TextFlow.Wrap(mg, _m.DisbursementText, Caption, Width - 122);
            int bannerH = Math.Max(52, 18 + lines.Count * 16 + 14);
            var banner = new Rectangle(24, y, Width - 48, bannerH);
            Gfx.FillRR(g, banner, 6, WithAlpha(BadgeQ3, 26));
            Icons.Draw(g, IconId.Wallet, banner.X + 12, banner.Y + bannerH / 2 - 10, 20, BadgeQ3);
            Gfx.String(g, _m.DisbursementTitle, MicroBold, BadgeQ3, new Rectangle(banner.X + 42, banner.Y + 9, banner.Width - 56, 14), StringAlignment.Near);
            int ty = banner.Y + 25;
            foreach (var line in lines)
            {
                Gfx.String(g, line, Caption, TextSecond, new Rectangle(banner.X + 42, ty, banner.Width - 56, 16), StringAlignment.Near);
                ty += 16;
            }
        }
        img2.Dispose();
    }

    private int PaintMetricRow(Graphics g, int y, string title, string sub, string number, string badge, Color numColor, Color badgeColor)
    {
        var row = new Rectangle(24, y, Width - 48, 62);
        Gfx.FillRR(g, row, 8, SurfaceLow);
        Gfx.String(g, title, Small, TextBody, new Rectangle(row.X + 14, row.Y + 10, row.Width / 2, 16), StringAlignment.Near);
        Gfx.String(g, sub, Micro, TextMuted, new Rectangle(row.X + 14, row.Y + 29, row.Width / 2, 14), StringAlignment.Near);

        int nw = (int)Gfx.Measure(g, number, Title).Width;
        Gfx.String(g, number, Title, numColor, new Rectangle(row.Right - 14 - nw, row.Y + 8, nw + 6, 26), StringAlignment.Near);
        int bw = (int)Gfx.Measure(g, badge, MicroBold).Width + 12;
        var br = new Rectangle(row.Right - 14 - Math.Max(bw, nw), row.Y + 37, Math.Max(bw + 4, 60), 16);
        Gfx.String(g, badge, MicroBold, badgeColor, new Rectangle(row.Right - 14 - 240, row.Y + 37, 240, 16), StringAlignment.Far);
        _ = br;
        return y + 72;
    }
}

/// <summary>
/// Mạng lưới Viện - Trường - Doanh nghiệp: đồ thị node trục EPU Lab +
/// 3 node vệ tinh (Viện quốc tế / Doanh nghiệp điện lực / Lab HIL) nối nét đứt.
/// </summary>
public sealed class NetworkBlock : EpuPanel
{
    private PublicationDetailModel _m = new();
    private int _layoutW;

    public void SetModel(PublicationDetailModel m)
    {
        _m = m;
        if (_layoutW > 0) ComputeHeight(_layoutW);
        Invalidate();
    }

    public int ComputeHeight(int width)
    {
        _layoutW = width;
        return 16 + 24 + 10 + 176 + 10 + 18 + 16;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        Gfx.FillRR(g, new Rectangle(0, 0, Width - 1, Height - 1), 12, Card);
        Gfx.DrawRR(g, new Rectangle(0, 0, Width - 1, Height - 1), 12, Border);

        Icons.Draw(g, IconId.Globe, 24, 20, 17, Primary);
        Gfx.String(g, "MẠNG LƯỚI VIỆN - TRƯỜNG - DOANH NGHIỆP", SmallBd, Primary,
            new Rectangle(50, 18, Width - 220, 22), StringAlignment.Near);
        Gfx.String(g, _m.NetworkSideNote, Caption, TextMuted, new Rectangle(Width - 200, 20, 176, 18), StringAlignment.Far);

        var canvas = new Rectangle(24, 50, Width - 48, 176);
        Gfx.FillRR(g, canvas, 8, SurfaceLow);

        var center = new Point(canvas.X + canvas.Width / 2, canvas.Y + canvas.Height / 2 - 6);

        // Nét đứt nối tâm → vệ tinh
        using (var dashPen = new Pen(WithAlpha(TextMuted, 140), 1.4f) { DashStyle = DashStyle.Dash })
        {
            foreach (var node in _m.Network)
            {
                var p = SpotPoint(node.Spot, canvas);
                g.DrawLine(dashPen, center, p);
            }
        }

        // Node vệ tinh
        foreach (var node in _m.Network)
        {
            var p = SpotPoint(node.Spot, canvas);
            var circle = new Rectangle(p.X - 18, p.Y - 18, 36, 36);
            Gfx.FillRR(g, circle, 18, Card);
            Gfx.DrawRR(g, circle, 18, Border);
            Gfx.String(g, node.Code, MicroBold, node.Spot == NodeSpot.TopRight ? Secondary : Primary,
                new Rectangle(circle.X, circle.Y - 1, 36, 36), StringAlignment.Center, StringAlignment.Center);
            Gfx.String(g, node.Label, Micro, TextSecond,
                new Rectangle(p.X - 70, p.Y + 20, 140, 13), StringAlignment.Center);
        }

        // Node trung tâm EPU LAB
        var hub = new Rectangle(center.X - 26, center.Y - 26, 52, 52);
        Gfx.FillRR(g, hub, 26, Primary);
        Gfx.String(g, _m.NetworkHubCode, MicroBold, Color.White, new Rectangle(hub.X, hub.Y + 8, 52, 18), StringAlignment.Center);
        Gfx.String(g, "HUB", MicroBold, WithAlpha(Color.White, 190), new Rectangle(hub.X, hub.Y + 26, 52, 14), StringAlignment.Center);
        Gfx.String(g, _m.NetworkHubLabel, MicroBold, Primary,
            new Rectangle(center.X - 90, center.Y + 30, 180, 14), StringAlignment.Center);

        Gfx.String(g, _m.NetworkFooter, Micro, TextMuted,
            new Rectangle(24, canvas.Bottom + 8, Width - 48, 16), StringAlignment.Center);
    }

    private static Point SpotPoint(NodeSpot spot, Rectangle canvas) => spot switch
    {
        NodeSpot.TopLeft => new Point(canvas.X + 52, canvas.Y + 38),
        NodeSpot.TopRight => new Point(canvas.Right - 52, canvas.Y + 38),
        _ => new Point(canvas.X + canvas.Width / 2, canvas.Bottom - 34)
    };
}

/// <summary>
/// Thanh trích dẫn nhanh nổi (sticky ribbon đáy màn hình): APA 7th / IEEE /
/// MLA 9 / BibTeX / RIS + bộ dữ liệu HIL, lưu danh mục, tải toàn văn PDF.
/// </summary>
public sealed class CitationExportBar : EpuPanel
{
    public event Action<string>? CitationCopy;      // tham số: tên chuẩn (APA 7th...)
    public event Action<string>? Hint;
    public event Action? DatasetClicked, StarClicked, PdfClicked;

    private readonly FlatButton _apa = MakeChip("APA 7th", false);
    private readonly FlatButton _ieee = MakeChip("IEEE", true);
    private readonly FlatButton _mla = MakeChip("MLA 9", false);
    private readonly FlatButton _bib = MakeChip("BibTeX", false);
    private readonly FlatButton _ris = MakeChip("RIS / EndNote", false);
    private readonly FlatButton _dataset = new() { Text = "Bộ dữ liệu HIL (.csv - 14.2 MB)", Icon = IconId.Doc, TextFont = SmallBd, Fill = SurfaceAlt, TextColor = Primary, Size = new Size(232, 30), Radius = 4 };
    private readonly FlatButton _star = new() { Text = "Lưu danh mục quan tâm", Icon = IconId.Star, TextFont = SmallBd, Fill = SurfaceAlt, TextColor = TextBody, Size = new Size(196, 30), Radius = 4 };
    private readonly FlatButton _pdf = new() { Text = "Tải toàn văn PDF (1.8 MB)", Icon = IconId.Download, TextFont = SmallBd, Fill = Secondary, TextColor = Color.White, Size = new Size(202, 30), Radius = 4 };

    public CitationExportBar()
    {
        BackColor = Card;
        Height = 58;
        _apa.Clicked += (_, _) => CitationCopy?.Invoke("APA 7th");
        _ieee.Clicked += (_, _) => CitationCopy?.Invoke("IEEE");
        _mla.Clicked += (_, _) => CitationCopy?.Invoke("MLA 9");
        _bib.Clicked += (_, _) => CitationCopy?.Invoke("BibTeX");
        _ris.Clicked += (_, _) => CitationCopy?.Invoke("RIS / EndNote");
        _dataset.Clicked += (_, _) => { DatasetClicked?.Invoke(); Hint?.Invoke("Tải bộ dữ liệu thực nghiệm HIL (.csv) — FR-DATA-02"); };
        _star.Clicked += (_, _) => { StarClicked?.Invoke(); Hint?.Invoke("Đã lưu ấn phẩm vào danh mục quan tâm của bạn"); };
        _pdf.Clicked += (_, _) => PdfClicked?.Invoke();
        Controls.AddRange(new Control[] { _apa, _ieee, _mla, _bib, _ris, _dataset, _star, _pdf });
    }

    private static FlatButton MakeChip(string text, bool active) => new()
    {
        Text = text,
        TextFont = MicroBold,
        Fill = active ? Primary : SurfaceAlt,
        TextColor = active ? Color.White : Primary,
        Size = new Size(28 + text.Length * 6, 26),
        Radius = 4
    };

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        int cy = (Height - 30) / 2;
        int right = Width - 20;
        _pdf.Location = new Point(right - _pdf.Width, cy); right -= _pdf.Width + 8;
        _star.Location = new Point(right - _star.Width, cy); right -= _star.Width + 8;
        _dataset.Location = new Point(right - _dataset.Width, cy); right -= _dataset.Width + 16;

        _apa.Location = new Point(178, (Height - 26) / 2);
        _ieee.Location = new Point(_apa.Right + 8, _apa.Top);
        _mla.Location = new Point(_ieee.Right + 8, _apa.Top);
        _bib.Location = new Point(_mla.Right + 8, _apa.Top);
        _ris.Location = new Point(_bib.Right + 8, _apa.Top);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        Gfx.FillRR(g, new Rectangle(0, 0, Width - 1, Height - 1), 12, Card);
        using (var topLine = new Pen(Border))
            g.DrawLine(topLine, 0, 0, Width, 0);

        Icons.Draw(g, IconId.Quote, 18, Height / 2 - 8, 16, Primary);
        Gfx.String(g, "TRÍCH DẪN NHANH:", MicroBold, TextMuted, new Rectangle(42, Height / 2 - 10, 130, 20), StringAlignment.Near, StringAlignment.Center);
    }
}

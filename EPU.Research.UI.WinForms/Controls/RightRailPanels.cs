using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Data;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Panel Bảng Vinh Danh NCKH 2025-2026: danh sách 4 cá nhân theo điểm MCDA
/// (FR-RANK-01: xếp hạng competition ranking; FR-RANK-02: trọng số 5 tiêu chí).
/// </summary>
public class RankingPanel : EpuPanel
{
    public event Action<string>? Hint;
    public event Action? ViewLeaderboardClicked;

    public RankingPanel()
    {
        Height = 348;
        BackColor = Color.White;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var foot = new Rectangle(16, Height - 46, Width - 32, 32);
        Cursor = foot.Contains(e.Location) ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        // Vùng footer link "Xem Bảng xếp hạng MCDA toàn trường →"
        var foot = new Rectangle(16, Height - 46, Width - 32, 32);
        if (foot.Contains(e.Location))
        {
            ViewLeaderboardClicked?.Invoke();
            Hint?.Invoke("Mở Bảng xếp hạng MCDA toàn trường — FR-RANK-01 (competition ranking)");
        }
    }

    private static readonly Color[] MedalColors = { Gold, FromHex("#94A3B8"), FromHex("#B97A3F"), BorderStrong };

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.White);
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        Gfx.DrawRR(g, r, RadiusCard, Border);

        // Header: cúp vàng nền tint + tiêu đề + chip "MCDA Top"
        var hb = new Rectangle(16, 16, 34, 34);
        Gfx.FillRR(g, hb, 8, GoldTint);
        Icons.Draw(g, IconId.Trophy, hb.X + 8, hb.Y + 8, 18, Warning);
        Gfx.String(g, "Bảng Vinh Danh NCKH 2025-2026", Title, TextPrimary, new Rectangle(60, 14, Width - 180, 24), StringAlignment.Near);

        int chipW = (int)Gfx.Measure(g, "MCDA Top", MicroBold).Width + 18;
        var chip = new Rectangle(Width - chipW - 16, 17, chipW, 21);
        Gfx.FillRR(g, chip, 4, Color.White);
        Gfx.DrawRR(g, chip, 4, Secondary);
        Gfx.String(g, "MCDA Top", MicroBold, Secondary, chip, StringAlignment.Center);

        Gfx.String(g, "Xếp hạng dựa trên chỉ số chuẩn quốc tế trên Scopus, trích dẫn và giải thưởng khoa học.",
            Caption, TextMuted, new Rectangle(16, 52, Width - 32, 34), StringAlignment.Near);

        // 4 dòng xếp hạng
        int y = 92;
        foreach (var p in DemoHomeData.Ranking)
        {
            // Huy chương tròn số thứ tự
            var mc = new Rectangle(16, y + 4, 24, 24);
            using (var mb = new SolidBrush(MedalColors[Math.Min(p.Rank - 1, 3)]))
                g.FillEllipse(mb, mc);
            Gfx.String(g, p.Rank.ToString(), MicroBold, Color.White, mc, StringAlignment.Center);

            // Tên + đơn vị + số bài
            Gfx.String(g, p.Name, SmallBd, TextPrimary, new Rectangle(52, y - 2, Width - 170, 18), StringAlignment.Near);
            Gfx.String(g, $"{p.Unit} · {p.Papers} bài Scopus", Micro, TextMuted, new Rectangle(52, y + 15, Width - 170, 16), StringAlignment.Near);

            // Điểm MCDA bên phải
            Gfx.String(g, p.Score.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                Title, Secondary, new Rectangle(Width - 108, y - 3, 84, 22), StringAlignment.Far);
            Gfx.String(g, "điểm MCDA", Micro, TextMuted, new Rectangle(Width - 108, y + 18, 84, 14), StringAlignment.Far);

            // Đường kẻ phân cách
            if (p.Rank < DemoHomeData.Ranking.Length)
                using (var pen = new Pen(Border)) g.DrawLine(pen, 16, y + 42, Width - 16, y + 42);
            y += 52;
        }

        // Nút "Xem Bảng xếp hạng MCDA toàn trường →"
        var foot = new Rectangle(16, Height - 46, Width - 32, 32);
        Gfx.FillRR(g, foot, 6, InfoTint);
        var linkText = DemoHomeData.RankingFooter;
        int lw = (int)Gfx.Measure(g, linkText, SmallBd).Width + 18;
        Gfx.String(g, linkText, SmallBd, Info, new Rectangle(foot.X, foot.Y, foot.Width - 22, foot.Height), StringAlignment.Center);
        Icons.Draw(g, IconId.ArrowRight, foot.Right - 22, foot.Y + 9, 14, Info);
        _ = lw;
    }
}

/// <summary>
/// Panel "CSDL Khoa học Mở &amp; Liên kết": lưới 2x2 tile truy cập nhanh
/// (FR-INT-01: tích hợp Crossref; FR-INT-02: OpenAlex; FR-INT-03/04: đồng bộ &amp; dự phòng).
/// </summary>
public class DataLinksPanel : EpuPanel
{
    public event Action<string>? Hint;
    public event Action<string>? LinkClicked;
    private static readonly string[] Urls =
    {
        "https://www.crossref.org", "https://openalex.org", "https://ieeexplore.ieee.org", "https://scholar.google.com"
    };

    public DataLinksPanel()
    {
        Height = 208;
        BackColor = Color.White;
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        // Hit-test lưới 2x2 tile → gợi ý liên kết tương ứng (FR-INT-01..04)
        int gx = 16, gy = 94;
        int tw = (Width - 32 - 10) / 2, th = 42;
        for (int i = 0; i < DemoHomeData.Links.Length; i++)
        {
            var tr = new Rectangle(gx + (i % 2) * (tw + 10), gy + (i / 2) * (th + 10), tw, th);
            if (tr.Contains(e.Location))
            {
                var l = DemoHomeData.Links[i];
                Hint?.Invoke($"Đang mở {l.Name}...");
                LinkClicked?.Invoke(Urls[Math.Min(i, Urls.Length - 1)]);
                return;
            }
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.White);
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        Gfx.DrawRR(g, r, RadiusCard, Border);

        var hb = new Rectangle(16, 16, 34, 34);
        Gfx.FillRR(g, hb, 8, InfoTint);
        Icons.Draw(g, IconId.Globe, hb.X + 8, hb.Y + 8, 18, Info);
        Gfx.String(g, "CSDL Khoa học Mở & Liên kết", Title, TextPrimary, new Rectangle(60, 14, Width - 76, 24), StringAlignment.Near);
        Gfx.String(g, "Truy cập nhanh kho hồ sơ, truy vấn và cơ sở dữ liệu học thuật toàn cầu được tích hợp bởi EPU Hub.",
            Caption, TextMuted, new Rectangle(16, 52, Width - 32, 34), StringAlignment.Near);

        // Lưới 2x2
        int gx = 16, gy = 94;
        int tw = (Width - 32 - 10) / 2, th = 42;
        for (int i = 0; i < DemoHomeData.Links.Length; i++)
        {
            var l = DemoHomeData.Links[i];
            var tr = new Rectangle(gx + (i % 2) * (tw + 10), gy + (i / 2) * (th + 10), tw, th);
            Gfx.FillRR(g, tr, 8, Surface);
            Gfx.DrawRR(g, tr, 8, Border);

            var mono = new Rectangle(tr.X + 8, tr.Y + 8, 26, 26);
            Gfx.FillRR(g, mono, 6, l.Accent);
            Gfx.String(g, l.Monogram, MicroBold, Color.White, mono, StringAlignment.Center);

            Gfx.String(g, l.Name, SmallBd, TextPrimary, new Rectangle(tr.X + 42, tr.Y + 5, tw - 48, 16), StringAlignment.Near);
            Gfx.String(g, l.Subtitle, Micro, TextMuted, new Rectangle(tr.X + 42, tr.Y + 22, tw - 48, 14), StringAlignment.Near);
        }
    }
}

/// <summary>Panel "Thông báo Quản lý NCKH" — hạn nộp đề tài, hạn hội nghị (2 thông báo demo).</summary>
public class NoticePanel : EpuPanel
{
    public event Action? ViewAllClicked;

    public NoticePanel()
    {
        Height = 268;
        BackColor = Color.White;
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Y > Height - 40)
            ViewAllClicked?.Invoke();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.White);
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        Gfx.DrawRR(g, r, RadiusCard, Border);

        var hb = new Rectangle(16, 16, 34, 34);
        Gfx.FillRR(g, hb, 8, ErrorCont);
        Icons.Draw(g, IconId.Bell, hb.X + 8, hb.Y + 8, 18, Error);
        Gfx.String(g, "Thông báo Quản lý NCKH", Title, TextPrimary, new Rectangle(60, 14, Width - 90, 24), StringAlignment.Near);
        // chấm đỏ "có thông báo mới"
        using (var rb = new SolidBrush(Secondary)) g.FillEllipse(rb, Width - 34, 22, 10, 10);

        int y = 66;
        foreach (var n in DemoHomeData.Notices)
        {
            var ic = new Rectangle(16, y + 2, 30, 30);
            Gfx.FillRR(g, ic, 15, n.IconTint);
            Icons.Draw(g, n.Icon, ic.X + 8, ic.Y + 8, 15, n.IconColor);

            Gfx.String(g, n.Title, SmallBd, TextPrimary, new Rectangle(56, y, Width - 190, 18), StringAlignment.Near);
            // tag trạng thái góc phải
            int tw = (int)Gfx.Measure(g, n.Tag, MicroBold).Width + 16;
            var tag = new Rectangle(Width - tw - 16, y - 1, tw, 19);
            Gfx.FillRR(g, tag, 4, n.TagBack);
            Gfx.String(g, n.Tag, MicroBold, n.TagFore, tag, StringAlignment.Center);

            // nội dung 2 dòng
            var bodyBox = new Rectangle(56, y + 20, Width - 74, 34);
            using (var b = new SolidBrush(TextMuted))
            using (var fmt = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.LineLimit })
                g.DrawString(n.Body, Micro, b, bodyBox, fmt);

            y += 64;
        }

        // footer link
        var foot = new Rectangle(16, Height - 40, Width - 32, 26);
        Gfx.FillRR(g, foot, 6, SurfaceAlt);
        Gfx.String(g, DemoHomeData.NoticeFooter, SmallBd, Info, foot, StringAlignment.Center);
    }
}

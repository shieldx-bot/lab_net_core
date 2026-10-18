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
/// Dải lệnh phía trên Màn hình 4 (screen_04 — Command Ribbon):
/// breadcrumb 4 cấp + badge FR-PUB-05/06 + mã hồ sơ + pill đồng bộ Crossref,
/// bên phải là nhóm nút hành động nhanh (Quay lại / Chia sẻ / Sao chép DOI /
/// Chỉnh sửa / Xuất PDF). Nghiệp vụ: FR-PUB-05, FR-PUB-06.
/// </summary>
public sealed class CommandRibbon : EpuPanel
{
    public event Action? BackRequested, ShareClicked, CopyDoiClicked, EditClicked, ExportPdfClicked;
    public event Action<string>? Hint;

    public string ProfileCode { get; set; } = "PUB-2026-0412";
    public string FeatureBadge1 { get; set; } = "FR-PUB-05";
    public string FeatureBadge2 { get; set; } = "FR-PUB-06";
    public string CrossrefStatus { get; set; } = "Đồng bộ Crossref: 100% Khớp dữ liệu";

    private readonly FlatButton _back = new() { Text = "Quay lại (Esc)", Icon = IconId.ChevronLeft, TextFont = SmallBd, Fill = SurfaceAlt, BorderColor = null, TextColor = Primary, Size = new Size(128, 30), Radius = 4 };
    private readonly FlatButton _share = new() { Text = "Chia sẻ", Icon = IconId.Share, TextFont = SmallBd, Fill = SurfaceAlt, TextColor = TextSecond, Size = new Size(96, 30), Radius = 4 };
    private readonly FlatButton _doi = new() { Text = "Sao chép DOI", Icon = IconId.Copy, TextFont = SmallBd, Fill = SurfaceAlt, TextColor = TextSecond, Size = new Size(128, 30), Radius = 4 };
    private readonly FlatButton _edit = new() { Text = "Chỉnh sửa bài (Tác giả/Admin)", Icon = IconId.Pencil, TextFont = SmallBd, Fill = Primary, TextColor = Color.White, Size = new Size(224, 30), Radius = 4 };
    private readonly FlatButton _pdf = new() { Text = "Xuất bản tóm tắt PDF", Icon = IconId.FilePdf, TextFont = SmallBd, Fill = Secondary, TextColor = Color.White, Size = new Size(186, 30), Radius = 4 };

    public CommandRibbon()
    {
        BackColor = Card;
        _back.Clicked += (_, _) => { BackRequested?.Invoke(); Hint?.Invoke("Quay lại danh sách tra cứu (phím Esc)"); };
        _share.Clicked += (_, _) => { ShareClicked?.Invoke(); Hint?.Invoke("Sao chép liên kết chia sẻ hồ sơ ấn phẩm"); };
        _doi.Clicked += (_, _) => CopyDoiClicked?.Invoke();
        _edit.Clicked += (_, _) => { EditClicked?.Invoke(); Hint?.Invoke("Mở trình soạn thảo Smart DOI — quyền Tác giả/Admin (FR-PUB-06)"); };
        _pdf.Clicked += (_, _) => ExportPdfClicked?.Invoke();
        Controls.AddRange(new Control[] { _back, _share, _doi, _edit, _pdf });
        Height = NeededHeight(1600);
    }

    /// <summary>Chiều cao cần thiết theo bề rộng: hẹp thì nút rơi xuống hàng dưới.</summary>
    public int NeededHeight(int width) => width < 1180 ? 148 : 100;

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        int right = Width - 24;
        int y1 = Height == NeededHeight(Width) && Height > 100 ? 18 : 14;
        // Hàng 1: PDF, Edit (các nút đậm, ưu tiên trước)
        _pdf.Location = new Point(right - _pdf.Width, y1); right -= _pdf.Width + 8;
        _edit.Location = new Point(right - _edit.Width, y1); right -= _edit.Width + 8;
        _doi.Location = new Point(right - _doi.Width, y1); right -= _doi.Width + 8;
        _share.Location = new Point(right - _share.Width, y1); right -= _share.Width + 8;
        _back.Location = new Point(right - _back.Width, y1);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        // ----- Hàng 1: breadcrumb 4 cấp -----
        int x = 24;
        var bcRect = new Rectangle(x, 14, Math.Max(200, Width - 800), 22);
        Gfx.String(g, "EPU Research Hub", Small, Primary, bcRect, StringAlignment.Near);
        x += (int)Gfx.Measure(g, "EPU Research Hub", Small).Width + 6;
        Icons.Draw(g, IconId.ChevronRight, x, 17, 12, BorderStrong); x += 18;
        Gfx.String(g, "Khám phá & Tra cứu", Small, TextMuted, new Rectangle(x, 14, 150, 22), StringAlignment.Near);
        x += (int)Gfx.Measure(g, "Khám phá & Tra cứu", Small).Width + 6;
        Icons.Draw(g, IconId.ChevronRight, x, 17, 12, BorderStrong); x += 18;
        Gfx.String(g, "Tra cứu NCKH chuyên sâu", Small, TextMuted, new Rectangle(x, 14, 190, 22), StringAlignment.Near);
        x += (int)Gfx.Measure(g, "Tra cứu NCKH chuyên sâu", Small).Width + 6;
        Icons.Draw(g, IconId.ChevronRight, x, 17, 12, BorderStrong); x += 18;
        var lastW = Math.Max(40, Width - x - 24);
        Gfx.String(g, ProfileCode, SmallBd, Primary, new Rectangle(x, 14, lastW, 22), StringAlignment.Near);

        // ----- Hàng 2: badge FR + mã hồ sơ + trạng thái Crossref -----
        int y = 52;
        x = 24;
        var b1 = new Rectangle(x, y, (int)Gfx.Measure(g, FeatureBadge1, MicroBold).Width + 16, 19);
        Gfx.FillRR(g, b1, 3, Primary);
        Gfx.String(g, FeatureBadge1, MicroBold, Color.White, b1, StringAlignment.Center);
        x = b1.Right + 8;

        var b2 = new Rectangle(x, y, (int)Gfx.Measure(g, FeatureBadge2, MicroBold).Width + 16, 19);
        Gfx.FillRR(g, b2, 3, SurfaceAlt);
        Gfx.String(g, FeatureBadge2, MicroBold, TextSecond, b2, StringAlignment.Center);
        x = b2.Right + 10;

        string dossLabel = "Mã hồ sơ thẩm định: ";
        Gfx.String(g, dossLabel, Small, TextMuted, new Rectangle(x, y, 130, 20), StringAlignment.Near);
        x += (int)Gfx.Measure(g, dossLabel, Small).Width;
        Gfx.String(g, ProfileCode, SmallBd, TextPrimary, new Rectangle(x, y, 130, 20), StringAlignment.Near);
        x += (int)Gfx.Measure(g, ProfileCode, SmallBd).Width + 10;

        Gfx.String(g, "|", Small, BorderStrong, new Rectangle(x, y, 10, 20), StringAlignment.Center);
        x += 16;

        // Pill xanh: chấm tròn + chữ đồng bộ Crossref
        string pill = CrossrefStatus;
        int pw = (int)Gfx.Measure(g, pill, MicroBold).Width + 30;
        var pr = new Rectangle(x, y, Math.Min(pw, Math.Max(60, Width - x - 24)), 19);
        Gfx.FillRR(g, pr, 3, SurfaceLow);
        using (var dot = new SolidBrush(BadgeQ3))
            g.FillEllipse(dot, pr.X + 8, pr.Y + 7, 5, 5);
        Gfx.String(g, pill, MicroBold, BadgeQ3, new Rectangle(pr.X + 17, y, pr.Width - 20, 20), StringAlignment.Near);
    }
}

/// <summary>
/// Khối Hero của hồ sơ: dải 5 badge nền tảng (Q1, ISI/Scopus, IF/SJR/CiteScore,
/// trạng thái xuất bản, thẩm định 2 cấp) + tiêu đề song ngữ + dòng tạp chí/DOI.
/// </summary>
public sealed class HeroMetaBlock : EpuPanel
{
    private PublicationDetailModel _m = new() { TitleEn = "—" };
    private readonly List<string> _enLines = new();
    private readonly List<string> _viLines = new();
    private int _layoutW;

    public void SetModel(PublicationDetailModel m)
    {
        _m = m;
        if (_layoutW > 0) ComputeHeight(_layoutW);
        Invalidate();
    }

    /// <summary>Tính chiều cao khối theo bề rộng (wrap tiêu đề 2 ngôn ngữ).</summary>
    public int ComputeHeight(int width)
    {
        _layoutW = width;
        int inner = width - 48;
        using var img = new Bitmap(1, 1);
        using var g = Graphics.FromImage(img);
        _enLines.Clear(); _viLines.Clear();
        _enLines.AddRange(TextFlow.Wrap(g, _m.TitleEn, H2, inner));
        if (!string.IsNullOrWhiteSpace(_m.TitleVi))
            _viLines.AddRange(TextFlow.Wrap(g, _m.TitleVi, Title, inner));

        int h = 18                       // pad trên
              + 26 + 12                  // dải badge
              + _enLines.Count * 30      // tiêu đề EN
              + 6 + _viLines.Count * 24  // tiêu đề VI
              + 12 + 24 + 16;            // dòng tạp chí + pad dưới
        Height = h;
        return h;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        Gfx.FillRR(g, new Rectangle(0, 0, Width - 1, Height - 1), 12, Card);
        Gfx.DrawRR(g, new Rectangle(0, 0, Width - 1, Height - 1), 12, Border);

        // ----- Dải badge -----
        int x = 24, y = 18;
        x = DrawChip(g, x, y, "◆ " + _m.QuartileBadge, BadgeQ1, Color.White);
        x = DrawChip(g, x + 8, y, "✓ " + _m.IndexedBadge, Primary, Color.White);
        x = DrawChip(g, x + 8, y, _m.MetricsBadge, SurfaceAlt, Primary);
        x = DrawChip(g, x + 8, y, "✓ " + _m.PublishedBadge, BadgeQ3, Color.White);
        DrawChip(g, x + 8, y, "✓ " + _m.ReviewedBadge, SurfaceLow, TextBody);

        // ----- Tiêu đề song ngữ -----
        int ty = 18 + 26 + 12;
        foreach (var line in _enLines)
        {
            Gfx.String(g, line, H2, Primary, new Rectangle(24, ty, Width - 48, 30), StringAlignment.Near);
            ty += 30;
        }
        ty += 6;
        foreach (var line in _viLines)
        {
            Gfx.String(g, line, Title, Secondary, new Rectangle(24, ty, Width - 48, 24), StringAlignment.Near);
            ty += 24;
        }

        // ----- Dòng tạp chí -----
        ty += 12;
        int x2 = 24;
        Icons.Draw(g, IconId.Book, x2, ty + 3, 15, Primary); x2 += 21;
        Gfx.String(g, _m.Venue, SmallBd, Primary, new Rectangle(x2, ty, Width - x2 - 24, 22), StringAlignment.Near);
        x2 += (int)Gfx.Measure(g, _m.Venue, SmallBd).Width + 10;
        Gfx.String(g, "•", Small, TextMuted, new Rectangle(x2, ty, 12, 22), StringAlignment.Center); x2 += 16;
        Gfx.String(g, _m.Publisher, Small, TextSecond, new Rectangle(x2, ty, Math.Max(80, Width - x2 - 24), 22), StringAlignment.Near);
        x2 += (int)Gfx.Measure(g, _m.Publisher, Small).Width + 10;
        if (!string.IsNullOrWhiteSpace(_m.Doi) && x2 < Width - 260)
        {
            Gfx.String(g, "•", Small, TextMuted, new Rectangle(x2, ty, 12, 22), StringAlignment.Center); x2 += 16;
            string doi = $"DOI: {_m.Doi}";
            Gfx.String(g, doi, SmallBd, Primary, new Rectangle(x2, ty, Math.Max(80, Width - x2 - 24), 22), StringAlignment.Near);
            x2 += (int)Gfx.Measure(g, doi, SmallBd).Width + 10;
        }
        if (_m.OpenAccess && x2 < Width - 170)
        {
            string oa = "OPEN ACCESS CC-BY 4.0";
            var pr = new Rectangle(x2, ty, (int)Gfx.Measure(g, oa, MicroBold).Width + 14, 18);
            Gfx.FillRR(g, pr, 3, WithAlpha(BadgeQ3, 26));
            Gfx.String(g, oa, MicroBold, BadgeQ3, pr, StringAlignment.Center);
        }
    }

    /// <summary>Vẽ 1 chip badge, trả về mép phải để xếp tiếp.</summary>
    private static int DrawChip(Graphics g, int x, int y, string text, Color fill, Color fore)
    {
        var r = new Rectangle(x, y, (int)Gfx.Measure(g, text, MicroBold).Width + 18, 24);
        Gfx.FillRR(g, r, 4, fill);
        Gfx.String(g, text, MicroBold, fore, r, StringAlignment.Center);
        return r.Right;
    }
}

/// <summary>
/// Hội đồng Tác giả &amp; Phân định Đóng góp Học thuật (CRediT Taxonomy):
/// 4 thẻ tác giả bento (badge tỷ lệ, ORCID/Scopus, vai trò CRediT) +
/// bảng phân bổ vai trò &amp; quyền lợi giờ chuẩn EPU.
/// </summary>
public sealed class AuthorshipBlock : EpuPanel
{
    private IReadOnlyList<DetailAuthor> _authors = Array.Empty<DetailAuthor>();
    private IReadOnlyList<CreditRow> _matrix = Array.Empty<CreditRow>();
    private string _summary = "";
    private int _layoutW;

    public void SetModel(PublicationDetailModel m)
    {
        _authors = m.Authors;
        _matrix = m.CreditMatrix;
        _summary = m.CreditSummary;
        if (_layoutW > 0) ComputeHeight(_layoutW);
        Invalidate();
    }

    private bool FourAcross => Width >= 1120;

    /// <summary>Chiều cao: header + 1 hoặc 2 hàng thẻ tác giả + bảng CRediT.</summary>
    public int ComputeHeight(int width)
    {
        _layoutW = width;
        int rows = FourAcross ? 1 : 2;
        return 16 + 24 + 12                 // header
             + rows * 216 + (rows - 1) * 12 // thẻ tác giả
             + 16                           // khoảng bảng
             + 30 + 30 + Math.Max(1, _matrix.Count) * 30 + 12 + 16; // bảng CRediT + pad
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        Gfx.FillRR(g, new Rectangle(0, 0, Width - 1, Height - 1), 12, Card);
        Gfx.DrawRR(g, new Rectangle(0, 0, Width - 1, Height - 1), 12, Border);

        // ----- Header -----
        Icons.Draw(g, IconId.Group, 24, 20, 18, Primary);
        Gfx.String(g, "HỘI ĐỒNG TÁC GIẢ & PHÂN ĐỊNH ĐÓNG GÓP HỌC THUẬT (CREDIT TAXONOMY)",
            SmallBd, Primary, new Rectangle(50, 18, Width - 380, 22), StringAlignment.Near);
        Gfx.String(g, "Chuẩn quốc tế CRediT • Tỷ lệ hưởng định mức EPU 2026", Caption, TextMuted,
            new Rectangle(Width - 340, 20, 316, 20), StringAlignment.Near);

        // ----- Lưới thẻ tác giả -----
        int cols = FourAcross ? 4 : 2;
        int gap = 12;
        int cardW = (Width - 48 - (cols - 1) * gap) / cols;
        int cardH = 216;
        int y = 52;
        for (int i = 0; i < _authors.Count; i++)
        {
            int cx = 24 + (i % cols) * (cardW + gap);
            int cy = y + (i / cols) * (cardH + gap);
            PaintAuthorCard(g, _authors[i], new Rectangle(cx, cy, cardW, cardH), i);
        }

        // ----- Bảng CRediT -----
        int rows = FourAcross ? 1 : 2;
        int ty = y + rows * 216 + (rows - 1) * 12 + 16;
        var tableRect = new Rectangle(24, ty, Width - 48, Height - ty - 16);
        Gfx.FillRR(g, tableRect, 8, SurfaceLow);

        Gfx.String(g, "BẢNG PHÂN BỔ VAI TRÒ ĐÓNG GÓP CREDIT & QUYỀN LỢI GIỜ CHUẨN",
            MicroBold, Primary, new Rectangle(tableRect.X + 14, tableRect.Y + 8, tableRect.Width - 320, 18), StringAlignment.Near);
        Gfx.String(g, _summary, Caption, TextMuted,
            new Rectangle(tableRect.Right - 330, tableRect.Y + 8, 316, 18), StringAlignment.Near);

        // 7 cột: Nhà khoa học | Đơn vị | Khởi xướng | Thuật toán | Viết | Tỷ lệ | Quy đổi
        int[] fr = { 17, 21, 11, 14, 12, 8, 17 };
        int totalFr = fr.Sum();
        int tw = tableRect.Width - 28;
        var colX = new int[8];
        colX[0] = tableRect.X + 14;
        for (int i = 0; i < 7; i++) colX[i + 1] = colX[i] + tw * fr[i] / totalFr;

        int hy = tableRect.Y + 30;
        var headRect = new Rectangle(tableRect.X + 14, hy, tw, 26);
        Gfx.FillRR(g, headRect, 4, SurfaceAlt);
        string[] heads = { "Nhà khoa học", "Đơn vị công tác", "Khởi xướng & Ý tưởng", "Thuật toán & DL", "Viết & Biên tập", "Tỷ lệ", "Quy đổi EPU (Giờ/Thưởng)" };
        var headAlign = new[] { StringAlignment.Near, StringAlignment.Near, StringAlignment.Near, StringAlignment.Near, StringAlignment.Near, StringAlignment.Center, StringAlignment.Far };
        for (int i = 0; i < heads.Length; i++)
        {
            var cell = new Rectangle(colX[i] + (i == 0 ? 0 : 6), hy, colX[i + 1] - colX[i] - 12, 26);
            Gfx.String(g, heads[i], MicroBold, TextSecond, cell, headAlign[i]);
        }

        int ry = hy + 26;
        for (int r = 0; r < _matrix.Count; r++)
        {
            var row = _matrix[r];
            var rowRect = new Rectangle(tableRect.X + 14, ry, tw, 28);
            using (var rb = new SolidBrush(r % 2 == 0 ? Card : WithAlpha(Card, 140)))
                Gfx.FillRR(g, rowRect, 3, rb.Color);
            if (r == 0) Gfx.DrawRR(g, rowRect, 3, WithAlpha(Primary, 40));

            PaintCell(g, colX, 0, ry, row.Name, SmallBd, row.IsLead ? Primary : TextPrimary);
            PaintCell(g, colX, 1, ry, row.Unit, Caption, TextSecond);
            PaintTag(g, colX, 2, ry, row.Initiation, row.IsLead);
            PaintTag(g, colX, 3, ry, row.Algorithm, row.IsLead);
            PaintTag(g, colX, 4, ry, row.Writing, row.IsLead);
            Gfx.String(g, row.Share, MicroBold, row.IsLead ? Secondary : TextPrimary,
                new Rectangle(colX[5], ry, colX[6] - colX[5], 28), StringAlignment.Center, StringAlignment.Center);
            Gfx.String(g, row.Reward, MicroBold, row.International ? TextMuted : Primary,
                new Rectangle(colX[6], ry, colX[7] - colX[6] - 4, 28), StringAlignment.Far, StringAlignment.Center);
            ry += 28;
        }
    }

    private static void PaintCell(Graphics g, int[] colX, int col, int y, string text, Font f, Color c)
    {
        var cell = new Rectangle(colX[col] + (col == 0 ? 0 : 6), y, colX[col + 1] - colX[col] - 12, 28);
        Gfx.String(g, text, f, c, cell, StringAlignment.Near, StringAlignment.Center);
    }

    /// <summary>Cell dạng chip màu (Lead/Implementation...) hoặc chữ mờ (Supporting).</summary>
    private static void PaintTag(Graphics g, int[] colX, int col, int y, string text, bool highlight)
    {
        var cell = new Rectangle(colX[col] + 6, y, colX[col + 1] - colX[col] - 12, 28);
        if (!highlight)
        {
            Gfx.String(g, text, Caption, TextMuted, cell, StringAlignment.Near, StringAlignment.Center);
            return;
        }
        int w = (int)Gfx.Measure(g, text, MicroBold).Width + 14;
        var tr = new Rectangle(cell.X, y + 5, Math.Min(w, cell.Width), 18);
        Gfx.FillRR(g, tr, 3, WithAlpha(col == 3 ? BadgeQ2 : BadgeQ3, 30));
        Gfx.String(g, text, MicroBold, col == 3 ? BadgeQ2 : BadgeQ3, tr, StringAlignment.Center);
    }

    /// <summary>Thẻ tác giả bento: badge tỷ lệ góc phải, avatar, ORCID/Scopus, CRediT tags.</summary>
    private static void PaintAuthorCard(Graphics g, DetailAuthor a, Rectangle card, int index)
    {
        Gfx.FillRR(g, card, 8, SurfaceLow);
        Gfx.DrawRR(g, card, 8, Border);

        // Badge tỷ lệ góc phải trên
        var badgeFill = index switch { 0 => Secondary, 1 => PrimaryCont, 2 => SurfaceAlt, _ => SurfaceAlt };
        var badgeFore = index >= 2 ? TextSecond : Color.White;
        int bw = (int)Gfx.Measure(g, a.Badge, MicroBold).Width + 14;
        var br = new Rectangle(card.Right - bw, card.Y, bw, 19);
        using (var bb = new SolidBrush(badgeFill))
        {
            Gfx.FillRR(g, new Rectangle(br.X, card.Y, br.Width, 24), 8, badgeFill);
            g.FillRectangle(bb, br.X, card.Y + 14, br.Width, 10);
        }
        Gfx.String(g, a.Badge, MicroBold, badgeFore, new Rectangle(br.X, card.Y + 2, br.Width, 18), StringAlignment.Center);

        // Avatar + họ tên + vai trò + đơn vị
        int avX = card.X + 14, avY = card.Y + 16;
        var avatarFill = index switch { 0 => Primary, 1 => Primary, 2 => BadgeQ2, _ => BadgeQ3 };
        using (var ab = new SolidBrush(avatarFill))
            g.FillEllipse(ab, avX, avY, 44, 44);
        Gfx.String(g, a.Initials, SmallBd, Color.White, new Rectangle(avX, avY, 44, 44), StringAlignment.Center, StringAlignment.Center);

        int tx = avX + 54;
        int tw = card.Right - tx - 12;
        // Dòng tên không được chui vào vùng badge tỷ lệ góc phải trên
        int nameW = Math.Max(60, tw - bw - 10);
        Gfx.String(g, a.Name, SmallBd, Primary, new Rectangle(tx, avY - 2, nameW, 18), StringAlignment.Near);
        if (a.IsCorresponding)
        {
            int nameTextW = (int)Gfx.Measure(g, a.Name, SmallBd).Width;
            Icons.Draw(g, IconId.Mail, Math.Min(tx + nameW - 15, tx + nameTextW + 4), avY + 1, 13, Secondary);
        }
        Gfx.String(g, a.Role, Micro, TextMuted, new Rectangle(tx, avY + 15, tw, 14), StringAlignment.Near);
        Gfx.String(g, a.Unit, Micro, TextSecond, new Rectangle(tx, avY + 28, tw, 14), StringAlignment.Near);

        // ORCID / Scopus ID
        int ry = avY + 68;
        ry = PaintIdRow(g, card, ry, "ORCID:", a.Orcid, Primary);
        ry = PaintIdRow(g, card, ry, "Scopus ID:", a.ScopusId, TextPrimary);

        // Vai trò CRediT
        int cy = ry + 6;
        Gfx.String(g, "VAI TRÒ CREDIT:", Micro, TextMuted, new Rectangle(card.X + 14, cy, card.Width - 28, 14), StringAlignment.Near);
        cy += 16;
        int x = card.X + 14;
        foreach (var tag in a.CreditTags)
        {
            int w = (int)Gfx.Measure(g, tag, Micro).Width + 12;
            if (x + w > card.Right - 12) break; // hẹp thì bỏ tag thừa
            var tr = new Rectangle(x, cy, w, 18);
            Gfx.FillRR(g, tr, 3, WithAlpha(Primary, 26));
            Gfx.String(g, tag, Micro, Primary, tr, StringAlignment.Center);
            x += w + 6;
        }
    }

    private static int PaintIdRow(Graphics g, Rectangle card, int y, string label, string value, Color valueColor)
    {
        var r = new Rectangle(card.X + 12, y, card.Width - 24, 22);
        Gfx.FillRR(g, r, 3, Card);
        Gfx.String(g, label, Micro, TextMuted, new Rectangle(r.X + 8, y, 62, 22), StringAlignment.Near, StringAlignment.Center);
        Gfx.String(g, value, MicroBold, valueColor, new Rectangle(r.X + 70, y, r.Width - 80, 22), StringAlignment.Far, StringAlignment.Center);
        return y + 26;
    }
}

/// <summary>
/// Khối Tóm tắt Học thuật (Structured Abstract): chuyển đổi EN/VI,
/// đoạn tóm tắt có nhấn mạnh số liệu, dòng Key Innovations, chip từ khóa.
/// </summary>
public sealed class AbstractBlock : EpuPanel
{
    private PublicationDetailModel _m = new();
    private int _layoutW;
    private int _lang; // 0 = EN, 1 = VI
    private Rectangle _enRect, _viRect;

    public event Action<string>? Hint;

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
        int inner = width - 48 - 24;                 // pad khối + pad thẻ nội dung
        string body = _lang == 0 ? _m.AbstractEn : _m.AbstractVi;
        string inno = _lang == 0 ? _m.KeyInnovations : _m.KeyInnovationsVi;

        int bodyH = TextFlow.MeasureRich(g, body, Body, BodyBd, inner, 19);
        int innoH = TextFlow.MeasureRich(g, inno, Caption, CaptionBd, inner, 17);

        int kwRows = 1;
        int kwWidth = 0;
        foreach (var kw in _m.Keywords)
        {
            int w = (int)Gfx.Measure(g, kw, MicroBold).Width + 22;
            if (kwWidth + w > inner && kwWidth > 0) { kwRows++; kwWidth = 0; }
            kwWidth += w + 8;
        }

        int h = 16 + 24 + 10        // header
              + bodyH + 20          // thẻ tóm tắt
              + 12 + innoH + 10     // innovations
              + kwRows * 26 + 26    // keywords
              + 16;
        Height = h;
        return h;
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (_enRect.Contains(e.Location) && _lang != 0)
        {
            _lang = 0;
            Hint?.Invoke("Hiển thị tóm tắt tiếng Anh (bản gốc xuất bản)");
            ComputeHeight(_layoutW);
            Invalidate();
        }
        else if (_viRect.Contains(e.Location) && _lang != 1)
        {
            _lang = 1;
            Hint?.Invoke("Hiển thị tóm tắt tiếng Việt (bản dịch EPU)");
            ComputeHeight(_layoutW);
            Invalidate();
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Cursor = _enRect.Contains(e.Location) || _viRect.Contains(e.Location) ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        Gfx.FillRR(g, new Rectangle(0, 0, Width - 1, Height - 1), 12, Card);
        Gfx.DrawRR(g, new Rectangle(0, 0, Width - 1, Height - 1), 12, Border);

        // Header + toggle EN/VI
        Icons.Draw(g, IconId.Doc, 24, 20, 17, Primary);
        Gfx.String(g, "TÓM TẮT HỌC THUẬT (STRUCTURED ABSTRACT)", SmallBd, Primary,
            new Rectangle(50, 18, Width - 260, 22), StringAlignment.Near);

        int tgW = 96;
        _enRect = new Rectangle(Width - 24 - tgW, 16, tgW / 2, 24);
        _viRect = new Rectangle(_enRect.Right, 16, tgW / 2, 24);
        Gfx.FillRR(g, new Rectangle(_enRect.X - 3, _enRect.Y - 3, tgW + 6, 30), 5, SurfaceLow);
        if (_lang == 0) { Gfx.FillRR(g, _enRect, 4, Primary); Gfx.String(g, "Tiếng Anh (EN)", MicroBold, Color.White, _enRect, StringAlignment.Center); }
        else Gfx.String(g, "Tiếng Anh (EN)", MicroBold, TextSecond, _enRect, StringAlignment.Center);
        if (_lang == 1) { Gfx.FillRR(g, _viRect, 4, Primary); Gfx.String(g, "Tiếng Việt (VI)", MicroBold, Color.White, _viRect, StringAlignment.Center); }
        else Gfx.String(g, "Tiếng Việt (VI)", MicroBold, TextSecond, _viRect, StringAlignment.Center);

        // Thẻ nội dung tóm tắt (SurfaceLow, chữ justify, nhấn mạnh **bold**)
        string body = _lang == 0 ? _m.AbstractEn : _m.AbstractVi;
        string inno = _lang == 0 ? _m.KeyInnovations : _m.KeyInnovationsVi;
        int innerW = Width - 48 - 24;

        // 1. Đo chiều cao trước, 2. tô nền thẻ, 3. vẽ chữ đè lên
        int usedH = TextFlow.MeasureRich(g, body, Body, BodyBd, innerW, 19);
        var cardRect = new Rectangle(24, 50, Width - 48, usedH + 20);
        Gfx.FillRR(g, cardRect, 8, SurfaceLow);
        var inner = new Rectangle(cardRect.X + 12, cardRect.Y + 10, innerW, usedH);
        TextFlow.DrawRich(g, body, Body, BodyBd, TextBody, _lang == 0 ? Secondary : Primary, inner, 19, justify: true);

        // ----- Key Innovations -----
        int iy = cardRect.Bottom + 12;
        TextFlow.DrawRich(g, inno, Caption, CaptionBd, TextSecond, Primary,
            new Rectangle(26, iy, Width - 52, int.MaxValue / 2), 17);

        // ----- Keywords chips -----
        int ky = iy + TextFlow.MeasureRich(g, inno, Caption, CaptionBd, Width - 52, 17) + 10;
        int kx = 26;
        Gfx.String(g, "TỪ KHÓA (KEYWORDS):", MicroBold, TextMuted, new Rectangle(kx, ky, 140, 24), StringAlignment.Near, StringAlignment.Center);
        kx += 148;
        foreach (var kw in _m.Keywords)
        {
            int w = (int)Gfx.Measure(g, kw, MicroBold).Width + 22;
            if (kx + w > Width - 24)
            {
                kx = 26;
                ky += 26;
            }
            var tr = new Rectangle(kx, ky, w, 24);
            Gfx.FillRR(g, tr, 4, SurfaceAlt);
            Gfx.String(g, kw, MicroBold, Primary, tr, StringAlignment.Center);
            kx += w + 8;
        }
    }
}

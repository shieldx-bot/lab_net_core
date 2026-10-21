using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Data;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;

namespace EPU.Research.UI.WinForms.Controls;

// ======================================================================
// Khối danh sách ấn phẩm của hồ sơ: tab lọc + ô tìm kiếm + dropdown
// năm/hạng + thẻ ấn phẩm + phân trang (FR-PUB-03, FR-USER-03)
// ======================================================================
public sealed class ProfilePubBlock : EpuPanel
{
    private const int CardH = 168;
    private const int HeadH = 96;
    private const int PageRowH = 48;

    private readonly TextBox _search = new();
    private int _activeTab, _yearIdx, _gradeIdx, _hoverBtn = -1;
    private List<Rectangle> _btnRects = new();
    private List<(string kind, ProfilePublication pub)> _btnInfo = new();

    public event Action<string>? Hint;
    public event Action<string>? DetailRequested;

    public ProfilePubBlock()
    {
        BackColor = Color.Transparent;
        DoubleBuffered = true;
        _search.BorderStyle = BorderStyle.None;
        _search.Font = Caption;
        _search.BackColor = SurfaceLow;
        _search.PlaceholderText = "Tìm theo tên bài, DOI, tạp chí...";
        _search.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Hint?.Invoke($"Lọc danh sách ấn phẩm theo từ khóa \"{_search.Text}\" — FR-PUB-03 (OFFSET/FETCH paging)");
            }
        };
        Controls.Add(_search);
    }

    public int NeededHeight => HeadH + DemoProfileData.BuildPublications().Count * CardH + PageRowH + 8;

    public void RefreshTabs() => Invalidate();

    public void Reflow(int width)
    {
        _search.SetBounds(width - 296, 56, 264, 20);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverBtn = -1;
        Cursor = Cursors.Default;
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = HitButton(e.Location);
        if (h != _hoverBtn)
        {
            _hoverBtn = h;
            Cursor = h >= 0 ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);

        // Tab lọc
        if (e.Y is > 14 and < 44)
        {
            using var mg = CreateGraphics();
            int x = 0;
            for (int i = 0; i < DemoProfileData.Tabs.Length; i++)
            {
                var tab = DemoProfileData.Tabs[i];
                int w = TabWidth(mg, tab);
                if (e.X >= x && e.X <= x + w)
                {
                    _activeTab = i;
                    Invalidate();
                    Hint?.Invoke($"Bộ lọc hồ sơ: {tab.Label} ({tab.Count}) — FR-PUB-03 (OFFSET/FETCH paging)");
                    return;
                }
                x += w + 8;
            }
            return;
        }

        // Dropdown năm / hạng
        if (YearDdRect.Contains(e.Location))
        {
            _yearIdx = (_yearIdx + 1) % DemoProfileData.YearOptions.Length;
            Invalidate();
            Hint?.Invoke($"Bộ lọc năm: {DemoProfileData.YearOptions[_yearIdx]}");
            return;
        }
        if (GradeDdRect.Contains(e.Location))
        {
            _gradeIdx = (_gradeIdx + 1) % DemoProfileData.GradeOptions.Length;
            Invalidate();
            Hint?.Invoke($"Bộ lọc hạng tạp chí: {DemoProfileData.GradeOptions[_gradeIdx]}");
            return;
        }

        // Nút hành động trên thẻ + phân trang
        int bi = HitButton(e.Location);
        if (bi >= 0)
        {
            var pubs = DemoProfileData.BuildPublications();
            var (kind, pub) = _btnInfo[bi];
            switch (kind)
            {
                case "apa":
                    Hint?.Invoke($"Xuất trích dẫn APA / BibTeX — {Trunc(pub.Title, 46)} (FR-PUB-06)");
                    break;
                case "pdf":
                    Hint?.Invoke($"Tải PDF minh chứng có chữ ký số — {Trunc(pub.Title, 46)}");
                    break;
                case "detail":
                    DetailRequested?.Invoke(pub.IdValue);
                    break;
                case "log":
                    Hint?.Invoke("Nhật ký thẩm định 2 cấp: Khoa duyệt 12/03/2026 → chờ Hội đồng Trường");
                    break;
                case "edit":
                    Hint?.Invoke($"Chỉnh sửa bản nộp — {Trunc(pub.Title, 46)} (FR-PUB-07)");
                    break;
            }
            return;
        }

        if (e.Y > HeadH + DemoProfileData.BuildPublications().Count * CardH)
        {
            Hint?.Invoke("Phân trang danh sách ấn phẩm — FR-PUB-03 (trang 1/6)");
        }
    }

    private Rectangle YearDdRect => new(Width - 536, 52, 216, 28);
    private Rectangle GradeDdRect => new(Width - 306, 52, 106, 28);

    private int TabWidth(Graphics g, ProfilePubTab t)
        => (int)Gfx.Measure(g, t.Label, SmallBd).Width + (t.Count > 0 ? 30 : 0) + 26;

    private int HitButton(Point p)
    {
        for (int i = 0; i < _btnRects.Count; i++)
            if (_btnRects[i].Contains(p)) return i;
        return -1;
    }

    private static string Trunc(string s, int max) => s.Length <= max ? s : s[..max] + "…";

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        _btnRects = new List<Rectangle>();
        _btnInfo = new List<(string, ProfilePublication)>();

        // ----- Hàng tab -----
        int x = 0;
        using (var mg = CreateGraphics())
        {
            for (int i = 0; i < DemoProfileData.Tabs.Length; i++)
            {
                var tab = DemoProfileData.Tabs[i];
                bool active = i == _activeTab;
                int w = TabWidth(mg, tab);
                var tr = new Rectangle(x, 14, w, 30);
                if (active)
                {
                    Gfx.FillRR(g, tr, 6, Primary);
                    Gfx.String(g, tab.Label, SmallBd, Color.White, new Rectangle(tr.X + 12, tr.Y, w - 24, tr.Height), StringAlignment.Center);
                }
                else
                {
                    Gfx.FillRR(g, tr, 6, Card);
                    Gfx.DrawRR(g, tr, 6, Border);
                    Gfx.String(g, tab.Label, Small, TextSecond, new Rectangle(tr.X + 12, tr.Y, w - 24, tr.Height), StringAlignment.Center);
                }
                if (tab.Count > 0)
                {
                    var cb = new Rectangle(tr.Right - 26, tr.Y + 6, 20, 18);
                    Gfx.FillRR(g, cb, 4, active ? WithAlpha(Color.White, 40) : SurfaceAlt);
                    Gfx.String(g, tab.Count.ToString(), MicroBold, active ? Color.White : TextSecond, cb, StringAlignment.Center);
                }
                x += w + 8;
            }
        }
        Gfx.String(g, "Bộ lọc nhanh hồ sơ cán bộ — dữ liệu đồng bộ Scopus/WOS", Micro, TextMuted,
            new Rectangle(2, 56, 320, 18), StringAlignment.Near);

        // ----- Dropdown năm & hạng -----
        DrawDropdown(g, YearDdRect, DemoProfileData.YearOptions[_yearIdx]);
        DrawDropdown(g, GradeDdRect, DemoProfileData.GradeOptions[_gradeIdx]);

        // ----- Thẻ ấn phẩm -----
        int y = HeadH;
        foreach (var pub in DemoProfileData.BuildPublications())
        {
            DrawPubCard(g, new Rectangle(0, y, Width - 1, CardH - 10), pub);
            y += CardH;
        }

        // ----- Phân trang -----
        int py = y + 4;
        Gfx.String(g, "Hiển thị", Small, TextMuted, new Rectangle(2, py, 60, 20), StringAlignment.Center);
        Gfx.String(g, "1 – 4", SmallBd, TextPrimary, new Rectangle(64, py, 40, 20), StringAlignment.Center);
        Gfx.String(g, "trên tổng số", Small, TextMuted, new Rectangle(106, py, 78, 20), StringAlignment.Center);
        Gfx.String(g, "24", SmallBd, TextPrimary, new Rectangle(186, py, 24, 20), StringAlignment.Center);
        Gfx.String(g, "công trình nghiên cứu", Small, TextMuted, new Rectangle(212, py, 140, 20), StringAlignment.Center);

        int pxr = Width - 12;
        var pages = DemoProfileData.Pages;
        for (int i = pages.Length - 1; i >= 0; i--)
        {
            int p = pages[i];
            bool active = p == 1;
            var pr = new Rectangle(pxr - 34, py - 1, 34, 26);
            if (p == pages.Last()) Gfx.String(g, "...", Small, TextMuted, new Rectangle(pxr - 66, py, 30, 24), StringAlignment.Center);
            Gfx.FillRR(g, pr, 6, active ? Primary : Card);
            if (!active) Gfx.DrawRR(g, pr, 6, Border);
            Gfx.String(g, p.ToString(), SmallBd, active ? Color.White : TextSecond, pr, StringAlignment.Center);
            pxr = pr.X - 6 - (p == pages.Last() ? 34 : 0);
        }
    }

    private void DrawDropdown(Graphics g, Rectangle r, string text)
    {
        Gfx.FillRR(g, r, 6, Card);
        Gfx.DrawRR(g, r, 6, Border);
        Gfx.String(g, text, Small, TextSecond, new Rectangle(r.X + 10, r.Y, r.Width - 34, r.Height), StringAlignment.Center);
        Icons.Draw(g, IconId.ChevronDown, r.Right - 22, r.Y + 8, 13, TextMuted);
    }

    private void DrawPubCard(Graphics g, Rectangle r, ProfilePublication pub)
    {
        Gfx.FillRR(g, r, RadiusCard, Card);
        Gfx.DrawRR(g, r, RadiusCard, pub.Verify == PubVerifyKind.Pending ? Blend(Warning, Border, 0.55f) : Border);
        using (var ab = new SolidBrush(pub.Accent))
            g.FillRectangle(ab, r.X + 1, r.Y + 10, 4, r.Height - 20);

        // ----- Hàng badge + trạng thái + điểm -----
        int y = r.Y + 12;
        int bw = (int)Gfx.Measure(g, pub.QuartileBadge, MicroBold).Width + 18;
        var qBadge = new Rectangle(r.X + 20, y, bw, 20);
        Gfx.FillRR(g, qBadge, 4, pub.QuartileColor);
        Gfx.String(g, pub.QuartileBadge, MicroBold, Color.White, qBadge, StringAlignment.Center);

        int vx = qBadge.Right + 8;
        int vw = (int)Gfx.Measure(g, pub.VenueChip, Micro).Width + 18;
        var vChip = new Rectangle(vx, y, vw, 20);
        Gfx.FillRR(g, vChip, 4, SurfaceAlt);
        Gfx.String(g, pub.VenueChip, Micro, TextSecond, vChip, StringAlignment.Center);

        vx = vChip.Right + 10;
        Icons.Draw(g, pub.Verify == PubVerifyKind.Approved ? IconId.CheckCircle : IconId.Clock, vx + 2, y + 3, 14,
            pub.Verify == PubVerifyKind.Approved ? Success : Warning);
        Gfx.String(g, pub.VerifyText, MicroBold,
            pub.Verify == PubVerifyKind.Approved ? Success : Blend(Warning, Color.Black, 0.2f),
            new Rectangle(vx + 22, y, 280, 20), StringAlignment.Center);

        // Điểm + giờ (2 cột phải)
        int colW = 108;
        Gfx.String(g, pub.PointsLabel, Micro, TextMuted, new Rectangle(r.Right - colW * 2 - 30, y - 2, colW - 12, 14), StringAlignment.Far);
        Gfx.String(g, pub.PointsValue, new Font("Segoe UI", 15f, FontStyle.Bold, GraphicsUnit.Pixel), Primary,
            new Rectangle(r.Right - colW * 2 - 30, y + 12, colW - 12, 22), StringAlignment.Far);
        Gfx.String(g, pub.HoursLabel, Micro, TextMuted, new Rectangle(r.Right - colW - 18, y - 2, colW, 14), StringAlignment.Far);
        Gfx.String(g, pub.HoursValue, new Font("Segoe UI", 15f, FontStyle.Bold, GraphicsUnit.Pixel), Success,
            new Rectangle(r.Right - colW - 18, y + 12, colW, 22), StringAlignment.Far);

        // ----- Tiêu đề (tối đa 2 dòng) -----
        y += 30;
        var titleLines = TextFlow.Wrap(g, pub.Title, SmallBd, r.Width - 300);
        int ty = y;
        foreach (var line in titleLines.Take(2))
        {
            Gfx.String(g, line, SmallBd, TextPrimary, new Rectangle(r.X + 22, ty, r.Width - 44, 18), StringAlignment.Near);
            ty += 18;
        }

        // ----- Tác giả -----
        y = ty + 2;
        int mw = (int)Gfx.Measure(g, pub.AuthorsMain, SmallBd).Width;
        Gfx.String(g, pub.AuthorsMain, SmallBd, TextPrimary, new Rectangle(r.X + 22, y, r.Width - 44, 16), StringAlignment.Near);
        Gfx.String(g, pub.AuthorsRest, Small, TextSecond, new Rectangle(r.X + 22 + mw + 2, y + 1, r.Width - 44 - mw, 16), StringAlignment.Near);

        // ----- Tạp chí -----
        y += 20;
        Gfx.String(g, pub.VenueLine, Small, TextSecond, new Rectangle(r.X + 22, y, r.Width - 44, 16), StringAlignment.Near);

        // ----- DOI/ISSN + chỉ số + trích dẫn -----
        y += 19;
        int ix = r.X + 22;
        Gfx.String(g, pub.IdLabel, Micro, TextMuted, new Rectangle(ix, y, 36, 15), StringAlignment.Center);
        ix += 38;
        Gfx.String(g, pub.IdValue, MicroBold, Info, new Rectangle(ix, y, 240, 15), StringAlignment.Center);
        ix += (int)Gfx.Measure(g, pub.IdValue, MicroBold).Width + 12;
        foreach (var (label, value) in pub.Metrics)
        {
            Gfx.String(g, "•", Micro, TextMuted, new Rectangle(ix, y, 12, 15), StringAlignment.Center); ix += 14;
            Gfx.String(g, label, Micro, TextMuted, new Rectangle(ix, y, (int)Gfx.Measure(g, label, Micro).Width + 2, 15), StringAlignment.Center);
            ix += (int)Gfx.Measure(g, label, Micro).Width + 4;
            Gfx.String(g, value, MicroBold, TextPrimary, new Rectangle(ix, y, (int)Gfx.Measure(g, value, MicroBold).Width + 2, 15), StringAlignment.Center);
            ix += (int)Gfx.Measure(g, value, MicroBold).Width + 6;
        }
        Gfx.String(g, "•", Micro, TextMuted, new Rectangle(ix, y, 12, 15), StringAlignment.Center); ix += 14;
        Gfx.String(g, $"{pub.Citations} Trích dẫn", MicroBold, Secondary, new Rectangle(ix, y, 110, 15), StringAlignment.Center);

        // ----- Quyết định / ghi chú -----
        y += 20;
        if (pub.Verify == PubVerifyKind.Approved)
        {
            Icons.Draw(g, IconId.FactCheck, r.X + 22, y + 1, 13, Success);
            Gfx.String(g, pub.QdText, MicroBold, TextSecond, new Rectangle(r.X + 42, y, 560, 15), StringAlignment.Center);
        }
        else
        {
            Icons.Draw(g, IconId.Eye, r.X + 22, y + 1, 13, Warning);
            Gfx.String(g, pub.PendingNote, MicroBold, Blend(Warning, Color.Black, 0.2f), new Rectangle(r.X + 42, y, 620, 15), StringAlignment.Center);
        }

        // ----- Nút hành động (căn phải) -----
        int by = r.Bottom - 44;
        int bx = r.Right - 16;
        void Btn(string label, string kind, IconId icon, Color fill, Color border, Color fore)
        {
            int w = (int)Gfx.Measure(g, label, SmallBd).Width + (icon != IconId.None ? 30 : 14);
            var br = new Rectangle(bx - w, by, w, 30);
            Gfx.FillRR(g, br, 6, fill);
            if (border != Color.Transparent) Gfx.DrawRR(g, br, 6, border);
            int cx = br.X + 8;
            if (icon != IconId.None) { Icons.Draw(g, icon, cx, by + 8, 14, fore); cx += 20; }
            Gfx.String(g, label, SmallBd, fore, new Rectangle(cx, by, br.Right - cx - 6, br.Height), StringAlignment.Center);
            _btnRects.Add(br);
            _btnInfo.Add((kind, pub));
            bx = br.X - 8;
        }

        if (pub.Verify == PubVerifyKind.Approved)
        {
            Btn("Xuất APA / BibTeX", "apa", IconId.Quote, Card, Border, TextSecond);
            Btn("Tải PDF minh chứng", "pdf", IconId.Download, Card, Border, TextSecond);
            Btn("Xem chi tiết", "detail", IconId.None, Primary, Color.Transparent, Color.White);
        }
        else
        {
            Btn("Nhật ký thẩm định", "log", IconId.Clock, Card, Border, TextSecond);
            Btn("Chỉnh sửa bản nộp", "edit", IconId.Pencil, Warning, Color.Transparent, Color.White);
        }
    }
}

// ======================================================================
// 3 card phụ: Nhóm Lab / Đề tài chủ trì / SHTT & Giải thưởng
// ======================================================================
public sealed class TeamCard : EpuPanel
{
    public const int BlockH = 300;
    public event Action<string>? Hint;

    public TeamCard() { SetStyle(ControlStyles.SupportsTransparentBackColor, true); BackColor = Color.Transparent; DoubleBuffered = true; }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        var foot = FooterRect;
        if (foot.Contains(e.Location)) Hint?.Invoke("Mạng lưới cộng tác 18 người — đối chiếu CRediT & đồng tác giả (FR-USER-03)");
    }

    private Rectangle FooterRect => new(18, Height - 46, Width - 36, 32);

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Cursor = FooterRect.Contains(e.Location) ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var card = new Rectangle(0, 0, Width - 1, Height - 1);
        Gfx.FillRR(g, card, RadiusCard, Card);
        Gfx.DrawRR(g, card, RadiusCard, Border);

        var ib = new Rectangle(18, 16, 32, 32);
        Gfx.FillRR(g, ib, 8, InfoTint);
        Icons.Draw(g, IconId.Group, ib.X + 6, ib.Y + 6, 20, Info);
        Gfx.String(g, "Thành Viên Nhóm Nghiên Cứu Lab", Title, TextPrimary,
            new Rectangle(ib.Right + 10, 16, Width - ib.Right - 110, 22), StringAlignment.Near);
        var cnt = new Rectangle(Width - 108, 18, 88, 22);
        Gfx.FillRR(g, cnt, 4, SuccessTint);
        Gfx.String(g, "8 Thành viên", MicroBold, Success, cnt, StringAlignment.Center);

        int y = 66;
        var colors = new[] { (EpuTheme.Info, InfoTint), (EpuTheme.Secondary, ErrorCont), (EpuTheme.Teal, TealTint) };
        for (int i = 0; i < DemoProfileData.Team.Length; i++)
        {
            var m = DemoProfileData.Team[i];
            var (tone, tint) = colors[i % colors.Length];
            var av = new Rectangle(18, y, 40, 40);
            Gfx.FillRR(g, av, 8, tint);
            Gfx.String(g, m.Initials, SmallBd, tone, av, StringAlignment.Center);
            Gfx.String(g, m.Name, SmallBd, TextPrimary, new Rectangle(68, y + 2, Width - 168, 16), StringAlignment.Near);
            Gfx.String(g, m.Desc, Micro, TextMuted, new Rectangle(68, y + 21, Width - 168, 15), StringAlignment.Near);
            var role = new Rectangle(Width - 92, y + 8, 72, 22);
            Gfx.FillRR(g, role, 4, tint);
            Gfx.String(g, m.Role, MicroBold, tone, role, StringAlignment.Center);
            y += 52;
        }

        // Footer nút
        var fr = FooterRect;
        Gfx.FillRR(g, fr, 8, SurfaceLow);
        Gfx.DrawRR(g, fr, 8, Border);
        Icons.Draw(g, IconId.ArrowRight, fr.Right - 24, fr.Y + 9, 14, TextPrimary);
        Gfx.String(g, DemoProfileData.TeamFooter, SmallBd, TextPrimary, new Rectangle(fr.X + 12, fr.Y, fr.Width - 42, fr.Height), StringAlignment.Center);
    }
}

public sealed class ProjectCard : EpuPanel
{
    public const int BlockH = 300;
    public event Action<string>? Hint;

    public ProjectCard() { SetStyle(ControlStyles.SupportsTransparentBackColor, true); BackColor = Color.Transparent; DoubleBuffered = true; }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (FooterRect.Contains(e.Location))
            Hint?.Invoke("Quản lý danh mục đề tài & dự án — FR-PROJ-01 (2 Cấp Bộ / 1 EPU)");
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Cursor = FooterRect.Contains(e.Location) ? Cursors.Hand : Cursors.Default;
    }

    private Rectangle FooterRect => new(18, Height - 46, Width - 36, 32);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var card = new Rectangle(0, 0, Width - 1, Height - 1);
        Gfx.FillRR(g, card, RadiusCard, Card);
        Gfx.DrawRR(g, card, RadiusCard, Border);

        var ib = new Rectangle(18, 16, 32, 32);
        Gfx.FillRR(g, ib, 8, PurpleTint);
        Icons.Draw(g, IconId.Flask, ib.X + 6, ib.Y + 6, 20, Purple);
        Gfx.String(g, "Đề Tài & Dự Án Đang Chủ Trì", Title, TextPrimary,
            new Rectangle(ib.Right + 10, 16, Width - ib.Right - 130, 22), StringAlignment.Near);
        var cnt = new Rectangle(Width - 130, 18, 110, 22);
        Gfx.FillRR(g, cnt, 4, InfoTint);
        Gfx.String(g, "2 Cấp Bộ / 1 EPU", MicroBold, Info, cnt, StringAlignment.Center);

        int y = 64;
        foreach (var p in DemoProfileData.Projects)
        {
            int lw = (int)Gfx.Measure(g, p.Level, MicroBold).Width + 16;
            var lv = new Rectangle(18, y, lw, 20);
            Gfx.FillRR(g, lv, 4, ErrorCont);
            Gfx.String(g, p.Level, MicroBold, OnErrorCont, lv, StringAlignment.Center);
            Gfx.String(g, p.Period, Micro, TextMuted, new Rectangle(Width - 108, y + 1, 90, 16), StringAlignment.Far);

            var lines = TextFlow.Wrap(g, p.Title, Small, Width - 40);
            int ly = y + 26;
            foreach (var line in lines.Take(2))
            {
                Gfx.String(g, line, Small, TextPrimary, new Rectangle(18, ly, Width - 36, 16), StringAlignment.Near);
                ly += 16;
            }

            y = ly + 4;
            Gfx.String(g, p.Funding, SmallBd, TextSecond, new Rectangle(18, y, 150, 16), StringAlignment.Near);
            var bar = new Rectangle(Width - 132, y + 5, 92, 7);
            Gfx.FillRR(g, bar, 3, SurfaceAlt);
            Gfx.FillRR(g, new Rectangle(bar.X, bar.Y, bar.Width * p.Progress / 100, bar.Height), 3, Success);
            Gfx.String(g, $"Tiến độ: {p.Progress}%", MicroBold, Success, new Rectangle(Width - 132, y - 12, 114, 14), StringAlignment.Far);
            y += 34;
        }

        var fr = FooterRect;
        Gfx.FillRR(g, fr, 8, SurfaceLow);
        Gfx.DrawRR(g, fr, 8, Border);
        Icons.Draw(g, IconId.ArrowRight, fr.Right - 24, fr.Y + 9, 14, TextPrimary);
        Gfx.String(g, DemoProfileData.ProjectFooter, SmallBd, TextPrimary, new Rectangle(fr.X + 12, fr.Y, fr.Width - 42, fr.Height), StringAlignment.Center);
    }
}

public sealed class IpAwardCard : EpuPanel
{
    public const int BlockH = 300;
    public event Action<string>? Hint;

    public IpAwardCard() { SetStyle(ControlStyles.SupportsTransparentBackColor, true); BackColor = Color.Transparent; DoubleBuffered = true; }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (FooterRect.Contains(e.Location))
            Hint?.Invoke("Hồ sơ Sở hữu trí tuệ & Giải thưởng — 1 Sáng chế / 3 Giải (FR-IP-01)");
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Cursor = FooterRect.Contains(e.Location) ? Cursors.Hand : Cursors.Default;
    }

    private Rectangle FooterRect => new(18, Height - 46, Width - 36, 32);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var card = new Rectangle(0, 0, Width - 1, Height - 1);
        Gfx.FillRR(g, card, RadiusCard, Card);
        Gfx.DrawRR(g, card, RadiusCard, Border);

        var ib = new Rectangle(18, 16, 32, 32);
        Gfx.FillRR(g, ib, 8, GoldTint);
        Icons.Draw(g, IconId.Trophy, ib.X + 6, ib.Y + 6, 20, Gold);
        Gfx.String(g, "Sở Hữu Trí Tuệ & Giải Thưởng", Title, TextPrimary,
            new Rectangle(ib.Right + 10, 16, Width - ib.Right - 140, 22), StringAlignment.Near);
        var cnt = new Rectangle(Width - 148, 18, 128, 22);
        Gfx.FillRR(g, cnt, 4, GoldTint);
        Gfx.String(g, "1 Sáng chế / 3 Giải", MicroBold, Blend(Gold, Color.Black, 0.25f), cnt, StringAlignment.Center);

        int y = 66;
        foreach (var item in DemoProfileData.IpAwards)
        {
            IconId icon = item.IsPatent ? IconId.Shield : IconId.Award;
            Color tone = item.IsPatent ? Success : Gold;
            Color tint = item.IsPatent ? SuccessTint : GoldTint;

            var ic = new Rectangle(18, y, 34, 34);
            Gfx.FillRR(g, ic, 8, tint);
            Icons.Draw(g, icon, ic.X + 7, ic.Y + 7, 20, tone);

            Gfx.String(g, item.Head, MicroBold, tone, new Rectangle(62, y, Width - 80, 15), StringAlignment.Near);
            var lines = TextFlow.Wrap(g, item.Title, Small, Width - 84);
            int ly = y + 18;
            foreach (var line in lines.Take(2))
            {
                Gfx.String(g, line, Small, TextPrimary, new Rectangle(62, ly, Width - 80, 16), StringAlignment.Near);
                ly += 16;
            }
            Gfx.String(g, item.Sub, Micro, TextMuted, new Rectangle(62, ly + 1, Width - 80, 15), StringAlignment.Near);
            y += 78;
        }

        var fr = FooterRect;
        Gfx.FillRR(g, fr, 8, SurfaceLow);
        Gfx.DrawRR(g, fr, 8, Border);
        Icons.Draw(g, IconId.ArrowRight, fr.Right - 24, fr.Y + 9, 14, TextPrimary);
        Gfx.String(g, DemoProfileData.IpFooter, SmallBd, TextPrimary, new Rectangle(fr.X + 12, fr.Y, fr.Width - 42, fr.Height), StringAlignment.Center);
    }
}

using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Data;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;
using EPU.Research.UI.WinForms.Theme;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Thanh trên cùng: logo EPU, ô tìm kiếm toàn cục (Ctrl+F), chuông thông báo,
/// chuyển ngôn ngữ VI/EN và hồ sơ người dùng (FR-USER-03: xem hồ sơ cá nhân).
/// Nền navy #002045 đúng thiết kế.
/// </summary>
public class TopBar : EpuPanel
{
    private bool _bellHover, _searchHover;
    public event Action<string>? Hint; // gửi gợi ý xuống status bar

    public TopBar()
    {
        Dock = DockStyle.Top;
        Height = TopBarH;
        BackColor = Primary;
        Cursor = Cursors.Default;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        bool overSearch = SearchRect.Contains(e.Location);
        bool overBell = BellRect.Contains(e.Location);
        if (overSearch != _searchHover || overBell != _bellHover)
        {
            _searchHover = overSearch; _bellHover = overBell;
            Cursor = overSearch || overBell ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _searchHover = _bellHover = false; Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (SearchRect.Contains(e.Location)) Hint?.Invoke("Tìm kiếm toàn cục (Ctrl+F): bài báo, tác giả, DOI — FR-PUB-03");
        else if (BellRect.Contains(e.Location)) Hint?.Invoke("3 thông báo mới: hạn nộp đề tài Cấp Trường còn 12 ngày");
    }

    internal Rectangle SearchRect => new((Width - 620) / 2, 11, 560, 34);
    internal Rectangle BellRect => new(Width - 296, 12, 32, 32);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        // 1) Logo: ô vuông trắng bo góc + tia sét navy, chữ hai dòng
        var logoBox = new Rectangle(18, 11, 34, 34);
        Gfx.FillRR(g, logoBox, 8, Color.White);
        Icons.Draw(g, IconId.Bolt, logoBox.X + 8, logoBox.Y + 6, 18, Primary);
        Gfx.String(g, "ĐẠI HỌC ĐIỆN LỰC", BodyBd, Color.White, new Rectangle(60, 9, 210, 20), StringAlignment.Near);
        Gfx.String(g, "EPU RESEARCH HUB", MicroBold, OnPrimaryCont, new Rectangle(60, 30, 210, 16), StringAlignment.Near);

        // 2) Ô tìm kiếm toàn cục
        var s = SearchRect;
        Gfx.FillRR(g, s, 17, _searchHover ? PrimaryCont : Blend(PrimaryCont, Primary, 0.45f));
        Gfx.DrawRR(g, s, 17, PrimaryLine);
        Icons.Draw(g, IconId.Search, s.X + 12, s.Y + 9, 16, OnPrimaryCont);
        Gfx.String(g, "Tìm kiếm bài báo, tác giả, đề tài, DOI... (Ctrl+F)", Caption, WithAlpha(Color.White, 150),
            new Rectangle(s.X + 36, s.Y, s.Width - 100, s.Height), StringAlignment.Near);
        var kb = new Rectangle(s.Right - 52, s.Y + 7, 44, 20);
        Gfx.FillRR(g, kb, 4, WithAlpha(Color.White, 26));
        Gfx.String(g, "Ctrl+F", MicroBold, WithAlpha(Color.White, 190), kb, StringAlignment.Center);

        // 3) Nhóm bên phải: keyboard, chuông + badge đỏ, VI/EN, hồ sơ
        int rx = Width - 18;
        Icons.Draw(g, IconId.Keyboard, rx - 30, 18, 20, WithAlpha(Color.White, 150)); rx -= 46;

        var bell = BellRect;
        Icons.Draw(g, IconId.Bell, bell.X, bell.Y + 2, 22, WithAlpha(Color.White, _bellHover ? 240 : 170));
        var bellBadge = new Rectangle(bell.X + 17, bell.Y - 2, 16, 16);
        using (var red = new SolidBrush(SecondaryHover)) g.FillEllipse(red, bellBadge);
        Gfx.String(g, "1", MicroBold, Color.White, bellBadge, StringAlignment.Center);
        rx -= 48;

        // VI / EN
        var vi = new Rectangle(rx - 30, 14, 30, 22);
        Gfx.FillRR(g, vi, 4, Color.White);
        Gfx.String(g, "VI", MicroBold, Primary, vi, StringAlignment.Center);
        Gfx.String(g, "EN", MicroBold, WithAlpha(Color.White, 140), new Rectangle(rx - 64, 14, 28, 22), StringAlignment.Center);
        rx -= 84;

        // Hồ sơ người dùng (từ phiên đăng nhập FR-USER-02; fallback dữ liệu demo)
        var user = AppSession.CurrentUser;
        var px = rx - 248;
        Icons.Draw(g, IconId.Person, px, 13, 26, WithAlpha(Color.White, 200));
        Gfx.String(g, user?.FullName ?? DemoHomeData.UserName, SmallBd, Color.White, new Rectangle(px + 34, 10, 200, 18), StringAlignment.Near);
        Gfx.String(g, user?.DepartmentName ?? DemoHomeData.UserUnit, Micro, OnPrimaryCont, new Rectangle(px + 34, 29, 200, 15), StringAlignment.Near);
        Icons.Draw(g, IconId.ChevronDown, rx - 20, 19, 16, WithAlpha(Color.White, 170));

        // Đường kẻ phân cách mảnh dưới cùng
        using var pen = new Pen(WithAlpha(Color.White, 18));
        g.DrawLine(pen, 0, Height - 1, Width, Height - 1);
    }
}

/// <summary>Mục điều hướng trong sidebar.</summary>
public record NavItem(string Section, string Label, IconId Icon, bool Active = false);

/// <summary>
/// Sidebar điều hướng trái 248px với 3 nhóm: Khám phá &amp; Tra cứu / Tác vụ GV &amp; SV /
/// Quản trị &amp; Thẩm định. Mục đang chọn phủ navy nguyên khối (như thiết kế).
/// </summary>
public class SideNav : EpuPanel
{
    public static readonly NavItem[] Items =
    {
        new("KHÁM PHÁ & TRA CỨU", "Trang chủ & Khám phá",       IconId.Home, true),
        new("", "Tra cứu NCKH chuyên sâu",                       IconId.Search),
        new("", "Bảng xếp hạng MCDA",                            IconId.Chart),
        new("", "Báo cáo & Thống kê",                            IconId.Chart),
        new("TÁC VỤ GIẢNG VIÊN & SV", "Bài viết của tôi",        IconId.Doc),
        new("", "Thêm bài báo (Smart DOI)",                      IconId.Plus),
        new("", "Đề tài & Dự án NCKH",                           IconId.Flask),
        new("", "Sở hữu trí tuệ & Sáng chế",                     IconId.Bulb),
        new("", "Cổng kết nối GV & SV",                          IconId.Link),
        new("", "Giờ chuẩn NCKH & Thưởng",                       IconId.Clock),
        new("QUẢN TRỊ & THẨM ĐỊNH", "Thẩm định bài nộp",         IconId.FactCheck),
        new("", "Cấu hình thuật toán MCDA",                      IconId.Tune),
        new("", "Quản lý người dùng",                            IconId.Group)
    };

    public int Selected { get; private set; }
    private int _hover = -1;
    public event Action<int>? Navigate; // bắn chỉ số mục được chọn

    public SideNav()
    {
        Dock = DockStyle.Left;
        Width = SideNavW;
        BackColor = Color.White;
    }

    private const int HeadH = 44; // khoảng cách từ mép trên tới mục điều hướng đầu tiên

    private Rectangle ItemRect(int i) => new(10, HeadH + i * 40, Width - 20, 38);

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = Hit(e.Location);
        if (h != _hover) { _hover = h; Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
    }

    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = -1; Invalidate(); }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        int h = Hit(e.Location);
        if (h >= 0 && h != Selected)
        {
            Selected = h;
            var copy = Items; // chuyển active sang mục mới
            for (int i = 0; i < copy.Length; i++) copy[i] = copy[i] with { Active = i == h };
            Invalidate();
            Navigate?.Invoke(h);
        }
    }

    private int Hit(Point p)
    {
        for (int i = 0; i < Items.Length; i++)
            if (ItemRect(i).Contains(p)) return i;
        return -1;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.White);

        string? lastSection = null;
        for (int i = 0; i < Items.Length; i++)
        {
            var it = Items[i];
            var r = ItemRect(i);

            // Nhóm mới → in header section chữ hoa nhỏ
            if (it.Section != "" && it.Section != lastSection)
            {
                lastSection = it.Section;
                Gfx.String(g, it.Section, MicroBold, TextMuted,
                    new Rectangle(r.X + 10, r.Y - 24, r.Width, 16), StringAlignment.Near);
            }

            if (it.Active)
            {
                Gfx.FillRR(g, r, 8, Primary);
            }
            else if (i == _hover)
            {
                Gfx.FillRR(g, r, 8, SurfaceAlt);
            }

            var fg = it.Active ? Color.White : TextSecond;
            Icons.Draw(g, it.Icon, r.X + 12, r.Y + 11, 16, it.Active ? Color.White : TextMuted);
            Gfx.String(g, it.Label, it.Active ? SmallBd : Small, fg,
                new Rectangle(r.X + 40, r.Y, r.Width - 48, r.Height), StringAlignment.Near);
        }

        // Footer: nút thu gọn
        var foot = new Rectangle(0, Height - 46, Width, 46);
        using (var pen = new Pen(Border)) g.DrawLine(pen, 0, foot.Y, Width, foot.Y);
        Icons.Draw(g, IconId.MenuOpen, 16, foot.Y + 14, 16, TextMuted);
        Gfx.String(g, "Thu gọn (68px)", Caption, TextMuted, new Rectangle(42, foot.Y, 120, foot.Height), StringAlignment.Near);

        // Viền phải
        using (var pen2 = new Pen(Border)) g.DrawLine(pen2, Width - 1, 0, Width - 1, Height);
    }
}

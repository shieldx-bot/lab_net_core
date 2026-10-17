using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Data;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Hero banner: gradient navy + lưới ô vuông mờ, badge cơ sở dữ liệu, tiêu đề lớn,
/// thanh tìm kiếm lớn + "Bộ lọc nâng cao" + CTA đỏ "Khám phá ngay", hàng tag chủ đề nổi bật.
/// Toàn bộ nhóm nội dung được căn giữa theo bề rộng.
/// </summary>
public class HeroBanner : EpuPanel
{
    private bool _exploreHover, _filterHover;
    private readonly TextBox _searchBox = new();
    private readonly List<(string Tag, Rectangle Rect)> _tagRects = new();

    public event Action<string>? Hint;
    public event Action<string>? SearchSubmitted;
    public event Action? ExploreClicked;
    public event Action<string>? TopicPillClicked;
    public event Action? FilterClicked;

    public string SearchKeyword
    {
        get => _searchBox.Text.Trim();
        set => _searchBox.Text = value;
    }

    public HeroBanner()
    {
        Height = 236;
        BackColor = Primary;

        _searchBox.BorderStyle = BorderStyle.None;
        _searchBox.Font = Body;
        _searchBox.ForeColor = TextPrimary;
        _searchBox.BackColor = Color.White;
        _searchBox.PlaceholderText = "Nhập từ khóa: tên đề tài, bài báo, tác giả, mã DOI, số ISBN, tạp chí...";
        _searchBox.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                SearchSubmitted?.Invoke(_searchBox.Text.Trim());
            }
        };
        Controls.Add(_searchBox);
    }

    public void FocusSearch()
    {
        _searchBox.Focus();
        _searchBox.SelectAll();
    }

    private void UpdateTagRects()
    {
        _tagRects.Clear();
        int cx = Width / 2;
        int ty = ExploreRect.Bottom + 14;
        int tx = cx - 480 + 158;
        using var g = CreateGraphics();
        foreach (var tag in DemoHomeData.HeroTags)
        {
            int w = (int)Gfx.Measure(g, tag, Small).Width + 24;
            _tagRects.Add((tag, new Rectangle(tx, ty + 1, w, 22)));
            tx += w + 8;
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        int cx = Width / 2;
        var search = new Rectangle(cx - 386, Height / 2 - 6, 428, 46);
        _searchBox.SetBounds(search.X + 42, search.Y + 12, search.Width - 105, 24);
        UpdateTagRects();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        bool ex = ExploreRect.Contains(e.Location);
        bool fl = FilterRect.Contains(e.Location);
        bool tagHover = _tagRects.Any(t => t.Rect.Contains(e.Location));
        bool searchIcon = new Rectangle(Width / 2 - 386, Height / 2 - 6, 40, 46).Contains(e.Location);

        if (ex != _exploreHover || fl != _filterHover)
        {
            _exploreHover = ex; _filterHover = fl;
            Invalidate();
        }
        Cursor = (ex || fl || tagHover || searchIcon) ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _exploreHover = _filterHover = false;
        Cursor = Cursors.Default;
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (ExploreRect.Contains(e.Location))
        {
            ExploreClicked?.Invoke();
        }
        else if (FilterRect.Contains(e.Location))
        {
            FilterClicked?.Invoke();
            Hint?.Invoke("Bộ lọc nâng cao: năm, hạng Q, lĩnh vực, đơn vị");
        }
        else if (new Rectangle(Width / 2 - 386, Height / 2 - 6, 40, 46).Contains(e.Location))
        {
            SearchSubmitted?.Invoke(_searchBox.Text.Trim());
        }
        else
        {
            foreach (var (tag, rect) in _tagRects)
            {
                if (rect.Contains(e.Location))
                {
                    TopicPillClicked?.Invoke(tag);
                    break;
                }
            }
        }
    }

    private Rectangle ExploreRect => new(Width / 2 + 234, Height / 2 - 6, 152, 46);
    private Rectangle FilterRect => new(Width / 2 + 52, Height / 2 - 6, 172, 46);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        // 1) Gradient nền navy 2 tông + lưới ô vuông mờ kiểu "blueprint"
        using (var lg = new LinearGradientBrush(ClientRectangle, PrimaryDeep, PrimaryCont, 25f))
            g.FillRectangle(lg, ClientRectangle);

        const int step = 26;
        using (var gridPen = new Pen(WithAlpha(Color.White, 14)))
        {
            for (int x = 0; x < Width; x += step) g.DrawLine(gridPen, x, 0, x, Height);
            for (int y = 0; y < Height; y += step) g.DrawLine(gridPen, 0, y, Width, y);
        }
        // quầng sáng nhẹ trên giữa
        using (var glow = new LinearGradientBrush(new Rectangle(0, 0, Width, Height / 2), WithAlpha(Color.White, 16), Color.Transparent, LinearGradientMode.Vertical))
            g.FillRectangle(glow, 0, 0, Width, Height / 2);

        int cx = Width / 2;

        // 2) Badge "CƠ SỞ DỮ LIỆU KHOA HỌC MỞ"
        var badgeRect = TextChip(g, DemoHomeData.HeroBadge, MicroBold, InversePrimary, cx, 20,
            WithAlpha(Color.White, 22), WithAlpha(Color.White, 45));

        // 3) Tiêu đề lớn
        Gfx.String(g, DemoHomeData.HeroTitle, Hero, Color.White,
            new Rectangle(0, badgeRect.Bottom + 10, Width, 38), StringAlignment.Center);

        // 4) Mô tả (tối đa 1 dòng, cắt bớt nếu hẹp)
        Gfx.String(g, DemoHomeData.HeroSub, Body, WithAlpha(InversePrimary, 220),
            new Rectangle(cx - 480, badgeRect.Bottom + 50, 960, 20), StringAlignment.Center);

        // 5) Hàng tìm kiếm: ô trắng + bộ lọc + CTA đỏ, nhóm căn giữa (tổng rộng 772px)
        var search = new Rectangle(cx - 386, Height / 2 - 6, 428, 46);
        Gfx.FillRR(g, search, 10, Color.White);
        Icons.Draw(g, IconId.Search, search.X + 14, search.Y + 14, 18, TextMuted);
        var kb = new Rectangle(search.Right - 54, search.Y + 7, 44, 20);
        Gfx.FillRR(g, kb, 4, SurfaceAlt);
        Gfx.DrawRR(g, kb, 4, Border);
        Gfx.String(g, "Ctrl+F", MicroBold, TextMuted, kb, StringAlignment.Center);

        // Bộ lọc nâng cao (pill kính mờ)
        var fl = FilterRect;
        Gfx.FillRR(g, fl, 10, _filterHover ? WithAlpha(Color.White, 34) : WithAlpha(Color.White, 20));
        Gfx.DrawRR(g, fl, 10, WithAlpha(Color.White, 70));
        Icons.Draw(g, IconId.Tune, fl.X + 12, fl.Y + 15, 16, Color.White);
        Gfx.String(g, "Bộ lọc nâng cao", SmallBd, Color.White, new Rectangle(fl.X + 34, fl.Y, 116, fl.Height), StringAlignment.Near);
        Icons.Draw(g, IconId.ChevronDown, fl.Right - 24, fl.Y + 15, 16, WithAlpha(Color.White, 190));

        // CTA đỏ
        var ex = ExploreRect;
        Gfx.FillRR(g, ex, 10, _exploreHover ? SecondaryHover : Secondary);
        Icons.Draw(g, IconId.Globe, ex.X + 14, ex.Y + 14, 18, Color.White);
        Gfx.String(g, "Khám phá ngay", BodyBd, Color.White, new Rectangle(ex.X + 38, ex.Y, ex.Width - 44, ex.Height), StringAlignment.Near);

        // 6) Hàng tag chủ đề nổi bật
        int ty = ex.Bottom + 14;
        Gfx.String(g, "Chủ đề tìm kiếm nổi bật:", MicroBold, WithAlpha(InversePrimary, 200),
            new Rectangle(cx - 480, ty, 150, 22), StringAlignment.Near, StringAlignment.Center);
        int tx = cx - 480 + 158;
        foreach (var tag in DemoHomeData.HeroTags)
        {
            int w = (int)Gfx.Measure(g, tag, Small).Width + 24;
            var tr = new Rectangle(tx, ty + 1, w, 20);
            Gfx.FillRR(g, tr, 10, WithAlpha(Color.White, 18));
            Gfx.DrawRR(g, tr, 10, WithAlpha(Color.White, 55));
            Gfx.String(g, tag, Small, WithAlpha(Color.White, 225), tr, StringAlignment.Center);
            tx += w + 8;
        }
    }

    /// <summary>Vẽ pill chữ trả về hình chữ nhật đã dùng (để ghép layout).</summary>
    private Rectangle TextChip(Graphics g, string text, Font f, Color fg, int centerX, int y, Color bg, Color line)
    {
        int w = (int)Gfx.Measure(g, text, f).Width + 28;
        var r = new Rectangle(centerX - w / 2, y, w, 22);
        Gfx.FillRR(g, r, 11, bg);
        Gfx.DrawRR(g, r, 11, line);
        Gfx.String(g, text, f, fg, r, StringAlignment.Center);
        return r;
    }
}

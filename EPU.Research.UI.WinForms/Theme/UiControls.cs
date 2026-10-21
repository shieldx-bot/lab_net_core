using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Theme;

/// <summary>Chất liệu vẽ chung: bo góc, đổ viền, chữ_clearType.</summary>
public static class Gfx
{
    public static GraphicsPath RoundRect(Rectangle r, int radius)
    {
        int d = Math.Max(1, radius * 2);
        var path = new GraphicsPath();
        // Thu nhỏ d để không vượt quá kích thước (tránh ArgumentException khi radius quá lớn)
        d = Math.Min(d, Math.Min(r.Width, r.Height));
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void FillRR(Graphics g, Rectangle r, int radius, Color fill)
    {
        using var p = RoundRect(r, radius);
        using var b = new SolidBrush(fill);
        g.FillPath(b, p);
    }

    public static void DrawRR(Graphics g, Rectangle r, int radius, Color line, float width = 1f)
    {
        using var p = RoundRect(r, radius);
        using var pen = new Pen(line, width);
        g.DrawPath(pen, p);
    }

    public static void String(Graphics g, string s, Font f, Color c, Rectangle box, StringAlignment align = StringAlignment.Near, StringAlignment line = StringAlignment.Center)
    {
        using var b = new SolidBrush(c);
        using var fmt = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = align,
            LineAlignment = line,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };
        g.DrawString(s, f, b, box, fmt);
    }

    public static SizeF Measure(Graphics g, string s, Font f, int maxWidth = 4096)
    {
        using var fmt = new StringFormat(StringFormat.GenericTypographic) { FormatFlags = StringFormatFlags.NoWrap };
        return g.MeasureString(s, f, maxWidth, fmt);
    }
}

/// <summary>Panel double-buffered — chống nháy khi vẽ tùy chỉnh (ISO 25010: Performance).</summary>
public class EpuPanel : Panel
{
    public EpuPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
               | ControlStyles.UserPaint | ControlStyles.ResizeRedraw
               | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Surface;
    }
}

/// <summary>
/// Nút vẽ tay phẳng, bo góc, có hover/pressed, icon trái + chữ.
/// Dùng cho mọi nút của màn hình (CTA đỏ, nút outline, nút navy...).
/// </summary>
public class FlatButton : Control
{
    public int Radius { get; set; } = RadiusBtn;
    public Color? Fill { get; set; }
    public Color? HoverFill { get; set; }
    public Color? BorderColor { get; set; }
    public Color? TextColor { get; set; }
    public Font? TextFont { get; set; }
    public IconId Icon { get; set; } = IconId.None;
    public string? RightBadge { get; set; } // nhãn nhỏ bên phải, vd "Ctrl+N"
    public bool UseRipple { get; set; } = true;

    private bool _hover, _down;
    public event EventHandler? Clicked;

    public FlatButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
               | ControlStyles.UserPaint | ControlStyles.ResizeRedraw
               | ControlStyles.SupportsTransparentBackColor, true);
        Cursor = Cursors.Hand;
        BackColor = Color.Transparent;
        Height = 34;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); if (_hover) Clicked?.Invoke(this, EventArgs.Empty); base.OnMouseUp(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        var baseFill = Fill ?? Card;
        var baseText = TextColor ?? TextPrimary;
        var fill = _down && UseRipple ? Blend(baseFill, Color.Black, 0.10f)
                 : _hover && UseRipple ? (HoverFill ?? Blend(baseFill, Color.Black, 0.06f))
                 : baseFill;
        var text = baseText;

        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        Gfx.FillRR(g, r, Radius, fill);
        if (BorderColor is { } bc) Gfx.DrawRR(g, r, Radius, _hover ? Blend(bc, Color.Black, 0.15f) : bc);

        int x = 0;
        var f = TextFont ?? Small;
        int badgeW = 0;
        if (RightBadge is { } rb)
            badgeW = (int)Gfx.Measure(g, rb, MicroBold).Width + 12;

        var iconSize = Math.Min(15, Height - 14);
        int contentW = (Icon != IconId.None ? iconSize + 7 : 0) + (int)Gfx.Measure(g, Text, f).Width + (badgeW > 0 ? badgeW : 0);
        x = (Width - contentW) / 2;

        int badgeOffset = badgeW > 0 ? (badgeW + 4) : 0;

        if (Icon != IconId.None)
        {
            Icons.Draw(g, Icon, x, (Height - iconSize) / 2, iconSize, text);
            x += iconSize + 7;
            var textRect = new Rectangle(x, 0, Math.Max(0, Width - x - badgeOffset - 4), Height);
            Gfx.String(g, Text, f, text, textRect, align: StringAlignment.Near, line: StringAlignment.Center);
        }
        else
        {
            var textRect = new Rectangle(8, 0, Math.Max(0, Width - 16 - badgeOffset), Height);
            Gfx.String(g, Text, f, text, textRect, align: StringAlignment.Center, line: StringAlignment.Center);
        }

        if (badgeW > 0)
        {
            var br = new Rectangle(Width - badgeW - 12, (Height - 18) / 2, badgeW - 4, 18);
            Gfx.FillRR(g, br, 4, WithAlpha(Color.Black, 40));
            Gfx.String(g, RightBadge!, MicroBold, WithAlpha(Color.White, 235), br, StringAlignment.Center);
        }
    }
}

/// <summary>Chip nhãn nhỏ bo tròn đầy (pill) — badge Q1, tag chủ đề, trạng thái...</summary>
public class Pill : Control
{
    public Color Back { get; set; } = InfoTint;
    public Color Fore { get; set; } = Info;
    public Color? Line { get; set; }
    public Font? TextFont { get; set; }
    public int SideDot { get; set; } = 0; // >0: vẽ chấm tròn màu Fore trước chữ
    private bool _hover;

    public Pill()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
               | ControlStyles.UserPaint | ControlStyles.ResizeRedraw
               | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        var f = TextFont ?? MicroBold;
        var bg = _hover ? Blend(Back, Color.Black, 0.05f) : Back;
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        int rad = Math.Min(Height / 2, 999);
        Gfx.FillRR(g, r, rad, bg);
        if (Line is { } l) Gfx.DrawRR(g, r, rad, l);

        int dot = SideDot;
        int textW = (int)Gfx.Measure(g, Text, f).Width;
        int x = (Width - (dot > 0 ? dot + 6 : 0) - textW) / 2;
        if (dot > 0)
        {
            using var b = new SolidBrush(Fore);
            g.FillEllipse(b, x, Height / 2 - dot / 2, dot, dot);
            x += dot + 6;
        }
        Gfx.String(g, Text, f, Fore, new Rectangle(x, 0, Math.Max(0, Width - x), Height), StringAlignment.Near);
    }
}

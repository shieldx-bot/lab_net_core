using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Ô nhập liệu của Trình biên soạn Ấn phẩm (Màn hình 5): nhãn trên + dấu * đỏ,
/// khung trắng bo góc chứa TextBox không viền, icon trái/tuỳ chọn, ghi chú phải nhãn.
/// Bố cục khớp thiết kế web: khung cao 40px, nhãn 18px, nền surface-bright.
/// </summary>
public class EditorFieldBox : Control
{
    private readonly TextBox _box = new()
    {
        BorderStyle = BorderStyle.None,
        Font = new Font("Segoe UI", 13f, FontStyle.Regular, GraphicsUnit.Pixel)
    };

    private bool _focused;
    public int BoxHeight { get; set; } = 40;
    public IconId LeftIcon { get; set; } = IconId.None;
    public IconId RightIcon { get; set; } = IconId.None;
    public Color RightIconColor { get; set; } = Success;
    public string? RightNote { get; set; }   // ghi chú bên phải nhãn (vd "(14 trang)")
    public bool ReadOnlyLook { get; set; }   // tô nền xám nhạt thay vì trắng

    public EditorFieldBox(string label, bool required = false, IconId leftIcon = IconId.None,
        string? rightNote = null, IconId rightIcon = IconId.None)
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
               | ControlStyles.UserPaint | ControlStyles.ResizeRedraw
               | ControlStyles.SupportsTransparentBackColor, true);
        Label = label;
        Required = required;
        LeftIcon = leftIcon;
        RightNote = rightNote;
        RightIcon = rightIcon;
        BackColor = Color.Transparent;
        Cursor = Cursors.IBeam;

        Controls.Add(_box);
        _box.GotFocus += (_, __) => { _focused = true; Invalidate(); };
        _box.LostFocus += (_, __) => { _focused = false; Invalidate(); };
    }

    public string Label { get; }
    public bool Required { get; }

    public string TextValue
    {
        get => _box.Text;
        set { _box.Text = value ?? string.Empty; Invalidate(); }
    }

    /// <summary>Căn giữa nội dung (dùng cho ô số: Năm XB, IF, CS...).</summary>
    public bool Centered { get; set; }

    public int BoxTop => 20;

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        int left = LeftIcon != IconId.None ? 40 : 12;
        int right = RightIcon != IconId.None ? 34 : 12;
        _box.SetBounds(left, BoxTop + (BoxHeight - _box.Height) / 2 + 1,
            Math.Max(20, Width - left - right), _box.Height);
        _box.TextAlign = Centered ? HorizontalAlignment.Center : HorizontalAlignment.Left;
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        _box.Focus();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        // ----- Nhãn + dấu * + ghi chú phải -----
        int labelW = (int)Gfx.Measure(g, Label, SmallBd).Width;
        Gfx.String(g, Label, SmallBd, TextBody, new Rectangle(0, 0, Width - 4, 16), StringAlignment.Near);
        int lx = labelW + 2;
        if (Required)
        {
            Gfx.String(g, "*", SmallBd, Secondary, new Rectangle(lx, 0, 10, 16), StringAlignment.Near);
            lx += 9;
        }
        if (RightNote is { } note)
        {
            int noteW = (int)Gfx.Measure(g, note, Micro).Width;
            Gfx.String(g, note, Micro, TextMuted, new Rectangle(Width - noteW - 2, 2, noteW, 14), StringAlignment.Near);
        }

        // ----- Khung nhập -----
        var r = new Rectangle(0, BoxTop, Width - 1, BoxHeight);
        var fill = ReadOnlyLook ? SurfaceAlt : Color.White;
        Gfx.FillRR(g, r, 6, fill);
        using (var pen = new Pen(_focused ? Primary : BorderStrong, _focused ? 1.6f : 1f))
            Gfx.DrawRR(g, r, 6, pen.Color, pen.Width);

        int contentY = BoxTop + BoxHeight / 2;
        if (LeftIcon != IconId.None)
            Icons.Draw(g, LeftIcon, 13, contentY - 8, 16, TextMuted);
        if (RightIcon != IconId.None)
            Icons.Draw(g, RightIcon, Width - 27, contentY - 8, 16, RightIconColor);
    }
}

/// <summary>
/// Ô chọn kiểu dropdown (Loại hình công bố, Phân hạng CSDL, Quyền truy cập...):
/// vẽ giá trị hiện tại + mũi tên xổ xuống; click để chuyển tuần tự qua các lựa chọn
/// (không dùng ComboBox chuẩn để giữ nguyên phong cách vẽ tay Material 3).
/// </summary>
public class EditorSelectBox : Control
{
    private bool _hover;
    public List<string> Options { get; }
    public int Index { get; private set; }
    public string Value => Options.Count == 0 ? "" : Options[Math.Min(Index, Options.Count - 1)];

    /// <summary>Báo giá trị vừa đổi (sau khi click).</summary>
    public event Action<string>? ValueChanged;
    public event Action<string>? Hint;

    public EditorSelectBox(string label, bool required, IEnumerable<string> options, int initial = 0)
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
               | ControlStyles.UserPaint | ControlStyles.ResizeRedraw
               | ControlStyles.SupportsTransparentBackColor, true);
        Label = label;
        Required = required;
        Options = new List<string>(options);
        Index = initial;
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
    }

    public string Label { get; }
    public bool Required { get; }

    public void SetValue(string value)
    {
        int i = Options.IndexOf(value);
        if (i >= 0) { Index = i; Invalidate(); }
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (Options.Count == 0) return;
        Index = (Index + 1) % Options.Count;
        Invalidate();
        ValueChanged?.Invoke(Value);
        Hint?.Invoke($"Đã chọn: {Value}");
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        int labelW = (int)Gfx.Measure(g, Label, SmallBd).Width;
        Gfx.String(g, Label, SmallBd, TextBody, new Rectangle(0, 0, Width - 4, 16), StringAlignment.Near);
        if (Required)
            Gfx.String(g, "*", SmallBd, Secondary, new Rectangle(labelW + 2, 0, 10, 16), StringAlignment.Near);

        var r = new Rectangle(0, 20, Width - 1, 40);
        Gfx.FillRR(g, r, 6, Color.White);
        Gfx.DrawRR(g, r, 6, _hover ? Primary : BorderStrong, _hover ? 1.6f : 1f);

        // Giá trị: cắt bớt nếu quá dài, chừa chỗ mũi tên
        var textRect = new Rectangle(12, r.Y, Width - 44, r.Height);
        Gfx.String(g, Value, Small, TextBody, textRect, StringAlignment.Near);
        Icons.Draw(g, IconId.ChevronDown, Width - 26, r.Y + 14, 14, TextMuted);
    }
}

/// <summary>
/// Chip từ khoá có nút × để gỡ (Từ khóa học thuật — Section 2) và nút "+ Thêm từ khóa".
/// Chip vẽ tay: nền InfoTint, viền cùng màu, chữ Info; × đổi màu khi hover.
/// </summary>
public class TagChip : Control
{
    private bool _hoverClose;
    public event Action? Removed;
    public event Action<string>? Hint;

    public TagChip(string text)
    {
        Text = text;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
               | ControlStyles.UserPaint | ControlStyles.ResizeRedraw
               | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
    }

    /// <summary>Tự đo bề rộng chip theo nội dung (gọi trước khi bố trí).</summary>
    public int PreferredChipWidth(Graphics g)
        => (int)Gfx.Measure(g, Text, Small).Width + 52;

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        bool over = e.X > Width - 26;
        if (over != _hoverClose) { _hoverClose = over; Cursor = over ? Cursors.Hand : Cursors.Default; Invalidate(); }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverClose) { _hoverClose = false; Invalidate(); }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.X > Width - 26)
        {
            Removed?.Invoke();
            Hint?.Invoke($"Đã gỡ từ khóa \"{Text}\"");
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        Gfx.FillRR(g, r, Height / 2, InfoTint);
        Gfx.DrawRR(g, r, Height / 2, FromHex("#C3D4EC"));

        Gfx.String(g, Text, Small, Info, new Rectangle(14, 0, Width - 40, Height), StringAlignment.Near);

        // Nút ×
        var cx = new Rectangle(Width - 24, Height / 2 - 6, 12, 12);
        using (var pen = new Pen(_hoverClose ? Secondary : Info, 1.8f)
               { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            g.DrawLine(pen, cx.X, cx.Y, cx.Right, cx.Bottom);
            g.DrawLine(pen, cx.Right, cx.Y, cx.X, cx.Bottom);
        }
    }
}

/// <summary>Tab nhỏ (English (Default) / Tiếng Việt) dùng trong khối Tóm tắt.</summary>
public class MiniTab : Control
{
    private bool _hover;
    public bool Selected { get; private set; }
    public event Action<bool>? SelectedChanged;
    public event Action<string>? Hint;

    public MiniTab(string label)
    {
        Text = label;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
               | ControlStyles.UserPaint | ControlStyles.ResizeRedraw
               | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
    }

    public void SetSelected(bool selected)
    {
        if (Selected == selected) return;
        Selected = selected;
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (!Selected)
        {
            Selected = true;
            Invalidate();
            SelectedChanged?.Invoke(true);
            Hint?.Invoke($"Chuyển ngôn ngữ tóm tắt: {Text}");
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        int rad = Height / 2;
        if (Selected)
        {
            Gfx.FillRR(g, r, rad, Primary);
            Gfx.String(g, Text, SmallBd, Color.White, r, StringAlignment.Center);
        }
        else
        {
            Gfx.FillRR(g, r, rad, _hover ? SurfaceAlt : Color.White);
            Gfx.DrawRR(g, r, rad, Border);
            Gfx.String(g, Text, Small, TextSecond, r, StringAlignment.Center);
        }
    }
}

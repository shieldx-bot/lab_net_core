using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>Checkbox vẽ tay — "Ghi nhớ phiên làm việc trên máy này (24 giờ)".</summary>
public class CheckLine : Control
{
    private bool _checked, _hover;
    public event EventHandler? CheckedChanged;

    public bool Checked
    {
        get => _checked;
        set { _checked = value; Invalidate(); CheckedChanged?.Invoke(this, EventArgs.Empty); }
    }

    public CheckLine()
    {
        Height = 22; BackColor = Color.White; Cursor = Cursors.Hand;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
               | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseClick(MouseEventArgs e) { base.OnMouseClick(e); Checked = !Checked; }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);

        var box = new Rectangle(0, 3, 16, 16);
        Gfx.FillRR(g, box, 4, _checked ? Primary : Color.White);
        Gfx.DrawRR(g, box, 4, _checked ? Primary : _hover ? TextMuted : BorderStrong, 1.4f);
        if (_checked)
        {
            using var p = new Pen(Color.White, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLines(p, new PointF[] { new(4, 11), new(7, 14), new(12, 7) });
        }
        Gfx.String(g, Text, Caption, TextSecond, new Rectangle(24, 0, Width - 24, 22), StringAlignment.Near);
    }
}

/// <summary>
/// Thẻ lựa chọn nhóm đối tượng đăng ký (Giảng viên / Sinh viên) — style radio card.
/// </summary>
public class OptionCard : Control
{
    public string Subtitle { get; set; } = "";
    private bool _selected, _hover;
    public event EventHandler? SelectedChanged;

    public bool Selected
    {
        get => _selected;
        set { _selected = value; Invalidate(); SelectedChanged?.Invoke(this, EventArgs.Empty); }
    }

    public OptionCard()
    {
        BackColor = Color.White; Cursor = Cursors.Hand; Height = 62;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
               | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseClick(MouseEventArgs e) { base.OnMouseClick(e); Selected = true; }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);

        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        Gfx.FillRR(g, r, 8, _selected ? InfoTint : _hover ? Surface : Color.White);
        Gfx.DrawRR(g, r, 8, _selected ? Primary : BorderStrong, _selected ? 1.6f : 1f);

        // Chấm radio
        var dot = new Rectangle(12, Height / 2 - 7, 14, 14);
        using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, dot);
        using (var p = new Pen(_selected ? Primary : BorderStrong, 1.6f)) g.DrawEllipse(p, dot);
        if (_selected)
        {
            using var b = new SolidBrush(Primary);
            g.FillEllipse(b, dot.X + 3, dot.Y + 3, 8, 8);
        }

        Gfx.String(g, Text, SmallBd, _selected ? Primary : TextBody, new Rectangle(34, 8, Width - 42, 18), StringAlignment.Near);
        Gfx.String(g, Subtitle, Micro, TextMuted, new Rectangle(34, 28, Width - 42, 26), StringAlignment.Near);
    }
}

/// <summary>
/// ComboBox kiểu phẳng cho dropdown đơn vị — caption riêng, item vẽ tay.
/// </summary>
public class LabeledCombo : Control
{
    public readonly ComboBox Combo = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        FlatStyle = FlatStyle.Flat,
        Font = new Font("Segoe UI", 12.5f, FontStyle.Regular, GraphicsUnit.Pixel),
        ItemHeight = 26
    };

    private readonly string _caption;
    public event EventHandler? SelectedIndexChanged
    {
        add => Combo.SelectedIndexChanged += value;
        remove => Combo.SelectedIndexChanged -= value;
    }

    public LabeledCombo(string caption, bool required = true)
    {
        _caption = caption;
        Height = 62;
        BackColor = Color.White;
        Controls.Add(Combo);
        Combo.DrawMode = DrawMode.OwnerDrawFixed;
        Combo.DrawItem += OnDrawItem;
        Required = required;
    }

    public bool Required { get; }

    public void Fill(IEnumerable<string> items, string? select = null)
    {
        Combo.Items.Clear();
        if (items.Any()) Combo.Items.AddRange(items.Cast<object>().ToArray());
        Combo.SelectedIndex = select is null ? -1 : Combo.Items.IndexOf(select);
        Invalidate();
    }

    public string? SelectedText => Combo.SelectedItem as string;

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Combo.SetBounds(2, 26, Width - 4, 30);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.Clear(BackColor);
        Gfx.String(g, _caption, SmallBd, TextBody, new Rectangle(0, 0, Width - 16, 18), StringAlignment.Near);
        if (Required)
        {
            int lw = (int)Gfx.Measure(g, _caption, SmallBd).Width;
            Gfx.String(g, "*", SmallBd, Secondary, new Rectangle(lw + 3, 0, 12, 18), StringAlignment.Near);
        }
    }

    private void OnDrawItem(object? s, DrawItemEventArgs e)
    {
        e.DrawBackground();
        bool selected = (e.State & DrawItemState.Selected) != 0;
        using (var b = new SolidBrush(selected ? InfoTint : Color.White))
            e.Graphics.FillRectangle(b, e.Bounds);
        if (e.Index >= 0)
        {
            var txt = Combo.Items[e.Index]?.ToString() ?? "";
            TextRenderer.DrawText(e.Graphics, txt, Combo.Font,
                new Rectangle(e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Width - 12, e.Bounds.Height),
                selected ? Primary : TextBody, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }
}

/// <summary>Khối thông tin lưu ý (nền tint + icon trái) — ghi chú bảo mật / quy trình thẩm định.</summary>
public class InfoNote : Control
{
    private readonly string _title;
    private readonly string _body;
    private readonly IconId _icon;
    private readonly Color _accent;
    private readonly Color _tint;

    public InfoNote(string title, string body, IconId icon, Color accent, Color tint)
    {
        _title = title; _body = body; _icon = icon; _accent = accent; _tint = tint;
        BackColor = Color.White; Height = 88;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
               | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
    }

    /// <summary>Vẽ nội dung tại gốc tọa độ — cho phép card chủ vẽ hộ khi dùng làm control ảo.</summary>
    public void PaintSelf(Graphics g)
    {
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        Gfx.FillRR(g, r, 8, _tint);
        Icons.Draw(g, _icon, 12, 12, 18, _accent);
        Gfx.String(g, _title, SmallBd, _accent, new Rectangle(40, 8, Width - 52, 18), StringAlignment.Near);
        using (var b = new SolidBrush(Blend(_accent, TextBody, 0.45f)))
        using (var fmt = new StringFormat { Trimming = StringTrimming.EllipsisCharacter })
            g.DrawString(_body, Micro, b, new RectangleF(12, 30, Width - 24, Height - 36), fmt);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(BackColor);
        PaintSelf(e.Graphics);
    }
}

/// <summary>Dòng "Cấp 1: Cơ sở đào tạo" khoá cứng — Trường Đại học Điện Lực.</summary>
public class LockedUnit : Control
{
    public LockedUnit()
    {
        Height = 50; BackColor = Color.White;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
               | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);

        Gfx.String(g, "Cấp 1: Cơ sở đào tạo", SmallBd, TextBody, new Rectangle(0, 0, Width - 16, 16), StringAlignment.Near);
        var r = new Rectangle(2, 20, Width - 4, 28);
        Gfx.FillRR(g, r, 7, SurfaceAlt);
        Gfx.DrawRR(g, r, 7, Border);
        Icons.Draw(g, IconId.Grid, r.X + 12, r.Y + 7, 14, TextMuted);
        Gfx.String(g, "Trường Đại học Điện Lực", SmallBd, TextSecond, new Rectangle(r.X + 34, r.Y, r.Width - 90, r.Height), StringAlignment.Near);
        Gfx.String(g, "Mặc định", Micro, TextMuted, new Rectangle(r.Right - 72, r.Y, 62, r.Height), StringAlignment.Far);
    }
}

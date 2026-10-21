using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Ô nhập liệu chuẩn của Cổng Xác thực: nhãn trên (kèm dấu *), khung bo góc có icon trái,
/// placeholder (EM_SETCUEBANNER native), nút hiện/ẩn mật khẩu, dòng gợi ý/lỗi bên dưới.
/// </summary>
public class FieldBox : Control
{
    private readonly TextBox _box = new()
    {
        BorderStyle = BorderStyle.None,
        Font = new Font("Segoe UI", 13f, FontStyle.Regular, GraphicsUnit.Pixel)
    };

    private readonly bool _password;
    private bool _revealed, _focused, _eyeHover;

    public IconId Icon { get; set; } = IconId.Badge;
    public string Label { get; }
    public bool Required { get; set; } = true;
    public string Hint { get; } = "";
    public string? Error { get; private set; }
    public bool UseCue { get; set; } = true;

    public FieldBox(string label, string placeholder, string hint = "", bool password = false,
        IconId icon = IconId.Badge, bool required = true)
    {
        Label = label;
        Hint = hint;
        _password = password;
        Icon = icon;
        Required = required;
        // Chiều cao: nhãn 18 + khung 40 + dòng hint (nếu có) 16 + khoảng đệm
        Height = hint != "" ? 88 : password ? 70 : 66;
        BackColor = Color.White;
        Cursor = Cursors.IBeam;

        _box.UseSystemPasswordChar = password;
        Controls.Add(_box);
        _box.GotFocus += (_, __) => { _focused = true; Invalidate(); };
        _box.LostFocus += (_, __) => { _focused = false; Invalidate(); };
        _box.HandleCreated += (_, __) =>
        {
            if (UseCue) SetCueBanner(_box.Handle, placeholder);
        };
        _box.TextChanged += (_, __) => ClearError();
    }

    public string TextValue
    {
        get => _box.Text.Trim();
        set
        {
            _box.Text = value ?? string.Empty;
            ClearError();
            Invalidate();
        }
    }

    /// <summary>Cho phép form xóa nội dung sau khi chuyển tab (vd: đăng ký xong → về đăng nhập).</summary>
    public void Reset() { _box.Text = string.Empty; ClearError(); Invalidate(); }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        int boxY = 24, boxH = 40;
        _box.SetBounds(44, boxY + (boxH - _box.Height) / 2 + 1, Width - (44 + (_password ? 46 : 18)) , _box.Height);
    }

    private Rectangle BoxRect => new(1, 24, Width - 2, 40);
    private Rectangle EyeRect => new(Width - 38, 30, 26, 28);

    public void SetError(string message)
    {
        Error = message;
        _box.Focus();
        Invalidate();
    }

    public void ClearError()
    {
        if (Error is null) return;
        Error = null;
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_password) return;
        bool over = EyeRect.Contains(e.Location);
        if (over != _eyeHover) { _eyeHover = over; Cursor = over ? Cursors.Hand : Cursors.IBeam; Invalidate(); }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (_password && EyeRect.Contains(e.Location))
        {
            _revealed = !_revealed;
            _box.UseSystemPasswordChar = !_revealed;
            _box.Focus();
            Invalidate();
        }
        else _box.Focus();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);

        // Nhãn + dấu *
        Gfx.String(g, Label, SmallBd, TextBody, new Rectangle(0, 0, Width - 16, 18), StringAlignment.Near);
        if (Required)
        {
            int lw = (int)Gfx.Measure(g, Label, SmallBd).Width;
            Gfx.String(g, "*", SmallBd, Secondary, new Rectangle(lw + 3, 0, 12, 18), StringAlignment.Near);
        }

        // Khung nhập: lỗi → đỏ; focus → navy đậm; thường → xám
        var r = BoxRect;
        Gfx.FillRR(g, r, 8, Color.White);
        Gfx.DrawRR(g, r, 8, Error is not null ? Secondary : _focused ? Primary : BorderStrong,
            Error is not null || _focused ? 1.6f : 1f);

        Icons.Draw(g, Icon, r.X + 14, r.Y + 12, 16, Error is not null ? Secondary : TextMuted);

        if (_password)
        {
            Icons.Draw(g, _revealed ? IconId.Eye : IconId.Eye, EyeRect.X, EyeRect.Y + 5, 17,
                _eyeHover ? Primary : TextMuted);
        }

        // Dòng dưới: lỗi (đỏ) ưu tiên, không thì hint (xám)
        string? note = Error ?? (Hint == "" ? null : Hint);
        if (note is not null)
            Gfx.String(g, note, Micro, Error is not null ? Secondary : TextMuted,
                new Rectangle(0, 68, Width - 4, 16), StringAlignment.Near);
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

    private static void SetCueBanner(IntPtr handle, string cue)
    {
        try { SendMessage(handle, 0x1501, (IntPtr)1, cue); } catch { /* không hỗ trợ thì bỏ qua */ }
    }
}

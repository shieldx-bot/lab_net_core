using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Thanh trạng thái đáy màn hình: trạng thái kết nối CSDL, mốc đồng bộ, phiên bản,
/// và các phím tắt (F1 / Ctrl+F / Ctrl+N) — đúng thiết kế.
/// </summary>
public class StatusBar : EpuPanel
{
    private string _hint = "Sẵn sàng";
    public void SetHint(string hint) { _hint = hint; Invalidate(); }

    public StatusBar()
    {
        Dock = DockStyle.Bottom;
        Height = StatusH;
        BackColor = Primary;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Primary);

        // Chấm xanh "Sẵn sàng"
        using (var gb = new SolidBrush(FromHex("#34D399")))
            g.FillEllipse(gb, 14, Height / 2 - 3, 7, 7);
        Gfx.String(g, _hint, Micro, WithAlpha(Color.White, 210), new Rectangle(28, 0, 320, Height), StringAlignment.Near);

        int x = 320;
        using (var sp = new Pen(WithAlpha(Color.White, 40))) g.DrawLine(sp, x, 7, x, Height - 7);
        Gfx.String(g, "CSDL: Kết nối ổn định (SQL Server)", Micro, WithAlpha(Color.White, 165), new Rectangle(x + 12, 0, 240, Height), StringAlignment.Near);
        x += 258;
        using (var sp2 = new Pen(WithAlpha(Color.White, 40))) g.DrawLine(sp2, x, 7, x, Height - 7);
        Gfx.String(g, "Đồng bộ: 17/10/2026 09:00", Micro, WithAlpha(Color.White, 165), new Rectangle(x + 12, 0, 200, Height), StringAlignment.Near);
        x += 214;
        Gfx.String(g, "Phiên bản: 1.0.0 PROD", Micro, WithAlpha(Color.White, 165), new Rectangle(x + 12, 0, 170, Height), StringAlignment.Near);

        // Phím tắt bên phải
        var shortcuts = new[] { ("F1", "Trợ giúp"), ("Ctrl+F", "Tìm kiếm"), ("Ctrl+N", "Thêm mới") };
        int rx = Width - 12;
        for (int i = shortcuts.Length - 1; i >= 0; i--)
        {
            var (key, label) = shortcuts[i];
            Gfx.String(g, label, Micro, WithAlpha(Color.White, 150), new Rectangle(rx - 78, 0, 76, Height), StringAlignment.Far);
            rx -= 82;
            int kw = (int)Gfx.Measure(g, key, MicroBold).Width + 12;
            var kr = new Rectangle(rx - kw, 6, kw, Height - 13);
            Gfx.FillRR(g, kr, 3, WithAlpha(Color.White, 24));
            Gfx.String(g, key, MicroBold, WithAlpha(Color.White, 210), kr, StringAlignment.Center);
            rx -= kw + 12;
        }
    }
}

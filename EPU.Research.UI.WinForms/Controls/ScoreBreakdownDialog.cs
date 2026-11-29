using System.Drawing;
using System.Windows.Forms;
using EPU.Research.Application.DTOs;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Phân rã điểm minh bạch (FR-RANK-04): công thức tổng, 5 thanh đóng góp (điểm × trọng số)
/// và danh sách ấn phẩm đóng góp vào điểm.
/// </summary>
public sealed class ScoreBreakdownDialog : Form
{
    public ScoreBreakdownDialog(ScoreDetailDto d, decimal[] w)
    {
        Text = "Chi tiết điểm — " + d.FullName;
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(760, 600);
        MinimizeBox = MaximizeBox = false;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        BackColor = Surface;
        Font = Body;
        Padding = new Padding(20);

        decimal[] s = { d.ScoreQuantity, d.ScoreQuality, d.ScoreCitation, d.ScoreRole, d.ScoreRecency };
        decimal total = Enumerable.Range(0, 5).Sum(i => s[i] * w[i]);

        var header = PageKit.Header(d.FullName, $"Tổng điểm theo trọng số hiện tại: {total:0.00}  •  {d.ApprovedPublicationCount} ấn phẩm đã duyệt");
        var formula = new Label
        {
            Dock = DockStyle.Top, Height = 30, Font = SmallBd, ForeColor = Info,
            Text = "Điểm = " + string.Join(" + ", Enumerable.Range(0, 5).Select(i => $"{w[i]:P0}×{RankingControl.CriteriaNames[i]}"))
        };

        var meters = new MeterPanel(s, w) { Dock = DockStyle.Top, Height = 5 * 30 + 10 };

        var grid = PageKit.Grid();
        grid.Col("Ấn phẩm", 240); grid.Col("Năm", 45, true); grid.Col("Hạng", 40); grid.Col("Trích dẫn", 60, true);
        grid.Col("Thứ tự TG", 60, true); grid.Col("Liên hệ", 50); grid.Col("Đ. chất lượng", 75, true);
        foreach (var c in d.Contributions)
            grid.Rows.Add(c.Title, c.PublicationYear, c.VenueQuartile?.ToString() ?? "—", c.CitationCount,
                c.AuthorOrder, c.IsCorresponding ? "✓" : "", c.QualityPoint.ToString("0"));
        var gridCard = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(1) };
        gridCard.Controls.Add(grid);

        var close = PageKit.Button("Đóng", true, 100);
        close.Clicked += (_, __) => Close();
        var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 10, 0, 0) };
        bottom.Controls.Add(close);

        Controls.Add(header);
        Controls.Add(formula);
        Controls.Add(meters);
        Controls.Add(PageKit.Text("Ấn phẩm đóng góp", Title, Primary).Also(l => { l.AutoSize = false; l.Dock = DockStyle.Top; l.Height = 30; }));
        Controls.Add(bottom);
        Controls.Add(gridCard);
        PageKit.FinishLayout(this);
    }

    /// <summary>5 thanh: điểm thành phần (0–100) và phần đóng góp sau trọng số.</summary>
    private sealed class MeterPanel : EpuPanel
    {
        private readonly decimal[] _s, _w;
        public MeterPanel(decimal[] s, decimal[] w) { _s = s; _w = w; }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            int barX = 110, barW = Width - barX - 150;
            for (int i = 0; i < 5; i++)
            {
                int y = i * 30 + 4;
                Gfx.String(g, RankingControl.CriteriaNames[i], SmallBd, TextPrimary, new Rectangle(0, y, barX, 22));
                var track = new Rectangle(barX, y + 6, barW, 10);
                Gfx.FillRR(g, track, 5, SurfaceAlt);
                int fw = (int)(barW * Math.Clamp(_s[i] / 100m, 0, 1));
                if (fw > 0) Gfx.FillRR(g, new Rectangle(barX, y + 6, fw, 10), 5, Info);
                Gfx.String(g, $"{_s[i]:0.0} × {_w[i]:P0} = {_s[i] * _w[i]:0.00}", Small, TextSecond,
                    new Rectangle(barX + barW + 10, y, 140, 22));
            }
        }
    }
}

internal static class ControlExtensions
{
    /// <summary>Cấu hình nhanh một control rồi trả lại chính nó.</summary>
    public static T Also<T>(this T c, Action<T> configure) { configure(c); return c; }
}

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Khối đầu trang màn hình Tra cứu (Màn hình 3 — khớp thiết kế sample_interface):
/// breadcrumb "EPU HUB › Khám phá › Tra cứu NCKH chuyên sâu", tiêu đề lớn
/// "Tra cứu &amp; Khai phá Dữ liệu Nghiên cứu Khoa học", mô tả, và 3 nút bên phải
/// (Xuất Excel / Tải BibTeX hàng loạt / Làm mới).
/// </summary>
public class SearchHeaderBlock : EpuPanel
{
    public event EventHandler? ExportExcelRequested;
    public event EventHandler? ExportBibtexRequested;
    public event EventHandler? RefreshRequested;

    private readonly FlatButton _btnExcel = new();
    private readonly FlatButton _btnBibtex = new();
    private readonly FlatButton _btnRefresh = new();

    private Rectangle _crumbRect => new(16, 10, Math.Max(200, Width - 340), 16);

    public SearchHeaderBlock()
    {
        BackColor = Surface;
        Height = 92;
        Dock = DockStyle.Top;

        // ----- Xuất Excel (.xlsx) — FR-REPORT-02 -----
        _btnExcel.Text = "Xuất Excel (.xlsx)";
        _btnExcel.Icon = IconId.Download;
        _btnExcel.Size = new Size(150, 34);
        _btnExcel.Fill = Card;
        _btnExcel.TextColor = Primary;
        _btnExcel.BorderColor = Border;
        _btnExcel.TextFont = SmallBd;
        _btnExcel.Radius = 8;
        _btnExcel.Clicked += (_, _) => ExportExcelRequested?.Invoke(this, EventArgs.Empty);

        // ----- Tải BibTeX hàng loạt -----
        _btnBibtex.Text = "Tải BibTeX hàng loạt";
        _btnBibtex.Icon = IconId.Quote;
        _btnBibtex.Size = new Size(168, 34);
        _btnBibtex.Fill = Card;
        _btnBibtex.TextColor = Primary;
        _btnBibtex.BorderColor = Border;
        _btnBibtex.TextFont = SmallBd;
        _btnBibtex.Radius = 8;
        _btnBibtex.Clicked += (_, _) => ExportBibtexRequested?.Invoke(this, EventArgs.Empty);

        // ----- Làm mới (icon-only) -----
        _btnRefresh.Icon = IconId.Sync;
        _btnRefresh.Size = new Size(34, 34);
        _btnRefresh.Fill = Card;
        _btnRefresh.TextColor = TextSecond;
        _btnRefresh.BorderColor = Border;
        _btnRefresh.Radius = 8;
        _btnRefresh.Clicked += (_, _) => RefreshRequested?.Invoke(this, EventArgs.Empty);

        Controls.Add(_btnExcel);
        Controls.Add(_btnBibtex);
        Controls.Add(_btnRefresh);

        Resize += (_, _) => ReflowButtons();
    }

    private void ReflowButtons()
    {
        int right = Width - 16;
        _btnRefresh.Location = new Point(right - _btnRefresh.Width, 26);
        _btnBibtex.Location = new Point(_btnRefresh.Left - _btnBibtex.Width - 8, 26);
        _btnExcel.Location = new Point(_btnBibtex.Left - _btnExcel.Width - 8, 26);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Surface);

        // ----- Breadcrumb: EPU HUB › Khám phá › Tra cứu NCKH chuyên sâu -----
        var segs = new (string Text, bool Bold)[]
        {
            ("EPU HUB", true), ("Khám phá", false), ("Tra cứu NCKH chuyên sâu", true)
        };
        int x = _crumbRect.X;
        for (int i = 0; i < segs.Length; i++)
        {
            var f = segs[i].Bold ? MicroBold : Micro;
            var c = i == segs.Length - 1 ? Primary : TextMuted;
            int w = (int)Gfx.Measure(g, segs[i].Text, f).Width;
            Gfx.String(g, segs[i].Text, f, c, new Rectangle(x, _crumbRect.Y, w + 8, 16), StringAlignment.Near);
            x += w + 4;
            if (i < segs.Length - 1)
            {
                Icons.Draw(g, IconId.ChevronRight, x, _crumbRect.Y + 3, 10, TextMuted);
                x += 14;
            }
        }

        // ----- Tiêu đề + mô tả -----
        Gfx.String(g, "Tra cứu & Khai phá Dữ liệu Nghiên cứu Khoa học", H2, TextPrimary,
            new Rectangle(16, 30, Width - 360, 26), StringAlignment.Near);
        Gfx.String(g, "Hệ thống truy xuất chỉ mục học thuật nội bộ EPU kết nối cơ sở dữ liệu Scopus, Web of Science & OpenAlex",
            Caption, TextMuted, new Rectangle(16, 60, Width - 360, 18), StringAlignment.Near);
    }
}

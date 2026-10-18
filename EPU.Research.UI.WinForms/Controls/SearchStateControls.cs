using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Displayed when a query yields 0 matching publications, guiding the user to reset criteria.
/// </summary>
public class EmptyResultsControl : UserControl
{
    public event EventHandler? ResetClicked;

    private readonly Label _lblTitle = new();
    private readonly Label _lblSubtitle = new();
    private readonly FlatButton _btnReset = new();

    public EmptyResultsControl()
    {
        DoubleBuffered = true;
        Dock = DockStyle.Fill;
        BackColor = Card;

        _lblTitle.Text = "Không tìm thấy ấn phẩm phù hợp";
        _lblTitle.Font = H2;
        _lblTitle.ForeColor = Primary;
        _lblTitle.AutoSize = true;

        _lblSubtitle.Text = "Không có ấn phẩm nào khớp với bộ lọc hiện tại.\nHãy thử bỏ bớt tiêu chí lọc phân vị hoặc mở rộng khoảng năm xuất bản.";
        _lblSubtitle.Font = Body;
        _lblSubtitle.ForeColor = TextSecond;
        _lblSubtitle.TextAlign = ContentAlignment.MiddleCenter;
        _lblSubtitle.AutoSize = true;

        _btnReset.Text = "Xóa toàn bộ bộ lọc";
        _btnReset.Icon = IconId.Sync;
        _btnReset.Size = new Size(184, 36);
        _btnReset.Fill = PrimaryCont;
        _btnReset.TextColor = Color.White;
        _btnReset.TextFont = SmallBd;
        _btnReset.Radius = 6;
        _btnReset.Clicked += (s, e) => ResetClicked?.Invoke(this, EventArgs.Empty);

        Controls.Add(_lblTitle);
        Controls.Add(_lblSubtitle);
        Controls.Add(_btnReset);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        int midX = Width / 2;
        int midY = Height / 2 - 40;

        _lblTitle.Location = new Point(midX - _lblTitle.Width / 2, midY + 40);
        _lblSubtitle.Location = new Point(midX - _lblSubtitle.Width / 2, _lblTitle.Bottom + 12);
        _btnReset.Location = new Point(midX - _btnReset.Width / 2, _lblSubtitle.Bottom + 20);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        int iconX = Width / 2 - 24;
        int iconY = Height / 2 - 90;
        Icons.Draw(g, IconId.Search, iconX, iconY, 48, BorderStrong);
    }
}

/// <summary>
/// Shimmer loading skeleton control rendering placeholder cards during async database fetches.
/// </summary>
public class LoadingSkeletonControl : UserControl
{
    private readonly System.Windows.Forms.Timer _pulseTimer = new();
    private float _pulsePhase = 0f;

    public LoadingSkeletonControl()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
               | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        DoubleBuffered = true;
        Dock = DockStyle.Fill;
        BackColor = Surface;

        _pulseTimer.Interval = 50;
        _pulseTimer.Tick += (s, e) =>
        {
            _pulsePhase += 0.12f;
            if (_pulsePhase > (float)Math.PI * 2) _pulsePhase -= (float)Math.PI * 2;
            Invalidate();
        };
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible) _pulseTimer.Start();
        else _pulseTimer.Stop();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        float alphaFactor = (float)(0.60 + 0.40 * Math.Sin(_pulsePhase));
        Color barColor = Blend(SurfaceLow, Border, alphaFactor);

        int cardH = 155;
        int gap = 12;
        int startY = 12;

        for (int i = 0; i < 4; i++)
        {
            int y = startY + i * (cardH + gap);
            if (y > Height) break;

            var cardRect = new Rectangle(12, y, Width - 24, cardH);
            Gfx.FillRR(g, cardRect, RadiusCard, Card);
            Gfx.DrawRR(g, cardRect, RadiusCard, Border);

            // Left accent bar placeholder
            Gfx.FillRR(g, new Rectangle(12, y, 4, cardH), 0, Border);

            // Badge placeholders
            Gfx.FillRR(g, new Rectangle(28, y + 14, 70, 18), 4, barColor);
            Gfx.FillRR(g, new Rectangle(106, y + 14, 80, 18), 4, barColor);

            // Title placeholders
            Gfx.FillRR(g, new Rectangle(28, y + 42, Math.Min(480, Width - 80), 20), 4, barColor);
            Gfx.FillRR(g, new Rectangle(28, y + 68, Math.Min(320, Width - 140), 16), 4, barColor);

            // Author & venue placeholders
            Gfx.FillRR(g, new Rectangle(28, y + 94, 240, 14), 4, barColor);

            // Footer strip placeholder
            Gfx.FillRR(g, new Rectangle(24, y + 118, Width - 48, 24), 4, SurfaceLow);
        }

        // Overlay status message
        string msg = "Đang truy xuất cơ sở dữ liệu ấn phẩm EPU...";
        var msgRect = new Rectangle(0, 0, Width, Height);
        Gfx.String(g, msg, BodyBd, PrimaryCont, msgRect, StringAlignment.Center, StringAlignment.Center);
    }
}

/// <summary>
/// Thanh tác vụ hàng loạt (Màn hình 3 — khớp thiết kế): "✓ Đã chọn N ấn phẩm trên trang này"
/// + Xuất trích dẫn APA / Xuất BibTeX / Xuất PDF Tổng quan / Bỏ chọn.
/// Chỉ hiển thị khi có ít nhất 1 ấn phẩm được tích chọn.
/// </summary>
public class BulkActionBar : EpuPanel
{
    public event EventHandler? ExportApaRequested;
    public event EventHandler? ExportBibtexRequested;
    public event EventHandler? ExportPdfRequested;
    public event EventHandler? ClearSelectionRequested;

    private readonly FlatButton _btnApa = new();
    private readonly FlatButton _btnBibtex = new();
    private readonly FlatButton _btnPdf = new();
    private readonly FlatButton _btnClear = new();
    private int _count;

    public BulkActionBar()
    {
        DoubleBuffered = true;
        Dock = DockStyle.Top;
        Height = 48;
        BackColor = InfoTint;
        Visible = false;

        _btnApa.Text = "Xuất trích dẫn APA";
        _btnApa.Icon = IconId.Quote;
        _btnApa.Size = new Size(162, 30);
        _btnApa.Fill = Primary;
        _btnApa.TextColor = Color.White;
        _btnApa.BorderColor = Primary;
        _btnApa.TextFont = SmallBd;
        _btnApa.Radius = 6;
        _btnApa.Clicked += (_, _) => ExportApaRequested?.Invoke(this, EventArgs.Empty);

        _btnBibtex.Text = "Xuất BibTeX";
        _btnBibtex.Icon = IconId.Doc;
        _btnBibtex.Size = new Size(126, 30);
        _btnBibtex.Fill = Card;
        _btnBibtex.TextColor = Primary;
        _btnBibtex.BorderColor = Border;
        _btnBibtex.TextFont = SmallBd;
        _btnBibtex.Radius = 6;
        _btnBibtex.Clicked += (_, _) => ExportBibtexRequested?.Invoke(this, EventArgs.Empty);

        _btnPdf.Text = "Xuất PDF Tổng quan";
        _btnPdf.Icon = IconId.Download;
        _btnPdf.Size = new Size(162, 30);
        _btnPdf.Fill = Card;
        _btnPdf.TextColor = Primary;
        _btnPdf.BorderColor = Border;
        _btnPdf.TextFont = SmallBd;
        _btnPdf.Radius = 6;
        _btnPdf.Clicked += (_, _) => ExportPdfRequested?.Invoke(this, EventArgs.Empty);

        _btnClear.Text = "Bỏ chọn";
        _btnClear.Size = new Size(84, 30);
        _btnClear.Fill = InfoTint;
        _btnClear.TextColor = Secondary;
        _btnClear.BorderColor = WithAlpha(Secondary, 90);
        _btnClear.TextFont = SmallBd;
        _btnClear.Radius = 6;
        _btnClear.Clicked += (_, _) => ClearSelectionRequested?.Invoke(this, EventArgs.Empty);

        Controls.Add(_btnApa);
        Controls.Add(_btnBibtex);
        Controls.Add(_btnPdf);
        Controls.Add(_btnClear);

        Resize += (_, _) => ReflowButtons();
    }

    private void ReflowButtons()
    {
        int right = Width - 14;
        _btnClear.Location = new Point(right - _btnClear.Width, 9);
        _btnPdf.Location = new Point(_btnClear.Left - _btnPdf.Width - 8, 9);
        _btnBibtex.Location = new Point(_btnPdf.Left - _btnBibtex.Width - 8, 9);
        _btnApa.Location = new Point(_btnBibtex.Left - _btnApa.Width - 8, 9);
    }

    /// <summary>Cập nhật số ấn phẩm đang chọn; ẩn/hiện thanh tương ứng.</summary>
    public void SetCount(int count)
    {
        _count = Math.Max(0, count);
        Visible = _count > 0;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(InfoTint);

        using (var pen = new Pen(WithAlpha(Info, 40), 1))
            g.DrawLine(pen, 0, Height - 1, Width, Height - 1);

        // Icon check tròn + nhãn số lượng (khớp thiết kế: "✓ Đã chọn 2 ấn phẩm trên trang này")
        Icons.Draw(g, IconId.FactCheck, 16, 15, 18, Success);
        string label = $"Đã chọn {_count} ấn phẩm trên trang này";
        Gfx.String(g, label, SmallBd, Primary, new Rectangle(42, 0, Width - 560, Height), StringAlignment.Near, StringAlignment.Center);
    }
}

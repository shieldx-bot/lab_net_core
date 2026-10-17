using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Màn hình Bảng xếp hạng Nghiên cứu MCDA &amp; Phân rã Điểm (Milestone M3).
/// Thực thi giao diện INavigatable để tiếp nhận tham số chu kỳ đánh giá hoặc khoa/bộ môn từ HomeForm.
/// </summary>
public class RankingControl : UserControl, INavigatable
{
    private readonly Label _lblTitle = new();
    private readonly Label _lblSubtitle = new();
    private readonly Label _lblParam = new();
    private readonly EpuPanel _bannerCard = new();

    public RankingControl()
    {
        Dock = DockStyle.Fill;
        BackColor = Surface;
        DoubleBuffered = true;
        Font = Body;

        _bannerCard.BackColor = Color.White;
        _bannerCard.Location = new Point(32, 28);
        _bannerCard.Size = new Size(960, 160);
        _bannerCard.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

        _lblTitle.Text = "Bảng xếp hạng Nghiên cứu Khoa học MCDA toàn trường";
        _lblTitle.Font = H2;
        _lblTitle.ForeColor = Primary;
        _lblTitle.AutoSize = true;
        _lblTitle.Location = new Point(24, 20);

        _lblSubtitle.Text = "Đánh giá xếp hạng nghiên cứu khoa học đa tiêu chí (MCDA 5 tiêu chí), Top 3 Podium và phân rã minh bạch điểm số.";
        _lblSubtitle.Font = Body;
        _lblSubtitle.ForeColor = TextSecond;
        _lblSubtitle.AutoSize = true;
        _lblSubtitle.Location = new Point(24, 60);

        _lblParam.Font = SmallBd;
        _lblParam.ForeColor = Secondary;
        _lblParam.AutoSize = true;
        _lblParam.Location = new Point(24, 100);
        _lblParam.Text = "Chu kỳ: Năm học 2025 - 2026 (Toàn trường)";

        _bannerCard.Controls.Add(_lblTitle);
        _bannerCard.Controls.Add(_lblSubtitle);
        _bannerCard.Controls.Add(_lblParam);

        Controls.Add(_bannerCard);
    }

    public virtual void OnNavigatedTo(object? parameter = null)
    {
        if (parameter is string cycle && !string.IsNullOrWhiteSpace(cycle))
        {
            _lblParam.Text = $"Chu kỳ / Bộ lọc nhận được: \"{cycle}\"";
        }
        else if (parameter is not null)
        {
            _lblParam.Text = $"Tham số điều hướng nhận được: {parameter}";
        }
        else
        {
            _lblParam.Text = "Chu kỳ: Năm học 2025 - 2026 (Toàn trường)";
        }
    }

    public virtual void OnNavigatedFrom()
    {
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var rect = new Rectangle(_bannerCard.Left - 1, _bannerCard.Top - 1, _bannerCard.Width + 1, _bannerCard.Height + 1);
        Gfx.DrawRR(g, rect, RadiusCard, Border);
    }
}

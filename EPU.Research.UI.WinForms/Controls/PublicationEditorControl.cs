using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Màn hình Trình biên soạn bài báo thông minh (Smart DOI &amp; CRediT Taxonomy) (Milestone M4).
/// Thực thi giao diện INavigatable để tiếp nhận mã DOI hoặc bài báo mẫu từ HomeForm.
/// </summary>
public class PublicationEditorControl : UserControl, INavigatable
{
    private readonly Label _lblTitle = new();
    private readonly Label _lblSubtitle = new();
    private readonly Label _lblParam = new();
    private readonly EpuPanel _bannerCard = new();

    public PublicationEditorControl()
    {
        Dock = DockStyle.Fill;
        BackColor = Surface;
        DoubleBuffered = true;
        Font = Body;

        _bannerCard.BackColor = Color.White;
        _bannerCard.Location = new Point(32, 28);
        _bannerCard.Size = new Size(960, 160);
        _bannerCard.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

        _lblTitle.Text = "Thêm bài báo Khoa học mới (Smart DOI & CRediT Taxonomy)";
        _lblTitle.Font = H2;
        _lblTitle.ForeColor = Primary;
        _lblTitle.AutoSize = true;
        _lblTitle.Location = new Point(24, 20);

        _lblSubtitle.Text = "Tự động trích xuất metadata từ Crossref qua mã DOI, phân vai trò đóng góp CRediT 14 tiêu chí và nộp thẩm định.";
        _lblSubtitle.Font = Body;
        _lblSubtitle.ForeColor = TextSecond;
        _lblSubtitle.AutoSize = true;
        _lblSubtitle.Location = new Point(24, 60);

        _lblParam.Font = SmallBd;
        _lblParam.ForeColor = Warning;
        _lblParam.AutoSize = true;
        _lblParam.Location = new Point(24, 100);
        _lblParam.Text = "Chế độ: Soạn bài báo mới [Ctrl+N]";

        _bannerCard.Controls.Add(_lblTitle);
        _bannerCard.Controls.Add(_lblSubtitle);
        _bannerCard.Controls.Add(_lblParam);

        Controls.Add(_bannerCard);
    }

    public virtual void OnNavigatedTo(object? parameter = null)
    {
        if (parameter is string doi && !string.IsNullOrWhiteSpace(doi))
        {
            _lblParam.Text = $"Mã DOI / Dữ liệu khởi tạo nhận được: \"{doi}\"";
        }
        else if (parameter is not null)
        {
            _lblParam.Text = $"Tham số điều hướng nhận được: {parameter}";
        }
        else
        {
            _lblParam.Text = "Chế độ: Soạn bài báo mới [Ctrl+N]";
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

using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EPU.Research.Application.DTOs;
using EPU.Research.Domain.Enums;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Controls;

public class PublicationCardModel
{
    public Guid PubId { get; set; }
    public string Title { get; set; } = string.Empty;
    public PublicationType PubType { get; set; }
    public string VenueName { get; set; } = string.Empty;
    public VenueQuartile? VenueQuartile { get; set; }
    public int PublicationYear { get; set; }
    public int CitationCount { get; set; }
    public PublicationStatus Status { get; set; }
    public string AuthorsBrief { get; set; } = string.Empty;

    // Extended bibliographic fields
    public string? Doi { get; set; }
    public string? Volume { get; set; }
    public string? Issue { get; set; }
    public string? Pages { get; set; }
    public decimal? ImpactFactor { get; set; }
    public string? DepartmentName { get; set; }
    public string? MainAuthor { get; set; }
    public string? CorrespondingAuthor { get; set; }

    // ----- Bổ sung khớp thiết kế screen_03 (enrich từ DemoPublicationStore) -----
    public decimal? McdaScore { get; set; }    // "MCDA: 18.40 pt"
    public bool Verified { get; set; }         // "✓ Đã xác thực P.QLKH"
    public string? ProjectCode { get; set; }   // "Mã đề tài: EPU-2023-B20"
    public string? Credit { get; set; }        // CRediT: Methodology, Software, Writing

    public static PublicationCardModel FromSummary(PublicationSummaryDto dto)
    {
        var model = new PublicationCardModel
        {
            PubId = dto.PubId,
            Title = dto.Title,
            PubType = dto.PubType,
            VenueName = dto.VenueName,
            VenueQuartile = dto.VenueQuartile,
            PublicationYear = dto.PublicationYear,
            CitationCount = dto.CitationCount,
            Status = dto.Status,
            AuthorsBrief = dto.AuthorsBrief
        };

        // Enrich from DemoPublicationStore if available
        if (DemoPublicationStore.FindRecord(dto.PubId) is { } rec)
        {
            model.Doi = rec.Doi;
            model.Volume = rec.Volume;
            model.Issue = rec.Issue;
            model.Pages = rec.Pages;
            model.DepartmentName = rec.Department;
            model.ImpactFactor = rec.ImpactFactor;
            model.MainAuthor = rec.MainAuthor;
            model.CorrespondingAuthor = rec.CorrespondingAuthor;
            model.McdaScore = rec.McdaScore;
            model.Verified = rec.Verified;
            model.ProjectCode = rec.ProjectCode;
            model.Credit = rec.Credit;
        }

        return model;
    }
}

/// <summary>
/// Publication card control displaying research publication metadata,
/// 4px left quartile border with WCAG AAA contrast, author hierarchy, and APA/BibTeX actions.
/// </summary>
public class PublicationCardControl : UserControl
{
    private PublicationCardModel _item = new();
    private bool _isTitleHovered;
    private readonly System.Windows.Forms.Timer _copyTimer = new();
    private FlatButton? _activeCopyButton;
    private string _activeCopyOriginalText = "";

    // Events
    public event EventHandler<Guid>? DetailRequested;
    public event EventHandler<string>? DoiClicked;
    public event EventHandler? SelectionChanged;   // checkbox chọn hàng loạt (Màn hình 3)
    public event EventHandler<Guid>? StarToggled;  // đánh dấu ★ quan tâm

    // Action Buttons
    private readonly FlatButton _btnDetail = new();
    private readonly FlatButton _btnApa = new();
    private readonly FlatButton _btnBibtex = new();
    private readonly FlatButton _btnDownload = new();
    private readonly FlatButton _btnStar = new();

    // ----- Trạng thái chọn hàng loạt + hover ô tích -----
    private bool _selected;
    private bool _chkHovered;
    private bool _starred;

    /// <summary>Trạng thái chọn (checkbox góc trái card) — dùng cho thanh tác vụ hàng loạt.</summary>
    public bool Selected
    {
        get => _selected;
        set
        {
            if (_selected == value) return;
            _selected = value;
            Invalidate();
        }
    }

    public bool Starred => _starred;

    /// <summary>Khóa chính của ấn phẩm đang hiển thị (dùng cho bulk export).</summary>
    public Guid PubId => _item.PubId;

    private Rectangle CheckboxRect => new(18, 13, 16, 16);

    public PublicationCardControl()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
               | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        DoubleBuffered = true;
        BackColor = Card;
        Height = 168;
        Dock = DockStyle.Top;
        Margin = new Padding(0, 0, 0, 12);
        Padding = new Padding(16, 12, 16, 12);

        _copyTimer.Interval = 1800;
        _copyTimer.Tick += (s, e) =>
        {
            _copyTimer.Stop();
            if (_activeCopyButton != null)
            {
                _activeCopyButton.Text = _activeCopyOriginalText;
                _activeCopyButton.Fill = Card;
                _activeCopyButton.TextColor = TextSecond;
                _activeCopyButton.BorderColor = Border;
                _activeCopyButton = null;
            }
        };

        InitializeActionButtons();
    }

    private void InitializeActionButtons()
    {
        _btnDetail.Text = "Chi tiết";
        _btnDetail.Icon = IconId.Eye;
        _btnDetail.Size = new Size(84, 28);
        _btnDetail.Fill = Card;
        _btnDetail.TextColor = Primary;
        _btnDetail.BorderColor = Border;
        _btnDetail.TextFont = SmallBd;
        _btnDetail.Radius = 6;
        _btnDetail.Clicked += (s, e) => DetailRequested?.Invoke(this, _item.PubId);

        _btnApa.Text = "APA 7th";
        _btnApa.Icon = IconId.Copy;
        _btnApa.Size = new Size(88, 28);
        _btnApa.Fill = Card;
        _btnApa.TextColor = TextSecond;
        _btnApa.BorderColor = Border;
        _btnApa.TextFont = Small;
        _btnApa.Radius = 6;
        _btnApa.Clicked += (s, e) => CopyCitation(FormatApa7th(), _btnApa, "APA 7th");

        _btnBibtex.Text = "BibTeX";
        _btnBibtex.Icon = IconId.Doc;
        _btnBibtex.Size = new Size(80, 28);
        _btnBibtex.Fill = Card;
        _btnBibtex.TextColor = TextSecond;
        _btnBibtex.BorderColor = Border;
        _btnBibtex.TextFont = Small;
        _btnBibtex.Radius = 6;
        _btnBibtex.Clicked += (s, e) => CopyCitation(FormatBibTeX(), _btnBibtex, "BibTeX");

        // ----- Nút icon-only: tải BibTeX + đánh dấu ★ (khớp hàng nút của thiết kế) -----
        _btnDownload.Icon = IconId.Download;
        _btnDownload.Size = new Size(34, 28);
        _btnDownload.Fill = Card;
        _btnDownload.TextColor = TextSecond;
        _btnDownload.BorderColor = Border;
        _btnDownload.Radius = 6;
        _btnDownload.Clicked += (s, e) => CopyCitation(FormatBibTeX(), _btnDownload, "↓");

        _btnStar.Icon = IconId.Star;
        _btnStar.Size = new Size(34, 28);
        _btnStar.Fill = Card;
        _btnStar.TextColor = TextSecond;
        _btnStar.BorderColor = Border;
        _btnStar.Radius = 6;
        _btnStar.Clicked += (s, e) =>
        {
            _starred = !_starred;
            _btnStar.TextColor = _starred ? Gold : TextSecond;
            _btnStar.Fill = _starred ? GoldTint : Card;
            _btnStar.BorderColor = _starred ? Gold : Border;
            _btnStar.Invalidate();
            StarToggled?.Invoke(this, _item.PubId);
        };

        Controls.Add(_btnDetail);
        Controls.Add(_btnApa);
        Controls.Add(_btnBibtex);
        Controls.Add(_btnDownload);
        Controls.Add(_btnStar);
    }

    public void Bind(PublicationCardModel item)
    {
        _item = item;
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        // Position action buttons at bottom-right
        int y = Height - 36;
        int right = Width - 16;

        _btnStar.Location = new Point(right - _btnStar.Width, y);
        _btnDownload.Location = new Point(_btnStar.Left - _btnDownload.Width - 4, y);
        _btnBibtex.Location = new Point(_btnDownload.Left - _btnBibtex.Width - 6, y);
        _btnApa.Location = new Point(_btnBibtex.Left - _btnApa.Width - 6, y);
        _btnDetail.Location = new Point(_btnApa.Left - _btnDetail.Width - 6, y);
    }

    public Color GetQuartileColor() => _item.VenueQuartile switch
    {
        VenueQuartile.Q1 => BadgeQ1,
        VenueQuartile.Q2 => BadgeQ2,
        VenueQuartile.Q3 => BadgeQ3,
        VenueQuartile.Q4 => BadgeQ4,
        _ => BorderStrong
    };

    private (string glyph, string text) GetQuartileInfo() => _item.VenueQuartile switch
    {
        VenueQuartile.Q1 => ("⯁", "Q1 - Top 5%"),
        VenueQuartile.Q2 => ("★", "Q2"),
        VenueQuartile.Q3 => ("●", "Q3"),
        VenueQuartile.Q4 => ("■", "Q4"),
        _ => ("", "Trong nước")
    };

    private string GetPubTypeName() => _item.PubType switch
    {
        PublicationType.JournalArticle => "Tạp chí Quốc tế",
        PublicationType.ConferencePaper => "Bài báo Hội nghị",
        PublicationType.Book => "Sách chuyên khảo",
        PublicationType.BookChapter => "Chương sách",
        PublicationType.Thesis => "Luận án / Luận văn",
        PublicationType.TechnicalReport => "Báo cáo Kỹ thuật",
        _ => "Công bố KH"
    };

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        bool inChk = CheckboxRect.Contains(e.Location);
        if (inChk != _chkHovered)
        {
            _chkHovered = inChk;
            Invalidate(CheckboxRect);
        }

        var titleRect = GetTitleRectangle();
        bool hovered = titleRect.Contains(e.Location);
        if (hovered != _isTitleHovered)
        {
            _isTitleHovered = hovered;
            Cursor = _isTitleHovered || inChk ? Cursors.Hand : Cursors.Default;
            Invalidate(titleRect);
        }
        else if (inChk)
        {
            Cursor = Cursors.Hand;
        }

        var doiRect = GetDoiRectangle();
        if (doiRect.Contains(e.Location) && !string.IsNullOrEmpty(_item.Doi))
        {
            Cursor = Cursors.Hand;
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_isTitleHovered)
        {
            _isTitleHovered = false;
            Cursor = Cursors.Default;
            Invalidate(GetTitleRectangle());
        }
        if (_chkHovered)
        {
            _chkHovered = false;
            Invalidate(CheckboxRect);
        }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (CheckboxRect.Contains(e.Location))
        {
            _selected = !_selected;
            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
        else if (GetTitleRectangle().Contains(e.Location))
        {
            DetailRequested?.Invoke(this, _item.PubId);
        }
        else if (GetDoiRectangle().Contains(e.Location) && !string.IsNullOrEmpty(_item.Doi))
        {
            string url = $"https://doi.org/{_item.Doi}";
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch
            {
                Clipboard.SetText(url);
            }
            DoiClicked?.Invoke(this, _item.Doi);
        }
    }

    private Rectangle GetTitleRectangle() => new(18, 38, Width - 36, 26);
    private Rectangle GetDoiRectangle() => new(18, Height - 38, 180, 24);

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        var bounds = new Rectangle(0, 0, Width - 1, Height - 1);

        // 1. Draw Card Background & Rounded Border (tint InfoTint khi được chọn)
        var fill = _selected ? Blend(Card, Info, 0.07f) : Card;
        Gfx.FillRR(g, bounds, RadiusCard, fill);
        Gfx.DrawRR(g, bounds, RadiusCard, _selected ? Primary : Border);

        // 2. Left Accent Border (Quartile indicator 4px wide)
        Color qColor = GetQuartileColor();
        using (var accentBrush = new SolidBrush(qColor))
        {
            int rad = RadiusCard;
            using var path = new GraphicsPath();
            path.AddArc(0, 0, rad * 2, rad * 2, 180, 90);
            path.AddLine(rad, 0, 4, 0);
            path.AddLine(4, Height - 1, rad, Height - 1);
            path.AddArc(0, Height - 1 - rad * 2, rad * 2, rad * 2, 90, 90);
            path.CloseFigure();
            g.FillPath(accentBrush, path);
            g.FillRectangle(accentBrush, 0, rad, 4, Height - rad * 2);
        }

        // 3. Checkbox chọn hàng loạt (góc trái — thiết kế screen_03)
        var chk = CheckboxRect;
        Gfx.FillRR(g, chk, 4, _selected ? Primary : (_chkHovered ? SurfaceAlt : Card));
        Gfx.DrawRR(g, chk, 4, _selected ? Primary : (_chkHovered ? PrimaryCont : BorderStrong));
        if (_selected)
        {
            using var tick = new Pen(Color.White, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLine(tick, chk.X + 4, chk.Y + 8, chk.X + 7, chk.Y + 11);
            g.DrawLine(tick, chk.X + 7, chk.Y + 11, chk.X + 12, chk.Y + 5);
        }

        // 4. Top Metadata Badges (Y = 12)
        int curX = 44;
        int badgeY = 12;

        // Quartile Badge
        var (glyph, qText) = GetQuartileInfo();
        string fullQBadge = string.IsNullOrEmpty(glyph) ? qText : $"{glyph} {qText}";
        int qBadgeW = (int)Gfx.Measure(g, fullQBadge, SmallBd).Width + 14;
        var qBadgeRect = new Rectangle(curX, badgeY, qBadgeW, 20);
        Gfx.FillRR(g, qBadgeRect, 4, qColor);
        Gfx.String(g, fullQBadge, SmallBd, Color.White, qBadgeRect, StringAlignment.Center);
        curX += qBadgeW + 6;

        // Indexing Badge
        string idxText = _item.VenueQuartile != null && _item.VenueQuartile != VenueQuartile.NA ? "Scopus / ISI" : "Nội bộ EPU";
        int idxW = (int)Gfx.Measure(g, idxText, SmallBd).Width + 12;
        var idxRect = new Rectangle(curX, badgeY, idxW, 20);
        Gfx.FillRR(g, idxRect, 4, SurfaceLow);
        Gfx.String(g, idxText, SmallBd, TextPrimary, idxRect, StringAlignment.Center);
        curX += idxW + 6;

        // PubType Badge
        string typeText = GetPubTypeName();
        int typeW = (int)Gfx.Measure(g, typeText, Small).Width + 12;
        var typeRect = new Rectangle(curX, badgeY, typeW, 20);
        Gfx.FillRR(g, typeRect, 4, SurfaceAlt);
        Gfx.String(g, typeText, Small, TextSecond, typeRect, StringAlignment.Center);
        curX += typeW + 6;

        // Impact Factor badge (if available)
        if (_item.ImpactFactor.HasValue && _item.ImpactFactor.Value > 0)
        {
            string ifText = $"IF: {_item.ImpactFactor.Value:0.0}";
            int ifW = (int)Gfx.Measure(g, ifText, SmallBd).Width + 10;
            var ifRect = new Rectangle(curX, badgeY, ifW, 20);
            Gfx.FillRR(g, ifRect, 4, WithAlpha(BadgeQ1, 25));
            Gfx.String(g, ifText, SmallBd, BadgeQ1, ifRect, StringAlignment.Center);
            curX += ifW + 6;
        }

        // MCDA score pill (thiết kế screen_03: "MCDA: 18.40 pt")
        if (_item.McdaScore.HasValue)
        {
            string mcdaText = $"MCDA: {_item.McdaScore.Value:0.00} pt";
            int mcdaW = (int)Gfx.Measure(g, mcdaText, SmallBd).Width + 10;
            var mcdaRect = new Rectangle(curX, badgeY, mcdaW, 20);
            Gfx.FillRR(g, mcdaRect, 4, InfoTint);
            Gfx.String(g, mcdaText, SmallBd, Info, mcdaRect, StringAlignment.Center);
            curX += mcdaW + 6;
        }

        // Affiliation department (Right-aligned)
        if (!string.IsNullOrEmpty(_item.DepartmentName))
        {
            var deptRect = new Rectangle(Width - 240, badgeY, 224, 20);
            Gfx.String(g, _item.DepartmentName, Small, TextMuted, deptRect, StringAlignment.Far);
        }

        // 4. Title (Y = 38)
        var titleColor = _isTitleHovered ? Secondary : PrimaryCont;
        var titleFont = _isTitleHovered ? new Font(Title, FontStyle.Bold | FontStyle.Underline) : Title;
        var titleRect = GetTitleRectangle();
        Gfx.String(g, _item.Title, titleFont, titleColor, titleRect, StringAlignment.Near, StringAlignment.Near);
        if (_isTitleHovered && titleFont != Title) titleFont.Dispose();

        // 5. Authors Brief Row (Y = 68)
        int authorY = 68;
        Icons.Draw(g, IconId.Person, 18, authorY + 1, 14, BadgeQ2);

        string authors = string.IsNullOrWhiteSpace(_item.AuthorsBrief) ? "Chưa cập nhật tác giả" : _item.AuthorsBrief;
        var authorRect = new Rectangle(38, authorY, Width - 56, 18);
        Gfx.String(g, authors, Small, TextBody, authorRect, StringAlignment.Near);

        // 6. Bibliographic Info Row (Y = 92)
        int bibY = 92;
        string venue = string.IsNullOrWhiteSpace(_item.VenueName) ? "Tạp chí Khoa học" : _item.VenueName;
        string volIssue = "";
        if (!string.IsNullOrEmpty(_item.Volume)) volIssue += $"Vol: {_item.Volume} ";
        if (!string.IsNullOrEmpty(_item.Issue)) volIssue += $"Số: {_item.Issue} ";
        if (!string.IsNullOrEmpty(_item.Pages)) volIssue += $"Tr: {_item.Pages}";

        string bibLine = $"{venue}  •  Năm: {_item.PublicationYear}  {(string.IsNullOrEmpty(volIssue) ? "" : "•  " + volIssue)}";
        if (!string.IsNullOrWhiteSpace(_item.ProjectCode)) bibLine += $"  •  Mã đề tài: {_item.ProjectCode}";
        if (!string.IsNullOrWhiteSpace(_item.Credit)) bibLine += $"  •  CRediT: {_item.Credit}";
        var bibRect = new Rectangle(18, bibY, Width - 36, 18);
        Gfx.String(g, bibLine, Small, TextSecond, bibRect, StringAlignment.Near);

        // 7. Footer Strip (Y = Height - 40, Height = 32)
        int footY = Height - 38;
        var footRect = new Rectangle(12, footY, Width - 270, 30);
        Gfx.FillRR(g, footRect, 6, SurfaceLow);

        // DOI
        int fX = 20;
        if (!string.IsNullOrEmpty(_item.Doi))
        {
            Icons.Draw(g, IconId.Link, fX, footY + 8, 14, Info);
            fX += 18;
            string doiStr = $"DOI: {_item.Doi}";
            int doiW = (int)Gfx.Measure(g, doiStr, SmallBd).Width + 8;
            var doiBox = new Rectangle(fX, footY, doiW, 30);
            Gfx.String(g, doiStr, SmallBd, Info, doiBox, StringAlignment.Near);
            fX += doiW + 8;

            // Separator
            Gfx.String(g, "|", Small, TextMuted, new Rectangle(fX, footY, 10, 30), StringAlignment.Center);
            fX += 14;
        }

        // Citations
        Icons.Draw(g, IconId.Quote, fX, footY + 8, 14, BadgeQ2);
        fX += 18;
        string citText = $"{_item.CitationCount} Trích dẫn";
        int citW = (int)Gfx.Measure(g, citText, SmallBd).Width + 8;
        Gfx.String(g, citText, SmallBd, TextPrimary, new Rectangle(fX, footY, citW, 30), StringAlignment.Near);
        fX += citW + 8;

        // Separator
        Gfx.String(g, "|", Small, TextMuted, new Rectangle(fX, footY, 10, 30), StringAlignment.Center);
        fX += 14;

        // Approval Status (khớp thiết kế: "✓ Đã xác thực P.QLKH" cho bản ghi đã thẩm định)
        var (statusText, statusColor) = _item.Verified
            ? ("✓ Đã xác thực P.QLKH", Success)
            : _item.Status switch
            {
                PublicationStatus.Published => ("✓ Đã phê duyệt (P.QLKH)", Success),
                PublicationStatus.Pending => ("⏳ Chờ thẩm định", Warning),
                PublicationStatus.Rejected => ("✗ Bị từ chối", Error),
                _ => ("Đã lưu", TextMuted)
            };
        int statW = (int)Gfx.Measure(g, statusText, SmallBd).Width + 12;
        Gfx.String(g, statusText, SmallBd, statusColor, new Rectangle(fX, footY, statW, 30), StringAlignment.Near);
    }

    private void CopyCitation(string text, FlatButton btn, string originalText)
    {
        try
        {
            Clipboard.SetText(text);
        }
        catch
        {
            // Fallback for temporary clipboard locks
        }

        _activeCopyButton = btn;
        _activeCopyOriginalText = originalText;
        btn.Text = "✓ Đã chép";
        btn.Fill = SuccessTint;
        btn.TextColor = Success;
        btn.BorderColor = Success;
        _copyTimer.Stop();
        _copyTimer.Start();
    }

    public string FormatApa7th()
    {
        return CitationFormatter.FormatApa(
            _item.Title,
            _item.VenueName,
            _item.PublicationYear,
            _item.AuthorsBrief,
            _item.Volume,
            _item.Issue,
            _item.Pages,
            _item.Doi,
            _item.PubId);
    }

    public string FormatBibTeX()
    {
        return CitationFormatter.FormatBibTeX(
            _item.PubId,
            _item.Title,
            _item.VenueName,
            _item.PublicationYear,
            _item.AuthorsBrief,
            _item.Volume,
            _item.Issue,
            _item.Pages,
            _item.Doi);
    }
}

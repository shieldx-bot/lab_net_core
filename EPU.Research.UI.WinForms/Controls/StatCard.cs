using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Data;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Thẻ chỉ số tổng quan: tiêu đề in hoa, số liệu lớn, icon ô vuông tint góc phải,
/// chân thẻ thay đổi theo loại (delta tăng trưởng / 4 badge Q / index / nhóm NC).
/// </summary>
public class StatCard : EpuPanel
{
    private readonly StatItem _d;
    public StatCard(StatItem d) { _d = d; Height = 122; BackColor = Color.White; }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.White);
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        Gfx.DrawRR(g, r, RadiusCard, Border);

        // Tiêu đề in hoa
        Gfx.String(g, _d.Title.ToUpperInvariant(), MicroBold, TextSecond,
            new Rectangle(18, 14, Width - 80, 16), StringAlignment.Near);

        // Icon ô vuông tint góc phải
        var ib = new Rectangle(Width - 52, 14, 34, 34);
        Gfx.FillRR(g, ib, 8, _d.IconTint);
        Icons.Draw(g, _d.Icon, ib.X + 8, ib.Y + 8, 18, _d.IconColor);

        // Số liệu lớn
        Gfx.String(g, _d.Value, StatNum, TextPrimary, new Rectangle(18, 34, Width - 70, 36), StringAlignment.Near);

        // Chân thẻ theo loại
        int fy = Height - 34;
        switch (_d.Footer)
        {
            case StatFooterKind.Delta:
                {
                    var c = _d.DeltaGood ? Success : Secondary;
                    // mũi tên lên nhỏ
                    using var p = new Pen(c, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                    var arrow = new PointF[] { new(16, fy + 12), new(20, fy + 7), new(24, fy + 12) };
                    g.DrawLines(p, arrow);
                    g.DrawLine(p, 20, fy + 8, 20, fy + 15);
                    Gfx.String(g, _d.DeltaText, SmallBd, c, new Rectangle(32, fy, Width - 44, 24), StringAlignment.Near);
                    break;
                }
            case StatFooterKind.Quartiles:
                {
                    int x = 16;
                    var colors = new[] { BadgeQ1, BadgeQ2, BadgeQ3, BadgeQ4 };
                    for (int i = 0; i < _d.Quartiles.Length; i++)
                    {
                        var (label, count) = _d.Quartiles[i];
                        string t = $"{label}: {count}";
                        int w = (int)Gfx.Measure(g, t, MicroBold).Width + 14;
                        var br = new Rectangle(x, fy + 2, w, 18);
                        Gfx.FillRR(g, br, 4, colors[i]);
                        Gfx.String(g, t, MicroBold, Color.White, br, StringAlignment.Center);
                        x += w + 6;
                    }
                    break;
                }
            case StatFooterKind.Indexes:
                {
                    int x = 16;
                    foreach (var (label, value) in _d.Indexes)
                    {
                        string t = $"{label} {value}";
                        int w = (int)Gfx.Measure(g, t, SmallBd).Width + 18;
                        var br = new Rectangle(x, fy, w, 22);
                        Gfx.FillRR(g, br, 4, SurfaceAlt);
                        Gfx.String(g, t, SmallBd, TextSecond, br, StringAlignment.Center);
                        x += w + 8;
                    }
                    break;
                }
            case StatFooterKind.Groups:
                {
                    Icons.Draw(g, IconId.Flask, 16, fy + 3, 15, TextMuted);
                    Gfx.String(g, _d.DeltaText, Small, TextSecond, new Rectangle(38, fy, Width - 50, 24), StringAlignment.Near);
                    break;
                }
        }
    }
}

/// <summary>
/// Thẻ ấn phẩm: badge hạng Q, lĩnh vực + năm, chip điểm nhấn (IF / đề tài),
/// tiêu đề, tác giả, dòng tạp chí + DOI/ISSN + trích dẫn, nút APA/BibTeX &amp; Xem chi tiết.
/// </summary>
public class PublicationCard : EpuPanel
{
    private readonly PublicationItem _d;
    private readonly FlatButton _cta;
    private readonly FlatButton _detail;
    private bool _btnHot; // hover trên vùng 2 nút

    public event Action<string>? Hint;
    /// <summary>Yêu cầu mở chi tiết: tham số là mã DOI/ISSN để trang Tra cứu lọc đúng ấn phẩm.</summary>
    public event Action<string>? DetailRequested;
    private void OnHint(string s) => Hint?.Invoke(s);

    public PublicationItem Item => _d;

    public PublicationCard(PublicationItem d)
    {
        _d = d;
        _cta = new FlatButton
        {
            Text = "APA / BibTeX", Icon = IconId.Copy, TextFont = SmallBd,
            Fill = Color.White, BorderColor = Border, TextColor = TextSecond,
            Size = new Size(124, 30)
        };
        _detail = new FlatButton
        {
            Text = "Xem chi tiết", Icon = IconId.Eye, TextFont = SmallBd,
            Fill = Primary, TextColor = Color.White, Size = new Size(112, 30)
        };
        _cta.Clicked += (_, __) => ShowCitationMenu();
        _detail.Clicked += (_, __) => DetailRequested?.Invoke(_d.IdValue);
        Controls.Add(_cta);
        Controls.Add(_detail);

        Height = 148;
        BackColor = Color.White;
    }

    /// <summary>Menu chọn định dạng trích dẫn rồi chép vào clipboard.</summary>
    private void ShowCitationMenu()
    {
        var authors = $"{_d.AuthorMain}, {_d.AuthorCo}";
        var m = System.Text.RegularExpressions.Regex.Match(_d.YearLabel, @"\d{4}");
        int year = m.Success ? int.Parse(m.Value) : DateTime.Now.Year;
        string? doi = _d.IdLabel.StartsWith("DOI") ? _d.IdValue : null;

        var menu = new ContextMenuStrip();
        menu.Items.Add("Sao chép APA 7th", null, (_, __) => CopyText(CitationFormatter.FormatApa(_d.Title, _d.Venue, year, authors, doi: doi), "APA 7th"));
        menu.Items.Add("Sao chép BibTeX", null, (_, __) => CopyText(CitationFormatter.FormatBibTeX(Guid.NewGuid(), _d.Title, _d.Venue, year, authors, doi: doi), "BibTeX"));
        menu.Show(_cta, new Point(0, _cta.Height));
    }

    private void CopyText(string text, string kind)
    {
        try { Clipboard.SetText(text); OnHint($"Đã sao chép trích dẫn {kind} vào clipboard"); }
        catch { OnHint("Không truy cập được clipboard, thử lại sau"); }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (_cta == null || _detail == null) return;
        _cta.Location = new Point(Width - 124 - 16, Height - 40);
        _detail.Location = new Point(Width - 112 - 16 - 124 - 10, Height - 40);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_cta == null || _detail == null) return;
        bool hot = _cta.Bounds.Contains(e.Location) || _detail.Bounds.Contains(e.Location);
        if (hot != _btnHot) { _btnHot = hot; Invalidate(); }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.White);
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        Gfx.DrawRR(g, r, RadiusCard, Border);

        // Thanh accent mép trái
        var accent = new Rectangle(0, 10, 4, Height - 20);
        using (var ap = new GraphicsPath())
        {
            int rad = 2;
            ap.AddArc(accent.X, accent.Y, rad * 2, rad * 2, 90, 180);
            ap.AddArc(accent.Right - rad * 2, accent.Y, rad * 2, rad * 2, 270, 90);
            ap.AddArc(accent.Right - rad * 2, accent.Bottom - rad * 2, rad * 2, rad * 2, 0, 90);
            ap.AddArc(accent.X, accent.Bottom - rad * 2, rad * 2, rad * 2, 90, 90);
            ap.CloseFigure();
            using var ab = new SolidBrush(_d.Accent);
            g.FillPath(ab, ap);
        }

        // Hàng 1: badge Q + lĩnh vực + năm + chip điểm nhấn (bên phải)
        int bw = (int)Gfx.Measure(g, _d.Badge, MicroBold).Width + 16;
        var badge = new Rectangle(18, 14, bw, 20);
        Gfx.FillRR(g, badge, 4, _d.BadgeColor);
        Gfx.String(g, _d.Badge, MicroBold, Color.White, badge, StringAlignment.Center);

        int x = badge.Right + 12;
        Gfx.String(g, _d.Category, SmallBd, TextSecond, new Rectangle(x, 13, 210, 22), StringAlignment.Near);
        x += Math.Min(210, (int)Gfx.Measure(g, _d.Category, SmallBd).Width) + 12;
        Gfx.String(g, _d.YearLabel, Caption, TextMuted, new Rectangle(x, 13, 190, 22), StringAlignment.Near);

        // Chip điểm nhấn phải (icon + chữ tint)
        string flag = _d.FlagText;
        int fw = (int)Gfx.Measure(g, flag, SmallBd).Width + 46;
        var fr = new Rectangle(Width - fw - 18, 12, fw, 24);
        Gfx.FillRR(g, fr, 5, _d.FlagTint);
        Icons.Draw(g, _d.FlagIcon, fr.X + 10, fr.Y + 5, 14, _d.FlagColor);
        Gfx.String(g, flag, SmallBd, _d.FlagColor, new Rectangle(fr.X + 30, fr.Y, fr.Width - 34, fr.Height), StringAlignment.Near);

        // Hàng 2: tiêu đề (1 dòng, ellipsis)
        Gfx.String(g, _d.Title, Title, TextPrimary, new Rectangle(18, 42, Width - 36, 24), StringAlignment.Near);

        // Hàng 3: tác giả
        Icons.Draw(g, IconId.Group, 18, 71, 14, TextMuted);
        int ax = 40;
        Gfx.String(g, "Tác giả:", Caption, TextMuted, new Rectangle(ax, 69, 52, 20), StringAlignment.Near);
        ax += 56;
        int mainW = (int)Gfx.Measure(g, _d.AuthorMain, CaptionBd).Width;
        Gfx.String(g, _d.AuthorMain, CaptionBd, TextBody, new Rectangle(ax, 69, mainW + 2, 20), StringAlignment.Near);
        ax += mainW + 6;
        Gfx.String(g, ", " + _d.AuthorCo, Caption, TextSecond, new Rectangle(ax, 69, Width - ax - 18, 20), StringAlignment.Near);

        // Hàng 4: tạp chí + DOI/ISSN + trích dẫn
        int by = 96;
        Icons.Draw(g, IconId.Book, 18, by + 2, 15, TextMuted);
        int vx = 42;
        int venueW = (int)Gfx.Measure(g, _d.Venue, SmallBd).Width;
        Gfx.String(g, _d.Venue, SmallBd, TextBody, new Rectangle(vx, by, venueW + 2, 20), StringAlignment.Near);
        vx += venueW + 14;
        string id = $"{_d.IdLabel} {_d.IdValue}";
        Gfx.String(g, id, Caption, TextMuted, new Rectangle(vx, by + 1, 260, 20), StringAlignment.Near);
        vx += Math.Min(260, (int)Gfx.Measure(g, id, Caption).Width) + 14;
        Icons.Draw(g, IconId.Quote, vx, by + 2, 14, Success);
        Gfx.String(g, $"{_d.Citations} trích dẫn", CaptionBd, Success, new Rectangle(vx + 22, by + 1, 120, 20), StringAlignment.Near);
    }
}

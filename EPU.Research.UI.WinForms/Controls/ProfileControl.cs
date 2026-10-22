using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Data;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// MÀN HÌNH 7 — Hồ sơ Nhà khoa học &amp; Năng lực Học thuật
/// (screen_07_researcher_profile). Ghép các khối custom-paint: header tác vụ
/// (Cập nhật lý lịch / Xuất CV / Khai báo ấn phẩm), hero định danh + card
/// xếp hạng &amp; chỉ tiêu hướng dẫn, 4 stat card, biểu đồ xu hướng công bố -
/// trích dẫn, cơ cấu điểm MCDA 5 tiêu chí, danh sách ấn phẩm có lọc/phân trang
/// và 3 card phụ (nhóm Lab, đề tài chủ trì, SHTT &amp; giải thưởng).
/// Modal chỉnh sửa lý lịch (screen_07_profile_edit_modal) mở từ nút
/// "Cập nhật lý lịch" — FR-USER-03, FR-STUD-01.
/// </summary>
public class ProfileControl : UserControl, INavigatable
{
    private readonly EpuPanel _scroll = new() { AutoScroll = true, BackColor = Surface };
    private readonly ProfileHeaderBlock _header = new();
    private readonly ProfileHeroBlock _hero = new();
    private readonly RankQuotaCard _rank = new();
    private readonly StatCard[] _stats;
    private readonly TrendChartCard _chart = new();
    private readonly McdaCriteriaCard _mcda = new();
    private readonly ProfilePubBlock _pubs = new();
    private readonly TeamCard _team = new();
    private readonly ProjectCard _projects = new();
    private readonly IpAwardCard _ip = new();

    /// <summary>Gợi ý trạng thái cho StatusBar của HomeForm.</summary>
    public event EventHandler<string>? StatusHint;

    /// <summary>"Khai báo ấn phẩm mới" → HomeForm chuyển sang Trình biên soạn (Màn hình 5).</summary>
    public event Action? NewPubRequested;

    /// <summary>Click "Chi tiết" trên danh sách ấn phẩm → HomeForm chuyển sang Hồ sơ ấn phẩm (Màn hình 4).
    /// Tham số: mã định danh ấn phẩm (DOI hoặc mã hồ sơ PUB-...).</summary>
    public event EventHandler<string>? PublicationDetailRequested;

    public ProfileControl()
    {
        Dock = DockStyle.Fill;
        BackColor = Surface;
        DoubleBuffered = true;
        Font = Body;

        _stats = BuildStatItems().Select(s => new StatCard(s)).ToArray();

        BuildLayout();
        WireEvents();
    }

    // ------------------------------------------------------------------
    // Dựng bố cục & sự kiện
    // ------------------------------------------------------------------
    private void BuildLayout()
    {
        _scroll.Dock = DockStyle.Fill;
        _scroll.Controls.Add(_ip);
        _scroll.Controls.Add(_projects);
        _scroll.Controls.Add(_team);
        _scroll.Controls.Add(_pubs);
        _scroll.Controls.Add(_mcda);
        _scroll.Controls.Add(_chart);
        foreach (var s in _stats) _scroll.Controls.Add(s);
        _scroll.Controls.Add(_rank);
        _scroll.Controls.Add(_hero);
        _scroll.Controls.Add(_header);
        Controls.Add(_scroll);
    }

    private void WireEvents()
    {
        _header.Hint += h => StatusHint?.Invoke(this, h);
        _header.EditRequested += OpenEditModal;
        _header.ExportRequested += () => StatusHint?.Invoke(this,
            "Xuất CV / Báo cáo hồ sơ PDF (QR & Ký số) — FR-REPORT-02");
        _header.NewPubRequested += () =>
        {
            StatusHint?.Invoke(this, "Mở Trình biên soạn ấn phẩm thông minh — FR-PUB-01 (Ctrl+N)");
            NewPubRequested?.Invoke();
        };

        _hero.Hint += h => StatusHint?.Invoke(this, h);
        _rank.Hint += h => StatusHint?.Invoke(this, h);
        _rank.RegisterClicked += () => StatusHint?.Invoke(this,
            "Đăng ký hướng dẫn NCKH — FR-STUD-01: chỉ tiêu được cập nhật realtime lên Cổng SV Đăng ký");
        _chart.Hint += h => StatusHint?.Invoke(this, h);
        _mcda.Hint += h => StatusHint?.Invoke(this, h);
        _pubs.Hint += h => StatusHint?.Invoke(this, h);
        _pubs.DetailRequested += id =>
        {
            StatusHint?.Invoke(this, $"Mở Hồ sơ ấn phẩm chi tiết — {id} (FR-PUB-05/06)");
            PublicationDetailRequested?.Invoke(this, id);
        };
        _team.Hint += h => StatusHint?.Invoke(this, h);
        _projects.Hint += h => StatusHint?.Invoke(this, h);
        _ip.Hint += h => StatusHint?.Invoke(this, h);

        _scroll.Resize += (_, _) => Reflow();
        Resize += (_, _) => Reflow();
    }

    /// <summary>Mở modal Chỉnh sửa lý lịch khoa học (screen_07b) và áp dụng thay đổi.</summary>
    private void OpenEditModal()
    {
        StatusHint?.Invoke(this,
            "Chỉnh sửa lý lịch khoa học & thiết lập chỉ tiêu hướng dẫn — FR-USER-03 // FR-STUD-01");
        using var dlg = new ProfileEditDialog(DemoProfileData.EditModel);
        dlg.Hint += h => StatusHint?.Invoke(this, h);
        dlg.Saved += _ =>
        {
            _hero.RefreshFromModel();
            _rank.RefreshFromModel();
            StatusHint?.Invoke(this,
                "Hồ sơ đã được lưu thành công! Đã đồng bộ lại chỉ tiêu đồ án và mã định danh lên CSDL.");
        };
        dlg.ShowDialog(FindForm());
    }

    /// <summary>4 stat card hàng ngang dưới hero (tái dùng StatCard của Trang chủ).</summary>
    private static List<StatItem> BuildStatItems() => new()
    {
        new StatItem
        {
            Title = "Tổng Điểm MCDA Tích Lũy", Value = "312.80",
            Icon = IconId.Trophy, IconColor = Gold, IconTint = GoldTint,
            Footer = StatFooterKind.Delta, DeltaText = "Kỳ này: 94.85 (Top 1%) • +18.4% YoY", DeltaGood = true
        },
        new StatItem
        {
            Title = "Chỉ số H-Index & i10-Index", Value = "14 / 18",
            Icon = IconId.Chart, IconColor = Info, IconTint = InfoTint,
            Footer = StatFooterKind.Indexes,
            Indexes = new[] { ("H:", "14"), ("i10:", "18"), ("Đồng bộ:", "Scopus & Scholar") }
        },
        new StatItem
        {
            Title = "Tổng Ấn Phẩm Khoa Học", Value = "24",
            Icon = IconId.Book, IconColor = Purple, IconTint = PurpleTint,
            Footer = StatFooterKind.Quartiles,
            Quartiles = new[] { ("Q1", 8), ("Q2", 6), ("Q3", 3), ("Q4", 1) }
        },
        new StatItem
        {
            Title = "Tổng Lượt Trích Dẫn", Value = "486",
            Icon = IconId.Quote, IconColor = Secondary, IconTint = ErrorCont,
            Footer = StatFooterKind.Delta, DeltaText = "12 tháng gần nhất: +86 lượt mới", DeltaGood = true
        }
    };

    // ------------------------------------------------------------------
    // Bố cục responsive (giống RankingControl)
    // ------------------------------------------------------------------
    private void Reflow()
    {
        if (!_scroll.Visible || _scroll.ClientSize.Width <= 0) return;

        int w = _scroll.ClientSize.Width;
        int cw = Math.Max(1180, Math.Min(1480, w - 2 * ContentPad));
        int x = ContentPad + Math.Max(0, (w - 2 * ContentPad - cw) / 2);
        int y = 12;
        int gap = 16;

        _header.Location = new Point(x, y);
        _header.Size = new Size(cw, ProfileHeaderBlock.BlockH);
        y += _header.Height + 6;

        // Hero + card xếp hạng (phải 404px)
        int rankW = 404;
        int heroW = cw - rankW - gap;
        int heroH = ProfileHeroBlock.BlockH;
        _hero.Location = new Point(x, y);
        _hero.Size = new Size(heroW, heroH);
        _rank.Location = new Point(x + heroW + gap, y);
        _rank.Size = new Size(rankW, heroH);
        y += heroH + gap;

        // 4 stat cards
        int statH = 122;
        int scw = (cw - 3 * gap) / 4;
        for (int i = 0; i < _stats.Length; i++)
            _stats[i].SetBounds(x + i * (scw + gap), y, scw, statH);
        y += statH + gap;

        // Biểu đồ + cơ cấu MCDA
        int chartW = (int)(cw * 0.54);
        int mcdaW = cw - chartW - gap;
        int rowH = Math.Max(TrendChartCard.BlockH, McdaCriteriaCard.BlockH);
        _chart.Location = new Point(x, y);
        _chart.Size = new Size(chartW, rowH);
        _mcda.Location = new Point(x + chartW + gap, y);
        _mcda.Size = new Size(mcdaW, rowH);
        y += rowH + gap;

        // Danh sách ấn phẩm
        _pubs.Location = new Point(x, y);
        _pubs.Size = new Size(cw, _pubs.NeededHeight);
        _pubs.Reflow(cw);
        y += _pubs.Height + gap;

        // 3 card phụ
        int bw = (cw - 2 * gap) / 3;
        _team.Location = new Point(x, y);
        _projects.Location = new Point(x + bw + gap, y);
        _ip.Location = new Point(x + 2 * (bw + gap), y);
        foreach (var b in new Control[] { _team, _projects, _ip }) b.Size = new Size(bw, TeamCard.BlockH);
        y += TeamCard.BlockH + 24;

        _scroll.AutoScrollMargin = new Size(0, 24);
    }

    // ------------------------------------------------------------------
    // INavigatable
    // ------------------------------------------------------------------
    public void OnNavigatedTo(object? parameter = null)
    {
        Reflow();
        switch (parameter)
        {
            case string s when !string.IsNullOrWhiteSpace(s):
                StatusHint?.Invoke(this,
                    $"Hồ sơ nhà khoa học — ngữ cảnh điều hướng: \"{s}\" • Mã số: {DemoProfileData.Researcher.EmployeeCode} (FR-USER-03)");
                break;
            default:
                StatusHint?.Invoke(this,
                    "Hồ sơ nhà khoa học & năng lực học thuật — Cập nhật lý lịch để mở modal FR-USER-03 // FR-STUD-01");
                break;
        }
    }

    public void OnNavigatedFrom()
    {
        // Rời màn: giữ nguyên trạng thái bộ lọc danh sách ấn phẩm
    }
}

// ======================================================================
// Header: breadcrumb + tiêu đề + nhóm nút hành động bên phải
// ======================================================================
public sealed class ProfileHeaderBlock : EpuPanel
{
    public const int BlockH = 78;

    public event Action<string>? Hint;
    public event Action? EditRequested, ExportRequested, NewPubRequested;

    private readonly FlatButton _edit = new()
    {
        Text = "Cập nhật lý lịch", Icon = IconId.Pencil, TextFont = SmallBd,
        Fill = Color.White, BorderColor = Border, TextColor = TextSecond, Size = new Size(164, 34)
    };
    private readonly FlatButton _pdf = new()
    {
        Text = "Xuất CV / Báo cáo PDF", Icon = IconId.FilePdf, TextFont = SmallBd,
        Fill = Color.White, BorderColor = Secondary, TextColor = Secondary, Size = new Size(196, 34)
    };
    private readonly FlatButton _add = new()
    {
        Text = "Khai báo ấn phẩm mới", Icon = IconId.Plus, TextFont = SmallBd,
        Fill = Secondary, TextColor = Color.White, RightBadge = "Ctrl+N", Size = new Size(216, 34)
    };

    public ProfileHeaderBlock()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor, true);
        Height = BlockH;
        BackColor = Color.Transparent;
        _edit.Clicked += (_, _) =>
        {
            Hint?.Invoke("Mở modal Chỉnh sửa lý lịch khoa học & chỉ tiêu hướng dẫn — FR-USER-03 // FR-STUD-01");
            EditRequested?.Invoke();
        };
        _pdf.Clicked += (_, _) =>
        {
            Hint?.Invoke("Xuất CV / Báo cáo hồ sơ PDF (QR & Ký số) — FR-REPORT-02");
            ExportRequested?.Invoke();
        };
        _add.Clicked += (_, _) =>
        {
            Hint?.Invoke("Khai báo ấn phẩm mới — chuyển sang Trình biên soạn (FR-PUB-01)");
            NewPubRequested?.Invoke();
        };
        Controls.AddRange(new Control[] { _edit, _pdf, _add });
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        _add.Location = new Point(Width - _add.Width, 36);
        _pdf.Location = new Point(_add.Left - _pdf.Width - 10, 36);
        _edit.Location = new Point(_pdf.Left - _edit.Width - 10, 36);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var r = DemoProfileData.Researcher;

        // Breadcrumb: EPU Research Hub › Hồ sơ nhà khoa học › PGS.TS. Nguyễn Văn A
        Gfx.String(g, "EPU Research Hub", CaptionBd, Info, new Rectangle(0, 0, 120, 18), StringAlignment.Near);
        int bx = 124;
        Icons.Draw(g, IconId.ChevronRight, bx, 2, 12, TextMuted); bx += 18;
        Gfx.String(g, "Hồ sơ nhà khoa học", Caption, TextMuted, new Rectangle(bx, 0, 130, 18), StringAlignment.Near);
        bx += 134;
        Icons.Draw(g, IconId.ChevronRight, bx, 2, 12, TextMuted); bx += 18;
        Gfx.String(g, "PGS.TS. Nguyễn Văn A", CaptionBd, TextSecond, new Rectangle(bx, 0, 170, 18), StringAlignment.Near);
        bx += 176;
        var chip = new Rectangle(bx + 6, 0, 122, 18);
        Gfx.FillRR(g, chip, 4, SurfaceAlt);
        Gfx.String(g, $"Mã số: {r.EmployeeCode}", MicroBold, TextSecond, chip, StringAlignment.Center);

        // Tiêu đề + badge công khai
        Gfx.String(g, "Hồ Sơ Nhà Nghiên Cứu & Năng Lực Học Thuật", H2, TextPrimary,
            new Rectangle(0, 30, Width - 620, 34), StringAlignment.Near);
        int tw = (int)Gfx.Measure(g, "Hồ Sơ Nhà Nghiên Cứu & Năng Lực Học Thuật", H2).Width;
        var pub = new Rectangle(tw + 16, 37, 138, 22);
        Gfx.FillRR(g, pub, 4, SuccessTint);
        Icons.Draw(g, IconId.CheckCircle, pub.X + 8, pub.Y + 4, 13, Success);
        Gfx.String(g, "Hồ sơ công khai", MicroBold, Success, new Rectangle(pub.X + 24, pub.Y, pub.Width - 26, pub.Height), StringAlignment.Center);
    }
}

// ======================================================================
// Hero: avatar + định danh + liên hệ + từ khóa mũi nhọn
// ======================================================================
public sealed class ProfileHeroBlock : EpuPanel
{
    public const int BlockH = 252;

    public event Action<string>? Hint;

    public ProfileHeroBlock()
    {
        BackColor = Color.Transparent;
        DoubleBuffered = true;
    }

    public void RefreshFromModel() => Invalidate();

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        bool link = OrcidRect.Contains(e.Location) || ScopusRect.Contains(e.Location) || ScholarRect.Contains(e.Location);
        Cursor = link ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); Cursor = Cursors.Default; }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        var r = DemoProfileData.Researcher;
        if (OrcidRect.Contains(e.Location))
            Hint?.Invoke($"ORCID {r.Orcid} — mở hồ sơ orcid.org (Đã đồng bộ Scopus/WOS)");
        else if (ScopusRect.Contains(e.Location))
            Hint?.Invoke($"Scopus Author ID {r.ScopusId} — đồng bộ Elsevier định kỳ");
        else if (ScholarRect.Contains(e.Location))
            Hint?.Invoke("Google Scholar — citations?user=anv_epu");
    }

    private Rectangle OrcidRect => new(128, 138, 226, 22);
    private Rectangle ScopusRect => new(360, 138, 168, 22);
    private Rectangle ScholarRect => new(534, 138, 168, 22);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = DemoProfileData.Researcher;

        var card = new Rectangle(0, 0, Width - 1, Height - 1);
        Gfx.FillRR(g, card, RadiusCard, Card);
        Gfx.DrawRR(g, card, RadiusCard, Border);

        // ----- Avatar -----
        var av = new Rectangle(24, 26, 88, 88);
        using (var lgb = new LinearGradientBrush(av, Blend(SurfaceAlt, Info, 0.14f), SurfaceAlt, 55f))
            g.FillPath(lgb, Gfx.RoundRect(av, 12));
        Icons.Draw(g, IconId.Person, av.X + 22, av.Y + 18, 44, Blend(TextMuted, Info, 0.35f));
        var cam = new Rectangle(av.Right - 30, av.Bottom - 30, 26, 26);
        using (var wb = new SolidBrush(Success)) g.FillEllipse(wb, cam);
        Icons.Draw(g, IconId.CheckCircle, cam.X + 4, cam.Y + 4, 18, Color.White);

        int tx = 132;

        // ----- Tên + badge chức danh -----
        Gfx.String(g, r.FullName, H2, TextPrimary, new Rectangle(tx, 20, 330, 30), StringAlignment.Near);
        int nw = (int)Gfx.Measure(g, r.FullName, H2).Width;
        var roleBadge = new Rectangle(tx + nw + 14, 25, 152, 22);
        Gfx.FillRR(g, roleBadge, 4, GoldTint);
        Gfx.String(g, r.RoleBadge, MicroBold, Blend(Gold, Color.Black, 0.25f), roleBadge, StringAlignment.Center);

        // ----- Chức danh & đơn vị -----
        Gfx.String(g, r.RoleTitle, Small, TextSecond, new Rectangle(tx, 56, Width - tx - 20, 18), StringAlignment.Near);
        Icons.Draw(g, IconId.Home, tx, 82, 14, TextMuted);
        Gfx.String(g, $"{r.Department}  |  {r.School}", Small, TextSecond, new Rectangle(tx + 22, 79, Width - tx - 30, 18), StringAlignment.Near);

        // ----- Mã CB + email + điện thoại -----
        int y = 106;
        var codeChip = new Rectangle(tx, y, 96, 22);
        Gfx.DrawRR(g, codeChip, 4, Border);
        Icons.Draw(g, IconId.Badge, codeChip.X + 7, y + 4, 13, Info);
        Gfx.String(g, r.EmployeeCode, MicroBold, TextSecond, new Rectangle(codeChip.X + 24, y, 70, 22), StringAlignment.Center);
        int px = codeChip.Right + 8;
        Icons.Draw(g, IconId.Mail, px, y + 4, 13, TextMuted); px += 19;
        Gfx.String(g, r.Email, Micro, TextSecond, new Rectangle(px, y, 140, 22), StringAlignment.Center);
        px += 148;
        Gfx.String(g, "•", Micro, TextMuted, new Rectangle(px, y, 12, 22), StringAlignment.Center); px += 14;
        Icons.Draw(g, IconId.Bell, px, y + 4, 13, TextMuted);
        Gfx.String(g, r.Phone, Micro, TextSecond, new Rectangle(px + 18, y, 120, 22), StringAlignment.Center);

        // ----- ORCID / Scopus / Scholar -----
        var orcid = new Rectangle(tx, 138, 30, 20);
        Gfx.FillRR(g, orcid, 4, Success);
        Gfx.String(g, "iD", MicroBold, Color.White, orcid, StringAlignment.Center);
        Gfx.String(g, $"ORCID: {r.Orcid}", SmallBd, Info, OrcidRect with { X = orcid.Right + 8, Width = OrcidRect.Width - 38 }, StringAlignment.Near);
        Icons.Draw(g, IconId.Share, orcid.Right + 210, 141, 12, TextMuted);

        Gfx.String(g, "Scopus:", Micro, TextMuted, new Rectangle(ScopusRect.X - 54, 138, 50, 22), StringAlignment.Near);
        Gfx.String(g, r.ScopusId, SmallBd, Info, ScopusRect, StringAlignment.Near);
        Gfx.String(g, "Scholar:", Micro, TextMuted, new Rectangle(ScholarRect.X - 54, 138, 50, 22), StringAlignment.Near);
        Gfx.String(g, r.ScholarId, SmallBd, Info, ScholarRect, StringAlignment.Near);

        // ----- Từ khóa mũi nhọn -----
        int ky = 172;
        Gfx.String(g, "Mũi nhọn:", MicroBold, TextMuted, new Rectangle(tx, ky + 4, 64, 16), StringAlignment.Near);
        int kx = tx + 70;
        foreach (var kw in r.Keywords)
        {
            int w = (int)Gfx.Measure(g, kw, Small).Width + 22;
            if (kx + w > Width - 16) { kx = tx; ky += 30; }
            var pill = new Rectangle(kx, ky, w, 24);
            Gfx.FillRR(g, pill, 12, InfoTint);
            using (var db = new SolidBrush(Info)) g.FillEllipse(db, pill.X + 9, pill.Y + 9, 6, 6);
            Gfx.String(g, kw, Small, Info, new Rectangle(pill.X + 18, pill.Y, w - 20, 24), StringAlignment.Center);
            kx += w + 8;
        }
    }
}

// ======================================================================
// Card phải: Bảng xếp hạng NCKH toàn trường + chỉ tiêu hướng dẫn (FR-STUD-01)
// ======================================================================
public sealed class RankQuotaCard : EpuPanel
{
    public event Action<string>? Hint;
    public event Action? RegisterClicked;

    private readonly FlatButton _register = new()
    {
        Text = "Đăng ký hướng dẫn", Icon = IconId.ArrowRight, TextFont = SmallBd,
        Fill = Primary, TextColor = Color.White, Size = new Size(356, 36), Radius = 8
    };

    public RankQuotaCard()
    {
        BackColor = Color.Transparent;
        _register.Clicked += (_, _) => RegisterClicked?.Invoke();
        MouseClick += (_, e) => { if (e.Y < Height - 70) Hint?.Invoke("Xếp hạng theo QĐ 412/QĐ-ĐHĐL — chu kỳ MCDA 2025-2026, chốt số liệu ngày 14/08/2026"); };
        Controls.Add(_register);
    }

    public void RefreshFromModel() => Invalidate();

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        _register.Location = new Point(24, Height - 58);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rank = DemoProfileData.Researcher.Rank;

        var card = new Rectangle(0, 0, Width - 1, Height - 1);
        Gfx.FillRR(g, card, RadiusCard, Card);
        Gfx.DrawRR(g, card, RadiusCard, Border);

        // Header
        var ib = new Rectangle(24, 18, 34, 34);
        Gfx.FillRR(g, ib, 8, GoldTint);
        Icons.Draw(g, IconId.Award, ib.X + 7, ib.Y + 7, 20, Gold);
        Gfx.String(g, "BẢNG XẾP HẠNG NCKH TOÀN TRƯỜNG", MicroBold, TextSecond,
            new Rectangle(ib.Right + 12, 20, Width - ib.Right - 30, 16), StringAlignment.Near);
        Gfx.String(g, "Hạng 1 Toàn trường", Title, TextPrimary,
            new Rectangle(ib.Right + 12, 36, 220, 24), StringAlignment.Near);

        // Số hạng lớn bên phải
        Gfx.String(g, $"{rank.Rank:00}", new Font("Segoe UI", 34f, FontStyle.Bold, GraphicsUnit.Pixel), Gold,
            new Rectangle(Width - 96, 14, 80, 48), StringAlignment.Center);

        // Chu kỳ + top
        Gfx.String(g, $"{rank.Cycle}: {rank.CycleScore:0.00} Điểm", SmallBd, Info,
            new Rectangle(24, 74, Width - 48, 18), StringAlignment.Near);
        Gfx.String(g, rank.TopText, SmallBd, Success,
            new Rectangle(Width - 108, 74, 84, 18), StringAlignment.Far);

        using (var sep = new Pen(Border)) g.DrawLine(sep, 24, 104, Width - 24, 104);

        // Trạng thái tiếp nhận
        int y = 116;
        using (var db = new SolidBrush(rank.QuotaOpen ? Success : Secondary))
            g.FillEllipse(db, 24, y + 4, 9, 9);
        Gfx.String(g, rank.QuotaOpen ? "Đang mở nhận Hướng dẫn NCKH" : "Đã đóng tiếp nhận sinh viên",
            SmallBd, rank.QuotaOpen ? Success : Secondary, new Rectangle(40, y, 250, 20), StringAlignment.Near);
        Gfx.String(g, rank.QuotaYear, Micro, TextMuted,
            new Rectangle(Width - 150, y + 2, 126, 16), StringAlignment.Far);

        // Chỉ tiêu (wrap 2-3 dòng)
        Gfx.String(g, "Chỉ tiêu:", SmallBd, TextPrimary, new Rectangle(24, y + 26, 62, 18), StringAlignment.Near);
        var lines = TextFlow.Wrap(g, rank.QuotaDetail, Small, Width - 116);
        int ly = y + 26;
        foreach (var line in lines.Take(3))
        {
            Gfx.String(g, line, Small, TextSecond, new Rectangle(88, ly, Width - 112, 18), StringAlignment.Near);
            ly += 17;
        }

        Gfx.String(g, "Hạn chót tiếp nhận: " + rank.QuotaDeadline, SmallBd, TextPrimary,
            new Rectangle(24, Math.Max(ly + 4, Height - 108), Width - 48, 18), StringAlignment.Near);
    }
}

// ======================================================================
// Card biểu đồ: Xu hướng công bố & trích dẫn (2020-2026)
// ======================================================================
public sealed class TrendChartCard : EpuPanel
{
    public const int BlockH = 404;
    private static readonly List<TrendPoint> Data = DemoProfileData.BuildTrend();

    public event Action<string>? Hint;

    public TrendChartCard()
    {
        BackColor = Color.Transparent;
        DoubleBuffered = true;
        MouseClick += (_, _) => Hint?.Invoke("Nguồn dữ liệu biểu đồ: Scopus API & Web of Science — làm mới theo chu kỳ 7 ngày");
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var card = new Rectangle(0, 0, Width - 1, Height - 1);
        Gfx.FillRR(g, card, RadiusCard, Card);
        Gfx.DrawRR(g, card, RadiusCard, Border);

        // Header
        var ib = new Rectangle(22, 16, 34, 34);
        Gfx.FillRR(g, ib, 8, InfoTint);
        Icons.Draw(g, IconId.TrendUp, ib.X + 7, ib.Y + 7, 20, Info);
        Gfx.String(g, "Xu Hướng Công Bố & Trích Dẫn (2020 - 2026)", Title, TextPrimary,
            new Rectangle(ib.Right + 12, 14, Width - ib.Right - 200, 24), StringAlignment.Near);
        var flag = new Rectangle(Width - 178, 16, 156, 22);
        Gfx.FillRR(g, flag, 4, GoldTint);
        Icons.Draw(g, IconId.Fire, flag.X + 8, flag.Y + 4, 13, Gold);
        Gfx.String(g, DemoProfileData.ChartFlag, MicroBold, Blend(Gold, Color.Black, 0.25f),
            new Rectangle(flag.X + 24, flag.Y, flag.Width - 26, flag.Height), StringAlignment.Center);
        Gfx.String(g, DemoProfileData.ChartSubtitle, Small, TextMuted,
            new Rectangle(24, 46, Width - 48, 18), StringAlignment.Near);

        // Vùng vẽ biểu đồ
        int plotX = 66, plotR = Width - 74, plotY = 96, plotB = Height - 118;
        int plotH = plotB - plotY;
        int plotW = plotR - plotX;

        // Lưới ngang + trục trái (số bài 8/5/2/0) & trục phải (trích dẫn 150/100/50/0)
        int[] pubTicks = { 8, 5, 2, 0 };
        int[] citTicks = { 150, 100, 50, 0 };
        using (var gridPen = new Pen(WithAlpha(Border, 210)))
        {
            for (int i = 0; i < pubTicks.Length; i++)
            {
                int ty = plotY + (int)((pubTicks.Max() - pubTicks[i]) / (float)pubTicks.Max() * plotH);
                g.DrawLine(gridPen, plotX, ty, plotR, ty);
                Gfx.String(g, pubTicks[i].ToString(), Micro, TextMuted,
                    new Rectangle(plotX - 30, ty - 8, 24, 16), StringAlignment.Far);
                Gfx.String(g, citTicks[i].ToString(), Micro, TextMuted,
                    new Rectangle(plotR + 6, ty - 8, 34, 16), StringAlignment.Near);
            }
        }

        int n = Data.Count;
        double groupW = plotW / (double)n;
        int barW = Math.Min(20, (int)(groupW * 0.22));
        var citPts = new PointF[n];

        for (int i = 0; i < n; i++)
        {
            var p = Data[i];
            double cx = plotX + groupW * i + groupW / 2;
            int baseY = plotY + (int)(8.0 / 8 * plotH);

            int h1 = (int)(p.Q12Pubs / 8.0 * plotH);
            int h2 = (int)(p.OtherPubs / 8.0 * plotH);
            var b1 = new Rectangle((int)(cx - barW - 2), baseY - h1, barW, h1);
            var b2 = new Rectangle((int)(cx + 2), baseY - h2, barW, h2);
            if (h1 > 0) { Gfx.FillRR(g, b1, 3, PrimaryCont); }
            if (h2 > 0) { Gfx.FillRR(g, b2, 3, Blend(Info, SurfaceAlt, 0.55f)); }

            int cy = plotB - (int)(Math.Min(p.Citations, 200) / 200.0 * plotH);
            citPts[i] = new PointF((float)cx, cy);

            string xl = i == n - 1 ? $"{p.Year}*" : p.Year.ToString();
            Gfx.String(g, xl, MicroBold, TextSecond,
                new Rectangle((int)(cx - 30), plotB + 8, 60, 16), StringAlignment.Center);
        }

        // Đường trích dẫn + điểm
        using (var linePen = new Pen(Secondary, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            g.DrawLines(linePen, citPts);
        foreach (var pt in citPts)
        {
            using var db = new SolidBrush(Secondary);
            g.FillEllipse(db, pt.X - 4, pt.Y - 4, 8, 8);
            using var wb = new SolidBrush(Card);
            g.FillEllipse(wb, pt.X - 2, pt.Y - 2, 4, 4);
        }

        // Legend
        int lx = 24, lyy = Height - 84;
        Gfx.FillRR(g, new Rectangle(lx, lyy, 12, 12), 3, PrimaryCont);
        Gfx.String(g, "Công bố Q1/Q2", Micro, TextSecond, new Rectangle(lx + 18, lyy - 2, 96, 16), StringAlignment.Near);
        lx += 122;
        Gfx.FillRR(g, new Rectangle(lx, lyy, 12, 12), 3, Blend(Info, SurfaceAlt, 0.55f));
        Gfx.String(g, "Công bố khác", Micro, TextSecond, new Rectangle(lx + 18, lyy - 2, 88, 16), StringAlignment.Near);
        lx += 114;
        using (var lp = new Pen(Secondary, 2f)) g.DrawLine(lp, lx, lyy + 6, lx + 16, lyy + 6);
        Gfx.String(g, "Lượt trích dẫn", Micro, TextSecond, new Rectangle(lx + 22, lyy - 2, 96, 16), StringAlignment.Near);

        // Footer tổng hợp
        using (var sep2 = new Pen(Border)) g.DrawLine(sep2, 24, Height - 52, Width - 24, Height - 52);
        Gfx.String(g, DemoProfileData.TrendFooter, SmallBd, TextSecond,
            new Rectangle(24, Height - 40, Width - 48, 20), StringAlignment.Center);
    }
}

// ======================================================================
// Card cơ cấu điểm MCDA 5 tiêu chí + nhận xét hội đồng
// ======================================================================
public sealed class McdaCriteriaCard : EpuPanel
{
    public const int BlockH = 404;

    public event Action<string>? Hint;

    public McdaCriteriaCard()
    {
        BackColor = Color.Transparent;
        DoubleBuffered = true;
        MouseClick += (_, _) => Hint?.Invoke("Xem công thức & bằng chứng: mở Bảng giải trình điểm MCDA ở Màn hình 6 (FR-RANK-03)");
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var card = new Rectangle(0, 0, Width - 1, Height - 1);
        Gfx.FillRR(g, card, RadiusCard, Card);
        Gfx.DrawRR(g, card, RadiusCard, Border);

        // Header
        var ib = new Rectangle(22, 16, 34, 34);
        Gfx.FillRR(g, ib, 8, PurpleTint);
        Icons.Draw(g, IconId.Tune, ib.X + 7, ib.Y + 7, 20, Purple);
        Gfx.String(g, "Cơ Cấu Điểm Đa Tiêu Chí MCDA", Title, TextPrimary,
            new Rectangle(ib.Right + 12, 14, Width - ib.Right - 190, 24), StringAlignment.Near);
        var total = new Rectangle(Width - 172, 16, 150, 22);
        Gfx.FillRR(g, total, 4, InfoTint);
        Gfx.String(g, $"Tổng {DemoProfileData.McdaTotal:0.00} / 100 pt", MicroBold, Info, total, StringAlignment.Center);
        Gfx.String(g, DemoProfileData.McdaCompare, Small, TextMuted,
            new Rectangle(24, 46, Width - 48, 18), StringAlignment.Near);

        // 5 hàng tiêu chí
        int y = 78;
        foreach (var c in DemoProfileData.Criteria)
        {
            var color = EpuTheme.FromHex(c.BarColor);
            Gfx.String(g, c.Label, Small, TextPrimary, new Rectangle(24, y, Width - 170, 16), StringAlignment.Near);
            if (c.Note.Length > 0)
                Gfx.String(g, c.Note, MicroBold, color, new Rectangle(Width - 200, y, 118, 16), StringAlignment.Far);
            Gfx.String(g, $"{c.Score:0.0} / {c.Max:0.0} pt", SmallBd, TextSecond,
                new Rectangle(Width - 116, y, 92, 16), StringAlignment.Far);

            var bar = new Rectangle(24, y + 20, Width - 48, 8);
            Gfx.FillRR(g, bar, 4, SurfaceAlt);
            int fill = Math.Min(bar.Width, (int)(bar.Width * c.Score / c.Max));
            if (fill > 2) Gfx.FillRR(g, new Rectangle(bar.X, bar.Y, fill, bar.Height), 4, color);
            y += 44;
        }

        // Nhận xét hội đồng
        int boxY = y + 6;
        var box = new Rectangle(0, boxY, Width - 1, Height - boxY - 14);
        var clip = g.Clip;
        g.SetClip(new Rectangle(0, boxY, Width, Height - boxY));
        Gfx.FillRR(g, new Rectangle(18, boxY, Width - 38, Height - boxY - 16), 8, InfoTint);
        Icons.Draw(g, IconId.Shield, 32, boxY + 12, 18, Info);
        Gfx.String(g, "Nhận xét Hội đồng NCKH EPU:", MicroBold, Info,
            new Rectangle(58, boxY + 10, Width - 80, 16), StringAlignment.Near);
        var lines = TextFlow.Wrap(g, DemoProfileData.McdaRemark, Small, Width - 96);
        int ly = boxY + 30;
        foreach (var line in lines.Take(5))
        {
            Gfx.String(g, line, Small, TextSecond, new Rectangle(58, ly, Width - 84, 16), StringAlignment.Near);
            ly += 16;
        }
        g.Clip = clip;
    }
}

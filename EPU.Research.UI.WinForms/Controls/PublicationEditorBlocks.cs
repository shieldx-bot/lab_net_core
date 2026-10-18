using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Data;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>Hàm vẽ dùng chung cho các khối của Màn hình 5.</summary>
internal static class EditorPainting
{
    /// <summary>Header của section: badge số vuông navy + tiêu đề in hoa + chú thích phải.</summary>
    public static int DrawSectionHeader(Graphics g, Rectangle box, string num, string title,
        string? subtitle = null, string? rightNote = null)
    {
        int y = box.Y + 4;
        var numRect = new Rectangle(box.X, y, 26, 26);
        Gfx.FillRR(g, numRect, 6, Primary);
        Gfx.String(g, num, CaptionBd, Color.White, numRect, StringAlignment.Center);

        var titleRect = new Rectangle(box.X + 36, y, Math.Max(200, box.Width - 400), 26);
        Gfx.String(g, title, Title, Primary, titleRect, StringAlignment.Near);

        if (rightNote is { } note)
        {
            int noteW = (int)Gfx.Measure(g, note, Caption).Width;
            Gfx.String(g, note, Caption, TextMuted,
                new Rectangle(box.Right - noteW, y + 6, noteW, 16), StringAlignment.Near);
        }

        if (subtitle is { } sub)
        {
            Gfx.String(g, sub, Caption, TextMuted,
                new Rectangle(box.X + 36, y + 28, Math.Max(200, box.Width - 72), 16), StringAlignment.Near);
            return y + 52 - box.Y;
        }
        return y + 34 - box.Y;
    }

    /// <summary>Vẽ icon mũi tên lên/xuống (không có sẵn trong bộ IconId).</summary>
    public static void DrawArrow(Graphics g, Rectangle r, bool up, Color c)
    {
        using var pen = new Pen(c, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        int cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2;
        if (up)
        {
            g.DrawLines(pen, new[] { new Point(cx - 4, cy + 2), new Point(cx, cy - 3), new Point(cx + 4, cy + 2) });
            g.DrawLine(pen, cx, cy - 3, cx, cy + 4);
        }
        else
        {
            g.DrawLines(pen, new[] { new Point(cx - 4, cy - 2), new Point(cx, cy + 3), new Point(cx + 4, cy - 2) });
            g.DrawLine(pen, cx, cy + 3, cx, cy - 4);
        }
    }
}

/// <summary>
/// Đầu trang Màn hình 5: breadcrumb 3 cấp, tiêu đề in hoa + badge FR-PUB-01/07,
/// dòng tự lưu nháp + phiên bản form; bên phải là 3 nút trợ giúp.
/// </summary>
public sealed class EditorHeaderBlock : EpuPanel
{
    public event Action? ResetClicked, OpenDraftClicked, GuideClicked;
    public event Action<string>? Hint;

    private readonly FlatButton _guide = new()
    {
        Text = "Hướng dẫn kê khai QĐ 412", Icon = IconId.Book, TextFont = SmallBd,
        Fill = Card, BorderColor = Border, TextColor = TextSecond, Size = new Size(212, 32), Radius = 6
    };
    private readonly FlatButton _drafts = new()
    {
        Text = "Mở bản nháp đã lưu (3 bản)", Icon = IconId.Doc, TextFont = SmallBd,
        Fill = Card, BorderColor = Border, TextColor = TextSecond, Size = new Size(226, 32), Radius = 6
    };
    private readonly FlatButton _reset = new()
    {
        Text = "Đặt lại", Icon = IconId.Sync, TextFont = SmallBd,
        Fill = Card, BorderColor = Border, TextColor = TextSecond, Size = new Size(104, 32), Radius = 6
    };

    public string AutoSavedAt { get; set; } = "10:28:15";

    public EditorHeaderBlock()
    {
        BackColor = Card;
        _guide.Clicked += (_, _) => { GuideClicked?.Invoke(); Hint?.Invoke("Mở cẩm nang kê khai giờ NCKH theo QĐ 412/ĐHĐL"); };
        _drafts.Clicked += (_, _) => { OpenDraftClicked?.Invoke(); Hint?.Invoke("Danh sách bản nháp cục bộ: 3 bản ghi (SQLite/Offline Ready)"); };
        _reset.Clicked += (_, _) => { ResetClicked?.Invoke(); Hint?.Invoke("Đã đặt lại toàn bộ biểu mẫu về trạng thái ban đầu"); };
        Controls.AddRange(new Control[] { _guide, _drafts, _reset });
        Height = NeededHeight(1600);
    }

    public int NeededHeight(int width) => width < 1080 ? 218 : 168;

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        int right = Width - 24;
        int y = Height == NeededHeight(Width) ? 20 : 128;
        _reset.Location = new Point(right - _reset.Width, y); right -= _reset.Width + 8;
        _drafts.Location = new Point(right - _drafts.Width, y); right -= _drafts.Width + 8;
        _guide.Location = new Point(right - _guide.Width, y);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        // ----- Breadcrumb -----
        int x = 24;
        Gfx.String(g, "EPU Research Hub", Small, Primary, new Rectangle(x, 14, 160, 22), StringAlignment.Near);
        x += (int)Gfx.Measure(g, "EPU Research Hub", Small).Width + 6;
        Icons.Draw(g, IconId.ChevronRight, x, 17, 12, BorderStrong); x += 18;
        Gfx.String(g, "Tác vụ GV & SV", Small, TextMuted, new Rectangle(x, 14, 130, 22), StringAlignment.Near);
        x += (int)Gfx.Measure(g, "Tác vụ GV & SV", Small).Width + 6;
        Icons.Draw(g, IconId.ChevronRight, x, 17, 12, BorderStrong); x += 18;
        Gfx.String(g, "Thêm mới / Chỉnh sửa Ấn phẩm Khoa học", SmallBd, Primary,
            new Rectangle(x, 14, Math.Max(120, Width - x - 24), 22), StringAlignment.Near);

        // ----- Tiêu đề + badge FR -----
        int y = 46;
        Gfx.String(g, "TRÌNH BIÊN SOẠN ẤN PHẨM KHOA HỌC THÔNG MINH", H2, TextPrimary,
            new Rectangle(24, y, 820, 30), StringAlignment.Near);
        int tw = (int)Gfx.Measure(g, "TRÌNH BIÊN SOẠN ẤN PHẨM KHOA HỌC THÔNG MINH", H2).Width;
        int px = 24 + (int)tw + 14;
        foreach (var badge in new[] { "FR-PUB-01", "FR-PUB-07" })
        {
            int bw = (int)Gfx.Measure(g, badge, MicroBold).Width + 18;
            var pr = new Rectangle(px, y + 4, bw, 20);
            Gfx.FillRR(g, pr, 4, PrimaryCont);
            Gfx.String(g, badge, MicroBold, Color.White, pr, StringAlignment.Center);
            px += bw + 8;
        }

        // ----- Chế độ + dòng tự lưu -----
        Gfx.String(g, "Chế độ: Thêm mới / Soát xét DOI", Small, TextSecond,
            new Rectangle(24, y + 32, 420, 18), StringAlignment.Near);

        int ay = y + 58;
        using (var dot = new SolidBrush(Success)) g.FillEllipse(dot, 24, ay + 7, 8, 8);
        int ax = 40;
        string part1 = "Đã lưu nháp tự động vào Local Cache lúc ";
        Gfx.String(g, part1, Caption, TextSecond, new Rectangle(ax, ay, 260, 18), StringAlignment.Near);
        ax += (int)Gfx.Measure(g, part1, Caption).Width;
        Gfx.String(g, AutoSavedAt, CaptionBd, Success, new Rectangle(ax, ay, 70, 18), StringAlignment.Near);
        ax += (int)Gfx.Measure(g, AutoSavedAt, CaptionBd).Width + 4;
        Gfx.String(g, "(SQLite/Offline Ready)", Caption, TextMuted, new Rectangle(ax, ay, 180, 18), StringAlignment.Near);
        ax += (int)Gfx.Measure(g, "(SQLite/Offline Ready)", Caption).Width + 16;
        var ver = new Rectangle(ax, ay - 1, (int)Gfx.Measure(g, "PHIÊN BẢN FORM: " + EditorDraftModel.FormVersion, MicroBold).Width + 16, 18);
        Gfx.FillRR(g, ver, 4, InfoTint);
        Gfx.String(g, "PHIÊN BẢN FORM: " + EditorDraftModel.FormVersion, MicroBold, Info, ver, StringAlignment.Center);
    }
}

/// <summary>
/// Hàng 2 thẻ trạng thái: kiểm tra trùng lặp CSDL (trắng) + dự báo quyền lợi QĐ 412
/// (navy đậm với 3 chỉ số Giờ NCKH / Thưởng duyệt / Điểm MCDA).
/// </summary>
public sealed class EditorStatusRow : EpuPanel
{
    public event Action<string>? Hint;

    private const int CardH = 118;

    public EditorStatusRow() { BackColor = Card; Height = CardH; }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        int gap = 16;
        int leftW = (int)((Width - gap) * 0.60);
        var left = new Rectangle(0, 0, leftW, CardH);
        var right = new Rectangle(leftW + gap, 0, Width - leftW - gap, CardH);

        // ----- Thẻ trái: kiểm tra trùng lặp -----
        Gfx.FillRR(g, left, RadiusCard, FromHex("#F0FDF4"));
        Gfx.DrawRR(g, left, RadiusCard, FromHex("#BBF7D0"));

        // Khiên xanh
        var shield = new Rectangle(left.X + 22, 20, 40, 40);
        Gfx.FillRR(g, shield, 20, FromHex("#DCFCE7"));
        Icons.Draw(g, IconId.Shield, shield.X + 10, shield.Y + 10, 20, Success);

        Gfx.String(g, "Kiểm tra trùng lặp CSDL EPU: Hợp lệ", BodyBd, FromHex("#14532D"),
            new Rectangle(shield.Right + 14, 24, left.Width - shield.Right - 130, 22), StringAlignment.Near);
        var up = new Rectangle(left.Right - 118, 26, 102, 22);
        Gfx.FillRR(g, up, 11, FromHex("#DCFCE7"));
        Gfx.String(g, "100% Unique", MicroBold, Success, up, StringAlignment.Center);

        // Đoạn mô tả wrap
        string desc = $"Không phát hiện trùng lặp tiêu đề, toàn văn hoặc mã DOI trong 1,842 ấn phẩm hiện hành " +
                      "tại EPU Research Hub. Đủ điều kiện khởi tạo hồ sơ xét duyệt cấp Viện / Phòng QLKH.";
        var lines = TextFlow.Wrap(g, desc, Caption, left.Width - shield.Right - 20);
        int ly = 56;
        foreach (var line in lines.Take(3))
        {
            Gfx.String(g, line, Caption, FromHex("#166534"),
                new Rectangle(shield.Right + 14, ly, left.Width - shield.Right - 24, 16), StringAlignment.Near);
            ly += 18;
        }

        // ----- Thẻ phải: dự báo quyền lợi (navy) -----
        using (var grad = new LinearGradientBrush(right, Primary, PrimaryCont, LinearGradientMode.Horizontal))
            g.FillPath(grad, Gfx.RoundRect(right, RadiusCard));

        Icons.Draw(g, IconId.TrendUp, right.X + 22, 24, 18, InversePrimary);
        Gfx.String(g, "Dự báo quyền lợi (QĐ 412)", BodyBd, Color.White,
            new Rectangle(right.X + 48, 22, right.Width - 200, 20), StringAlignment.Near);
        var tier = new Rectangle(right.Right - 104, 20, 88, 22);
        Gfx.FillRR(g, tier, 4, Secondary);
        Gfx.String(g, "Scopus Q1", MicroBold, Color.White, tier, StringAlignment.Center);
        Gfx.String(g, "Hạng tạp chí phát hiện tự động", Micro, OnPrimaryCont,
            new Rectangle(right.X + 48, 40, right.Width - 60, 14), StringAlignment.Near);

        // 3 chỉ số
        var stats = new[]
        {
            ("Giờ NCKH", "+250 h"), ("Thưởng duyệt", "40.0 Tr"), ("Điểm MCDA", "+18.40")
        };
        int colW = (right.Width - 40) / 3;
        for (int i = 0; i < 3; i++)
        {
            int cx = right.X + 20 + i * colW;
            if (i > 0)
                using (var sp = new Pen(WithAlpha(Color.White, 45)))
                    g.DrawLine(sp, cx - 8, right.Top + 72, cx - 8, right.Bottom - 16);
            Gfx.String(g, stats[i].Item1, Micro, OnPrimaryCont,
                new Rectangle(cx, right.Bottom - 62, colW - 12, 14), StringAlignment.Near);
            using (var statFont = new Font("Segoe UI", 19f, FontStyle.Bold, GraphicsUnit.Pixel))
                Gfx.String(g, stats[i].Item2, statFont, Color.White,
                    new Rectangle(cx, right.Bottom - 48, colW - 12, 26), StringAlignment.Near);
        }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        Hint?.Invoke("Dự báo quyền lợi cập nhật theo hạng CSDL & phân bổ CRediT — QĐ 412");
    }
}

/// <summary>
/// Section 1 — Khu vực trích xuất tự động đa kênh: Smart DOI Fetcher, BibTeX/RIS
/// Ingestion, PDF Header OCR Parser (3 thẻ song song, hẹp thì xếp dọc).
/// </summary>
public sealed class IngestionBlock : EpuPanel
{
    public event Action<string>? FetchDoiClicked;
    public event Action? ParseBibtexClicked, ChangeFileClicked, OcrPreviewClicked;
    public event Action<string>? Hint;

    private readonly TextBox _doiBox = new()
    {
        BorderStyle = BorderStyle.None, Font = new Font("Consolas", 12.5f, FontStyle.Regular, GraphicsUnit.Pixel),
        Text = EditorDraftBuilder.DefaultDoi
    };
    private readonly TextBox _bibBox = new()
    {
        BorderStyle = BorderStyle.None, Multiline = true, ReadOnly = false,
        Font = new Font("Consolas", 10.5f, FontStyle.Regular, GraphicsUnit.Pixel),
        Text = EditorDraftBuilder.SampleBibTeX, Visible = false, BackColor = Color.White
    };
    private bool _bibOpen, _fetchOk;
    private string _fetchMsg = "Đã nạp 100% siêu dữ liệu thành công (0.42s)";
    private string _fetchDetail = "[✓ DOI Valid: IEEE Transactions on Power Delivery]";
    private string _pdfFile = EditorDraftBuilder.DefaultFile;
    private static readonly string[] PdfCycle =
    {
        EditorDraftBuilder.DefaultFile,
        "EPU_GridFLISR_Submission_v3.pdf",
        "Scopus_Q1_Manuscript_Final.pdf"
    };
    private int _pdfIdx;

    public IngestionBlock()
    {
        BackColor = Card;
        Controls.Add(_doiBox);
        Controls.Add(_bibBox);
    }

    public string DoiInput { get => _doiBox.Text.Trim(); set => _doiBox.Text = value; }
    public bool FetchOk => _fetchOk;

    /// <summary>Nội dung BibTeX người dùng đang dán trong vùng thả tệp.</summary>
    public string BibText => _bibBox.Text;

    public void SetFetchResult(bool ok, string message, string detail)
    {
        _fetchOk = ok; _fetchMsg = message; _fetchDetail = detail;
        Invalidate();
    }

    public void CyclePdfFile()
    {
        _pdfIdx = (_pdfIdx + 1) % PdfCycle.Length;
        _pdfFile = PdfCycle[_pdfIdx];
        Invalidate();
    }

    public int NeededHeight(int width)
    {
        bool stacked = width < 1080;
        return 56 + (stacked ? 3 * 236 + 2 * 14 : 236) + 18;
    }

    public void Reflow(int width)
    {
        Height = NeededHeight(width);
        bool stacked = width < 1080;
        int cardW = stacked ? width : (width - 2 * 14) / 3;
        for (int i = 0; i < 3; i++)
        {
            int cx = stacked ? 0 : i * (cardW + 14);
            int cy = 56 + (stacked ? i * (236 + 14) : 0);
            var card = new Rectangle(cx, cy, cardW, 236);
            if (i == 0)
            {
                _doiBox.SetBounds(cx + 78, cy + 96, cardW - 118, 20);
            }
            else if (i == 1)
            {
                _bibBox.SetBounds(cx + 18, cy + 128, cardW - 36, 62);
            }
            _cards[i] = card;
        }
        _doiBox.Visible = true;
        _bibBox.Visible = _bibOpen;
    }

    private readonly Rectangle[] _cards = new Rectangle[3];


    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        int used = EditorPainting.DrawSectionHeader(g, new Rectangle(20, 4, Width - 40, 48), "1",
            "KHU VỰC TRÍCH XUẤT TỰ ĐỘNG ĐA KÊNH (MULTI-SOURCE SMART INGESTION)",
            null, "Tự động trích nạp siêu dữ liệu tiêu chuẩn Crossref, OpenAlex, Scopus API");

        bool stacked = Width < 1080;
        int cardW = stacked ? Width - 0 : (Width - 2 * 14) / 3;

        DrawDoiCard(g, _cards[0]);
        DrawBibCard(g, _cards[1], cardW);
        DrawOcrCard(g, _cards[2], cardW);
    }

    // ---------- Thẻ 1: Smart DOI ----------
    private Rectangle _btnFetch, _successBox;

    private void DrawDoiCard(Graphics g, Rectangle card)
    {
        Gfx.FillRR(g, card, 10, Color.White);
        Gfx.DrawRR(g, card, 10, Border);

        // Icon + tiêu đề + pill
        var iconBg = new Rectangle(card.X + 18, card.Y + 16, 34, 34);
        Gfx.FillRR(g, iconBg, 8, WarningTint);
        Icons.Draw(g, IconId.Bolt, iconBg.X + 8, iconBg.Y + 8, 18, Warning);
        Gfx.String(g, "Smart DOI Fetcher", BodyBd, TextPrimary,
            new Rectangle(iconBg.Right + 10, card.Y + 18, card.Width - 220, 20), StringAlignment.Near);
        var rec = new Rectangle(card.Right - 106, card.Y + 18, 90, 20);
        Gfx.FillRR(g, rec, 10, WarningTint);
        Gfx.String(g, "KHUYẾN NGHỊ", MicroBold, FromHex("#C2410C"), rec, StringAlignment.Center);

        TextFlow.DrawSimple(g,
            "Nhập mã DOI điện tử chuẩn để bóc tách siêu dữ liệu định danh quốc tế tức thì.",
            Caption, TextSecond, new Rectangle(card.X + 18, card.Y + 58, card.Width - 36, 32));

        // Ô nhập DOI
        var input = new Rectangle(card.X + 18, card.Y + 92, card.Width - 36, 36);
        Gfx.FillRR(g, input, 6, Color.White);
        Gfx.DrawRR(g, input, 6, BorderStrong);
        Icons.Draw(g, IconId.Badge, input.X + 12, input.Y + 10, 16, TextMuted);
        Icons.Draw(g, IconId.Sync, input.Right - 26, input.Y + 10, 16, Primary);

        // Nút Lấy dữ liệu
        _btnFetch = new Rectangle(card.Right - 132, input.Bottom + 10, 114, 32);
        Gfx.FillRR(g, _btnFetch, 6, Primary);
        Icons.Draw(g, IconId.Sync, _btnFetch.X + 12, _btnFetch.Y + 8, 15, Color.White);
        Gfx.String(g, "Lấy dữ liệu", SmallBd, Color.White,
            new Rectangle(_btnFetch.X + 32, _btnFetch.Y, _btnFetch.Width - 34, _btnFetch.Height), StringAlignment.Center);

        // Hộp kết quả
        _successBox = new Rectangle(card.X + 18, input.Bottom + 52, card.Width - 36, 52);
        if (_fetchOk)
        {
            Gfx.FillRR(g, _successBox, 8, SuccessTint);
            Gfx.DrawRR(g, _successBox, 8, FromHex("#BBE7C8"));
            Icons.Draw(g, IconId.CheckCircle, _successBox.X + 12, _successBox.Y + 8, 16, Success);
            Gfx.String(g, _fetchMsg, MicroBold, Success,
                new Rectangle(_successBox.X + 34, _successBox.Y + 7, _successBox.Width - 40, 15), StringAlignment.Near);
            Gfx.String(g, _fetchDetail, Micro, FromHex("#15803D"),
                new Rectangle(_successBox.X + 34, _successBox.Y + 25, _successBox.Width - 40, 15), StringAlignment.Near);
        }
    }

    // ---------- Thẻ 2: BibTeX ----------
    private Rectangle _dropZone, _btnParse;

    private void DrawBibCard(Graphics g, Rectangle card, int cardW)
    {
        Gfx.FillRR(g, card, 10, Color.White);
        Gfx.DrawRR(g, card, 10, Border);

        var iconBg = new Rectangle(card.X + 18, card.Y + 16, 34, 34);
        Gfx.FillRR(g, iconBg, 8, InfoTint);
        Icons.Draw(g, IconId.Grid, iconBg.X + 8, iconBg.Y + 8, 18, Info);
        Gfx.String(g, "BibTeX / RIS Ingestion", BodyBd, TextPrimary,
            new Rectangle(iconBg.Right + 10, card.Y + 18, card.Width - 200, 20), StringAlignment.Near);
        var fmt = new Rectangle(card.Right - 96, card.Y + 18, 80, 20);
        Gfx.FillRR(g, fmt, 10, InfoTint);
        Gfx.String(g, ".bib, .ris", MicroBold, Info, fmt, StringAlignment.Center);

        TextFlow.DrawSimple(g,
            "Kéo thả tệp thư mục trích dẫn học thuật từ EndNote, Mendeley hoặc Zotero.",
            Caption, TextSecond, new Rectangle(card.X + 18, card.Y + 58, card.Width - 36, 32));

        if (!_bibOpen)
        {
            // Vùng thả tệp nét đứt
            _dropZone = new Rectangle(card.X + 18, card.Y + 92, card.Width - 36, 84);
            using (var zonePath = Gfx.RoundRect(_dropZone, 8))
            using (var dashPen = new Pen(BorderStrong, 1.4f) { DashStyle = DashStyle.Dash })
                g.DrawPath(dashPen, zonePath);
            Icons.Draw(g, IconId.Download, _dropZone.X + _dropZone.Width / 2 - 9, _dropZone.Y + 16, 18, TextMuted);
            Gfx.String(g, "Dán mã BibTeX hoặc thả tệp tại đây", Small, TextSecond,
                new Rectangle(_dropZone.X, _dropZone.Y + 40, _dropZone.Width, 16), StringAlignment.Center);
            Gfx.String(g, "Mã hóa UTF-8 tiêu chuẩn", Micro, TextMuted,
                new Rectangle(_dropZone.X, _dropZone.Y + 58, _dropZone.Width, 14), StringAlignment.Center);
        }
        else
        {
            Gfx.DrawRR(g, new Rectangle(card.X + 17, card.Y + 127, card.Width - 34, 64), 6, BorderStrong);
        }

        _btnParse = new Rectangle(card.X + 18, card.Y + 190, 190, 32);
        Gfx.FillRR(g, _btnParse, 6, Card);
        Gfx.DrawRR(g, _btnParse, 6, Primary, 1.4f);
        Icons.Draw(g, IconId.Copy, _btnParse.X + 12, _btnParse.Y + 8, 15, Primary);
        Gfx.String(g, "Bóc tách từ BibTeX", SmallBd, Primary,
            new Rectangle(_btnParse.X + 32, _btnParse.Y, _btnParse.Width - 34, _btnParse.Height), StringAlignment.Center);
    }

    // ---------- Thẻ 3: OCR ----------
    private Rectangle _btnChange, _btnEye, _fileCard;

    private void DrawOcrCard(Graphics g, Rectangle card, int cardW)
    {
        Gfx.FillRR(g, card, 10, Color.White);
        Gfx.DrawRR(g, card, 10, Border);

        var iconBg = new Rectangle(card.X + 18, card.Y + 16, 34, 34);
        Gfx.FillRR(g, iconBg, 8, ErrorCont);
        Icons.Draw(g, IconId.FilePdf, iconBg.X + 8, iconBg.Y + 8, 18, Secondary);
        Gfx.String(g, "PDF Header OCR Parser", BodyBd, TextPrimary,
            new Rectangle(iconBg.Right + 10, card.Y + 18, card.Width - 200, 20), StringAlignment.Near);
        var auto = new Rectangle(card.Right - 96, card.Y + 18, 80, 20);
        Gfx.FillRR(g, auto, 10, SuccessTint);
        Gfx.String(g, "Tự động", MicroBold, Success, auto, StringAlignment.Center);

        TextFlow.DrawSimple(g,
            "Tự động trích xuất Tựa đề, Tác giả, Abstract và Funding Grant từ trang đầu văn bản PDF.",
            Caption, TextSecond, new Rectangle(card.X + 18, card.Y + 58, card.Width - 36, 32));

        // Thẻ tệp PDF
        _fileCard = new Rectangle(card.X + 18, card.Y + 92, card.Width - 36, 56);
        Gfx.FillRR(g, _fileCard, 8, SurfaceLow);
        Gfx.DrawRR(g, _fileCard, 8, Border);
        Icons.Draw(g, IconId.Doc, _fileCard.X + 12, _fileCard.Y + 10, 16, Info);
        string name = _pdfFile;
        var nameRect = new Rectangle(_fileCard.X + 36, _fileCard.Y + 8, _fileCard.Width - 76, 16);
        Gfx.String(g, name, SmallBd, TextPrimary, nameRect, StringAlignment.Near);
        Gfx.String(g, "4.2 MB • Đã đối soát OCR trang bìa", Micro, TextMuted,
            new Rectangle(_fileCard.X + 36, _fileCard.Y + 28, _fileCard.Width - 76, 14), StringAlignment.Near);
        Icons.Draw(g, IconId.CheckCircle, _fileCard.Right - 26, _fileCard.Y + 10, 16, Success);

        _btnChange = new Rectangle(card.X + 18, _fileCard.Bottom + 12, 140, 32);
        Gfx.FillRR(g, _btnChange, 6, Card);
        Gfx.DrawRR(g, _btnChange, 6, BorderStrong);
        Icons.Draw(g, IconId.Plus, _btnChange.X + 12, _btnChange.Y + 8, 15, TextSecond);
        Gfx.String(g, "Thay tệp khác", SmallBd, TextSecond,
            new Rectangle(_btnChange.X + 32, _btnChange.Y, _btnChange.Width - 34, _btnChange.Height), StringAlignment.Center);

        _btnEye = new Rectangle(_btnChange.Right + 8, _btnChange.Y, 36, 32);
        Gfx.FillRR(g, _btnEye, 6, Card);
        Gfx.DrawRR(g, _btnEye, 6, BorderStrong);
        Icons.Draw(g, IconId.Eye, _btnEye.X + 10, _btnEye.Y + 8, 16, TextSecond);
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        var p = e.Location;
        if (_btnFetch.Contains(p))
        {
            string doi = DoiInput;
            if (doi.Length < 7)
            {
                SetFetchResult(false, "Mã DOI không hợp lệ — vui lòng kiểm tra định dạng 10.xxxx/xxxxx", "[✗ Chuỗi DOI rút gọn, chưa đạt chuẩn Crossref]");
                Hint?.Invoke("Trích nạp DOI thất bại: mã DOI không đúng định dạng");
                return;
            }
            FetchDoiClicked?.Invoke(doi);
        }
        else if (_btnParse.Contains(p))
        {
            if (!_bibOpen) { _bibOpen = true; _bibBox.Visible = true; Hint?.Invoke("Đã mở vùng dán BibTeX — dán mã rồi bấm Bóc tách"); }
            else ParseBibtexClicked?.Invoke();
            Invalidate();
        }
        else if (_dropZone.Contains(p) && !_bibOpen)
        {
            _bibOpen = true; _bibBox.Visible = true; Invalidate();
            Hint?.Invoke("Đã mở vùng dán BibTeX — dán mã rồi bấm Bóc tách");
        }
        else if (_btnChange.Contains(p))
        {
            ChangeFileClicked?.Invoke();
        }
        else if (_btnEye.Contains(p))
        {
            OcrPreviewClicked?.Invoke();
        }
    }
}

/// <summary>
/// Section 4 — Hồ sơ Minh chứng &amp; Tài liệu Đính kèm (Verification Dossier):
/// 3 thẻ tệp PDF với trạng thái ký điện tử / toàn văn / biên bản + nút tải thêm.
/// </summary>
public sealed class DossierBlock : EpuPanel
{
    public event Action<int>? FileEyeClicked, FileDownloadClicked;
    public event Action? AddDocClicked;
    public event Action<string>? Hint;

    private List<AttachmentModel> _files = new();
    private readonly List<(Rectangle eye, Rectangle dl)> _hits = new();
    private Rectangle _btnAdd;
    private int _headH;

    public DossierBlock() { BackColor = Card; }

    public void SetFiles(IReadOnlyList<AttachmentModel> files)
    {
        _files = new List<AttachmentModel>(files);
        Invalidate();
    }

    public int NeededHeight(int width)
    {
        bool stacked = width < 1080;
        return 56 + (stacked ? 3 * 104 + 2 * 12 : 104) + 20;
    }

    public void Reflow(int width)
    {
        Height = NeededHeight(width);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        _headH = EditorPainting.DrawSectionHeader(g, new Rectangle(20, 4, Width - 40, 48), "4",
            "HỒ SƠ MINH CHỨNG & TÀI LIỆU ĐÍNH KÈM (VERIFICATION DOSSIER)",
            "Định dạng chấp nhận: PDF, DOCX, ZIP tối đa 50MB mỗi tệp. Cần đầy đủ Thư chấp nhận và Toàn văn.");

        _btnAdd = new Rectangle(Width - 268, 12, 248, 32);
        Gfx.FillRR(g, _btnAdd, 6, Card);
        Gfx.DrawRR(g, _btnAdd, 6, BorderStrong);
        Icons.Draw(g, IconId.Plus, _btnAdd.X + 12, _btnAdd.Y + 8, 15, Primary);
        Gfx.String(g, "Tải thêm tài liệu minh chứng", SmallBd, Primary,
            new Rectangle(_btnAdd.X + 32, _btnAdd.Y, _btnAdd.Width - 34, _btnAdd.Height), StringAlignment.Center);

        _hits.Clear();
        bool stacked = Width < 1080;
        int cardW = stacked ? Width - 40 : (Width - 40 - 2 * 12) / 3;

        for (int i = 0; i < _files.Count; i++)
        {
            var f = _files[i];
            int cx = 20 + (stacked ? 0 : i * (cardW + 12));
            int cy = 56 + (stacked ? i * (104 + 12) : 0);
            var card = new Rectangle(cx, cy, cardW, 104);

            Gfx.FillRR(g, card, 10, Color.White);
            Gfx.DrawRR(g, card, 10, Border);

            var (icon, tint) = f.Icon switch
            {
                IconKind.Mail => (IconId.Mail, ErrorCont),
                IconKind.Book => (IconId.Book, InfoTint),
                _ => (IconId.Pencil, PurpleTint)
            };
            var ib = new Rectangle(card.X + 16, card.Y + 14, 32, 32);
            Gfx.FillRR(g, ib, 8, tint);
            Icons.Draw(g, icon, ib.X + 8, ib.Y + 8, 16, tint == ErrorCont ? Secondary : tint == InfoTint ? Info : Purple);

            var nameRect = new Rectangle(ib.Right + 10, card.Y + 14, card.Width - ib.Width - 40, 16);
            Gfx.String(g, f.FileName, SmallBd, TextPrimary, nameRect, StringAlignment.Near);
            Gfx.String(g, f.MetaLine, Micro, TextMuted,
                new Rectangle(ib.Right + 10, card.Y + 32, card.Width - ib.Width - 40, 14), StringAlignment.Near);

            // Pill trạng thái + 2 nút icon
            var stColor = f.StatusKind switch
            {
                ColorKind.Success => Success,
                ColorKind.Info => Info,
                _ => Primary
            };
            var pill = new Rectangle(card.X + 16, card.Y + 62, (int)Gfx.Measure(g, f.StatusLabel, MicroBold).Width + 40, 22);
            Gfx.FillRR(g, pill, 11, stColor == Success ? SuccessTint : InfoTint);
            Icons.Draw(g, stColor == Success ? IconId.FactCheck : IconId.Doc, pill.X + 10, pill.Y + 4, 13, stColor);
            Gfx.String(g, f.StatusLabel, MicroBold, stColor,
                new Rectangle(pill.X + 27, pill.Y, pill.Width - 29, pill.Height), StringAlignment.Center);

            var eye = new Rectangle(card.Right - 78, card.Y + 60, 30, 26);
            var dl = new Rectangle(card.Right - 42, card.Y + 60, 30, 26);
            foreach (var (r, ic) in new[] { (eye, IconId.Eye), (dl, IconId.Download) })
            {
                Gfx.FillRR(g, r, 6, SurfaceLow);
                Icons.Draw(g, ic, r.X + 7, r.Y + 5, 15, TextSecond);
            }
            _hits.Add((eye, dl));
        }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (_btnAdd.Contains(e.Location)) { AddDocClicked?.Invoke(); return; }
        for (int i = 0; i < _hits.Count; i++)
        {
            if (_hits[i].eye.Contains(e.Location)) { FileEyeClicked?.Invoke(i); return; }
            if (_hits[i].dl.Contains(e.Location)) { FileDownloadClicked?.Invoke(i); return; }
        }
        // Click vào thân thẻ tệp → gợi ý chi tiết minh chứng
        for (int i = 0; i < _files.Count; i++)
        {
            int cx = 20 + (stackedLayout ? 0 : i * (cardWidth + 12));
            int cy = 56 + (stackedLayout ? i * (104 + 12) : 0);
            if (new Rectangle(cx, cy, cardWidth, 104).Contains(e.Location))
            {
                Hint?.Invoke($"Minh chứng #{i + 1}: {_files[i].FileName} — {_files[i].MetaLine}");
                return;
            }
        }
    }

    private bool stackedLayout => Width < 1080;
    private int cardWidth => stackedLayout ? Width - 40 : (Width - 40 - 2 * 12) / 3;
}

/// <summary>
/// Thanh hành động dính đáy Màn hình 5: vòng tiến độ hồ sơ + trạng thái lưu nháp
/// bên trái; Hủy bỏ / Lưu nháp [Ctrl+S] / Xem trước / Nộp thẩm định 2 cấp bên phải.
/// </summary>
public sealed class EditorActionBar : EpuPanel
{
    public event Action? CancelClicked, SaveClicked, PreviewClicked, SubmitClicked;
    public event Action<string>? Hint;

    private readonly FlatButton _cancel = new()
    {
        Text = "✕ Hủy bỏ", TextFont = SmallBd, Fill = Color.Transparent,
        TextColor = TextMuted, Size = new Size(92, 36), Radius = 6, UseRipple = true
    };
    private readonly FlatButton _save = new()
    {
        Text = "Lưu nháp", Icon = IconId.Doc, RightBadge = "Ctrl+S", TextFont = SmallBd,
        Fill = Card, BorderColor = BorderStrong, TextColor = TextSecond, Size = new Size(148, 36), Radius = 6
    };
    private readonly FlatButton _preview = new()
    {
        Text = "Xem trước", Icon = IconId.Eye, TextFont = SmallBd,
        Fill = Card, BorderColor = BorderStrong, TextColor = TextSecond, Size = new Size(126, 36), Radius = 6
    };
    private readonly FlatButton _submit = new()
    {
        Text = "NỘP THẨM ĐỊNH 2 CẤP", Icon = IconId.ArrowRight, RightBadge = "Ctrl+Enter",
        TextFont = new Font("Segoe UI", 12.5f, FontStyle.Bold, GraphicsUnit.Pixel),
        Fill = Secondary, TextColor = Color.White, Size = new Size(282, 40), Radius = 6
    };

    private int _percent = 100;
    private int _groups = 4;
    public string DraftTime { get; set; } = "10:28";

    public EditorActionBar()
    {
        Dock = DockStyle.Bottom;
        Height = 64;
        BackColor = Card;

        _cancel.Clicked += (_, _) => { CancelClicked?.Invoke(); Hint?.Invoke("Đã hủy bỏ — quay lại màn hình trước (dữ liệu nháp vẫn được giữ)"); };
        _save.Clicked += (_, _) => SaveClicked?.Invoke();
        _preview.Clicked += (_, _) => { PreviewClicked?.Invoke(); Hint?.Invoke("Mở xem trước hồ sơ ấn phẩm dạng chỉ đọc (FR-PUB-05)"); };
        _submit.Clicked += (_, _) => SubmitClicked?.Invoke();
        Controls.AddRange(new Control[] { _cancel, _save, _preview, _submit });
    }

    public void SetCompletion(int percent, int groups)
    {
        _percent = percent;
        _groups = groups;
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        int right = Width - 20;
        _submit.Location = new Point(right - _submit.Width, (Height - _submit.Height) / 2); right -= _submit.Width + 10;
        _preview.Location = new Point(right - _preview.Width, (Height - _preview.Height) / 2); right -= _preview.Width + 10;
        _save.Location = new Point(right - _save.Width, (Height - _save.Height) / 2); right -= _save.Width + 6;
        _cancel.Location = new Point(right - _cancel.Width, (Height - _cancel.Height) / 2);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        using (var sp = new Pen(Border)) g.DrawLine(sp, 0, 0, Width, 0);

        // ----- Vòng tròn tiến độ -----
        int cx = 34, cy = Height / 2;
        using (var bgPen = new Pen(SurfaceAlt, 5f)) g.DrawEllipse(bgPen, cx - 16, cy - 16, 32, 32);
        using (var arc = new Pen(_percent >= 100 ? Success : Warning, 5f) { StartCap = LineCap.Round })
        {
            var rect = new Rectangle(cx - 16, cy - 16, 32, 32);
            g.DrawArc(arc, rect, -90, 360 * _percent / 100);
        }
        var pctText = $"{_percent}%";
        Gfx.String(g, pctText, MicroBold, _percent >= 100 ? Success : Warning,
            new Rectangle(cx - 16, cy - 8, 32, 16), StringAlignment.Center);

        int x = cx + 28;
        Gfx.String(g, $"Hồ sơ hoàn chỉnh {_percent}%", BodyBd, TextPrimary,
            new Rectangle(x, cy - 18, 190, 18), StringAlignment.Near);
        string sub = _groups >= 4
            ? "Đã điền đủ 4/4 cụm bắt buộc • Sẵn sàng nộp"
            : $"Đã điền {_groups}/4 cụm bắt buộc • Còn thiếu thông tin";
        Gfx.String(g, sub, Micro, _groups >= 4 ? Success : Warning,
            new Rectangle(x, cy + 2, 260, 14), StringAlignment.Near);

        // ----- Trạng thái lưu nháp -----
        x += 268;
        Icons.Draw(g, IconId.CheckCircle, x, cy - 8, 16, Info);
        Gfx.String(g, $"Đã lưu nháp cục bộ ({DraftTime})", Caption, TextSecond,
            new Rectangle(x + 22, cy - 8, 220, 16), StringAlignment.Near);
    }
}

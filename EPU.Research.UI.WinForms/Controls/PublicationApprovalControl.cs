using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Màn hình Quản trị & Thẩm định Ấn phẩm NCKH 2 Cấp (screen_08_publication_approval_workflow).
/// Ánh xạ SRS: FR-PUB-02 (Quy trình thẩm định 2 cấp: Khoa/Bộ môn và Phòng Quản lý Khoa học).
/// Hỗ trợ duyệt, từ chối, yêu cầu sửa đổi, xem lịch sử và mở trình so sánh phiên bản (Diff Viewer).
/// </summary>
public class PublicationApprovalControl : UserControl, INavigatable
{
    private readonly Panel _leftPane = new();
    private readonly Panel _rightPane = new();
    private readonly EpuPanel _headerBlock = new();
    private readonly EpuPanel _statsBar = new();
    private readonly TextBox _txtSearch = new();
    private readonly ListBox _lstQueue = new();
    private readonly EpuPanel _detailCanvas = new();
    private readonly TextBox _txtReviewerNote = new();
    private readonly FlatButton _btnApprove = new();
    private readonly FlatButton _btnReject = new();
    private readonly FlatButton _btnRevise = new();
    private readonly FlatButton _btnDiff = new();
    private readonly FlatButton _btnOpenDetail = new();

    public event EventHandler<string>? StatusHint;
    public event Action<string>? OpenDiffRequested;

    /// <summary>"Mở hồ sơ chi tiết" → HomeForm chuyển sang Hồ sơ Ấn phẩm (Màn hình 4).
    /// Tham số: mã hồ sơ PUB-... của bài đang chọn trong hàng chờ.</summary>
    public event Action<string>? OpenDetailRequested;

    private readonly List<ApprovalQueueItem> _items = new();
    private int _selectedIndex = 0;

    public record ApprovalQueueItem(
        string Code,
        string Title,
        string VnTitle,
        string Author,
        string Department,
        string Venue,
        string Quartile,
        string Version,
        string Level1Status,
        string SubmittedAt,
        string DiffSummary);

    public PublicationApprovalControl()
    {
        Dock = DockStyle.Fill;
        BackColor = Surface;
        DoubleBuffered = true;
        Font = Body;

        SeedDemoQueue();
        BuildUI();
        WireEvents();
    }

    private void SeedDemoQueue()
    {
        _items.Add(new(
            "PUB-2026-0412",
            "Advanced Battery Thermal Management System for Fast-Charging Electric Vehicles",
            "Hệ thống quản lý nhiệt pin tiên tiến cho xe điện sạc nhanh",
            "PGS.TS. Nguyễn Văn A • CB201201 (First Author)",
            "Khoa Hệ thống điện • Bộ môn Ô tô điện",
            "IEEE Transactions on Power Delivery (Elsevier/Scopus)",
            "Q1",
            "v2.0",
            "Cấp 1 đã thông qua (10/03/2026)",
            "Hôm nay 09:15",
            "Đã cập nhật minh chứng hợp lệ, điều chỉnh vai trò CRediT"));

        _items.Add(new(
            "PUB-2026-0398",
            "Multi-Agent Reinforcement Learning for Microgrid Energy Scheduling Under Uncertainty",
            "Học tăng cường đa tác tử trong điều độ năng lượng lưới điện vi mô",
            "TS. Trần Văn B • CB201504 (Corresponding)",
            "Khoa Năng lượng • Bộ môn Năng lượng tái tạo",
            "Applied Energy (Elsevier)",
            "Q1",
            "v1.0",
            "Chờ thẩm định Khoa (Cấp 1)",
            "11/03/2026 14:20",
            "Bản nộp đầu tiên chờ Khoa xác nhận phân loại"));

        _items.Add(new(
            "PUB-2026-0385",
            "Design and Optimization of Axial Flux Permanent Magnet Synchronous Generator for Small Wind Turbines",
            "Thiết kế máy phát đồng bộ nam châm vĩnh cửu từ thông dọc trục cho turbine gió nhỏ",
            "ThS. Lê Hoàng C • CB201912",
            "Khoa Kỹ thuật cơ khí",
            "Energies (MDPI)",
            "Q2",
            "v1.1",
            "Yêu cầu sửa đổi Cấp 1",
            "09/03/2026 10:45",
            "Cần bổ sung quyết định giao đề tài và minh chứng kinh phí"));

        _items.Add(new(
            "PUB-2026-0370",
            "IoT Edge Computing Node for Real-time Transmission Line Fault Localization",
            "Nút tính toán biên IoT định vị sự cố đường dây truyền tải thời gian thực",
            "PGS.TS. Phạm Thị D • CB201108",
            "Khoa Công nghệ thông tin",
            "IEEE Sensors Journal",
            "Q1",
            "v2.0",
            "Cấp 1 đã thông qua (08/03/2026)",
            "07/03/2026 16:30",
            "Đã xác thực dữ liệu OpenAlex và số trích dẫn Scopus"));
    }

    private void BuildUI()
    {
        // Top Header
        _headerBlock.Dock = DockStyle.Top;
        _headerBlock.Height = 84;
        _headerBlock.BackColor = Card;
        _headerBlock.Paint += PaintHeader;

        // Stats KPI bar
        _statsBar.Dock = DockStyle.Top;
        _statsBar.Height = 72;
        _statsBar.BackColor = Surface;
        _statsBar.Paint += PaintStatsBar;

        // Left Queue List Pane (380px)
        _leftPane.Dock = DockStyle.Left;
        _leftPane.Width = 380;
        _leftPane.BackColor = Card;
        _leftPane.Padding = new Padding(12);

        _txtSearch.Dock = DockStyle.Top;
        _txtSearch.Font = Small;
        _txtSearch.PlaceholderText = "Tìm theo mã, tác giả, tiêu đề bài báo...";
        _txtSearch.Height = 32;

        _lstQueue.Dock = DockStyle.Fill;
        _lstQueue.DrawMode = DrawMode.OwnerDrawFixed;
        _lstQueue.ItemHeight = 88;
        _lstQueue.BorderStyle = BorderStyle.None;
        _lstQueue.BackColor = Card;
        _lstQueue.DrawItem += DrawQueueItem;
        _lstQueue.SelectedIndexChanged += (_, _) =>
        {
            if (_lstQueue.SelectedIndex >= 0)
            {
                _selectedIndex = _lstQueue.SelectedIndex;
                _detailCanvas.Invalidate();
            }
        };

        foreach (var item in _items)
            _lstQueue.Items.Add(item.Code);
        if (_lstQueue.Items.Count > 0) _lstQueue.SelectedIndex = 0;

        _leftPane.Controls.Add(_lstQueue);
        _leftPane.Controls.Add(_txtSearch);

        // Right Detail Inspection Pane
        _rightPane.Dock = DockStyle.Fill;
        _rightPane.BackColor = Surface;
        _rightPane.Padding = new Padding(16);

        _detailCanvas.Dock = DockStyle.Fill;
        _detailCanvas.BackColor = Card;
        _detailCanvas.Paint += PaintDetailCanvas;

        // Bottom Reviewer Action Bar inside Right Pane
        var bottomBar = new Panel { Dock = DockStyle.Bottom, Height = 90, BackColor = SurfaceAlt, Padding = new Padding(12) };
        _txtReviewerNote.Dock = DockStyle.Top;
        _txtReviewerNote.Height = 34;
        _txtReviewerNote.Font = Small;
        _txtReviewerNote.PlaceholderText = "Nhập ý kiến thẩm định Phòng QLKH, số quyết định phê duyệt hoặc yêu cầu bổ sung nếu có...";

        var actionRow = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 40, FlowDirection = FlowDirection.RightToLeft };
        
        _btnApprove.Text = "✓ Phê duyệt (Cấp 2)";
        _btnApprove.TextFont = SmallBd;
        _btnApprove.Fill = Primary;
        _btnApprove.TextColor = Color.White;
        _btnApprove.Size = new Size(160, 34);

        _btnRevise.Text = "↺ Yêu cầu sửa đổi";
        _btnRevise.TextFont = SmallBd;
        _btnRevise.Fill = Warning;
        _btnRevise.TextColor = Color.White;
        _btnRevise.Size = new Size(140, 34);

        _btnReject.Text = "✕ Từ chối";
        _btnReject.TextFont = SmallBd;
        _btnReject.Fill = Danger;
        _btnReject.TextColor = Color.White;
        _btnReject.Size = new Size(100, 34);

        _btnDiff.Text = "☍ So sánh Version Diff";
        _btnDiff.TextFont = SmallBd;
        _btnDiff.Fill = PrimaryCont;
        _btnDiff.TextColor = Color.White;
        _btnDiff.Size = new Size(180, 34);

        _btnOpenDetail.Text = "Mở hồ sơ chi tiết";
        _btnOpenDetail.TextFont = SmallBd;
        _btnOpenDetail.Fill = Color.White;
        _btnOpenDetail.BorderColor = Border;
        _btnOpenDetail.TextColor = TextSecond;
        _btnOpenDetail.Size = new Size(158, 34);

        actionRow.Controls.AddRange(new Control[] { _btnApprove, _btnRevise, _btnReject, _btnDiff, _btnOpenDetail });
        bottomBar.Controls.Add(_txtReviewerNote);
        bottomBar.Controls.Add(actionRow);

        _rightPane.Controls.Add(_detailCanvas);
        _rightPane.Controls.Add(bottomBar);

        Controls.Add(_rightPane);
        Controls.Add(_leftPane);
        Controls.Add(_statsBar);
        Controls.Add(_headerBlock);
    }

    private void WireEvents()
    {
        _btnApprove.Clicked += (_, _) =>
        {
            var cur = CurrentItem;
            MessageBox.Show($"Đã phê duyệt Cấp 2 cho bài báo [{cur.Code}].\nĐã cộng điểm MCDA và gửi thông báo tới tác giả.",
                "Phê duyệt thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
            StatusHint?.Invoke(this, $"Đã phê duyệt chính thức {cur.Code} — FR-PUB-02");
        };

        _btnRevise.Clicked += (_, _) =>
        {
            var cur = CurrentItem;
            var note = string.IsNullOrWhiteSpace(_txtReviewerNote.Text) ? "Yêu cầu bổ sung quyết định giao đề tài" : _txtReviewerNote.Text;
            MessageBox.Show($"Đã chuyển bài [{cur.Code}] sang trạng thái Yêu cầu sửa đổi.\nÝ kiến: {note}",
                "Yêu cầu bổ sung", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            StatusHint?.Invoke(this, $"Đã gửi yêu cầu sửa đổi cho {cur.Code}");
        };

        _btnReject.Clicked += (_, _) =>
        {
            var cur = CurrentItem;
            MessageBox.Show($"Đã từ chối bài báo [{cur.Code}]. Lý do đã được lưu vào hồ sơ audit log.",
                "Từ chối bài nộp", MessageBoxButtons.OK, MessageBoxIcon.Error);
            StatusHint?.Invoke(this, $"Đã từ chối phê duyệt {cur.Code}");
        };

        _btnDiff.Clicked += (_, _) =>
        {
            var cur = CurrentItem;
            OpenDiffRequested?.Invoke(cur.Code);
            StatusHint?.Invoke(this, $"Mở trình so sánh phiên bản (Diff Viewer) cho {cur.Code}");
        };

        // Liên kết chéo Màn hình 8 → 4: xem hồ sơ ấn phẩm chi tiết của bài đang thẩm định
        _btnOpenDetail.Clicked += (_, _) =>
        {
            var cur = CurrentItem;
            OpenDetailRequested?.Invoke(cur.Code);
            StatusHint?.Invoke(this, $"Mở Hồ sơ ấn phẩm chi tiết {cur.Code} — FR-PUB-05/06");
        };
    }

    private ApprovalQueueItem CurrentItem => _items[Math.Clamp(_selectedIndex, 0, _items.Count - 1)];

    private void PaintHeader(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        Gfx.String(g, "EPU Research Hub  ›  Quản trị & Thẩm định  ›  Thẩm định & Phê duyệt Ấn phẩm NCKH", Small, TextMuted, new Rectangle(16, 12, 700, 20), StringAlignment.Near);
        Gfx.String(g, "HỆ THỐNG THẨM ĐỊNH & PHÊ DUYỆT ẤN PHẨM 2 CẤP", H1, Primary, new Rectangle(16, 34, 750, 26), StringAlignment.Near);
        Gfx.String(g, "Quy trình độc lập 2 cấp: Cấp 1 (Khoa / Bộ môn chuyên môn) và Cấp 2 (Phòng QLKH thẩm định pháp lý & CSDL quốc tế).", Small, TextSecond, new Rectangle(16, 60, 850, 20), StringAlignment.Near);
    }

    private void PaintStatsBar(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        int w = (_statsBar.Width - 48) / 4;
        int y = 8;
        int h = 56;

        DrawStatTile(g, new Rectangle(16, y, w, h), "Chờ Cấp 1 (Khoa)", "05 hồ sơ mới", PrimaryCont, Color.White);
        DrawStatTile(g, new Rectangle(24 + w, y, w, h), "Chờ Cấp 2 (QLKH)", "03 đang thẩm định", Secondary, Color.White);
        DrawStatTile(g, new Rectangle(32 + w * 2, y, w, h), "Yêu cầu sửa đổi (v2)", "04 chờ tác giả", Warning, Color.White);
        DrawStatTile(g, new Rectangle(40 + w * 3, y, w, h), "Đã duyệt trong tháng", "28 công trình", Success, Color.White);
    }

    private static void DrawStatTile(Graphics g, Rectangle r, string label, string val, Color fill, Color txt)
    {
        Gfx.FillRR(g, r, 8, Card);
        Gfx.DrawRR(g, r, 8, Border);
        using var barBrush = new SolidBrush(fill);
        g.FillRectangle(barBrush, r.X, r.Y, 6, r.Height);

        Gfx.String(g, label.ToUpperInvariant(), CaptionBd, TextMuted, new Rectangle(r.X + 14, r.Y + 8, r.Width - 20, 16), StringAlignment.Near);
        Gfx.String(g, val, SmallBd, TextPrimary, new Rectangle(r.X + 14, r.Y + 28, r.Width - 20, 20), StringAlignment.Near);
    }

    private void DrawQueueItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= _items.Count) return;
        var item = _items[e.Index];
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        bool sel = (e.State & DrawItemState.Selected) != 0;
        using (var bg = new SolidBrush(sel ? SurfaceAlt : Card))
            g.FillRectangle(bg, e.Bounds);

        if (sel)
        {
            using var activeBar = new SolidBrush(Primary);
            g.FillRectangle(activeBar, e.Bounds.X, e.Bounds.Y, 4, e.Bounds.Height);
        }

        using var sep = new Pen(BorderLight);
        g.DrawLine(sep, e.Bounds.X, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);

        Gfx.String(g, item.Code, SmallBd, Primary, new Rectangle(e.Bounds.X + 12, e.Bounds.Y + 6, 140, 18), StringAlignment.Near);
        Gfx.String(g, item.SubmittedAt, Caption, TextMuted, new Rectangle(e.Bounds.Right - 120, e.Bounds.Y + 6, 110, 18), StringAlignment.Far);

        Gfx.String(g, item.Title, SmallBd, TextPrimary, new Rectangle(e.Bounds.X + 12, e.Bounds.Y + 24, e.Bounds.Width - 24, 38), StringAlignment.Near);

        // Badge
        var br = new Rectangle(e.Bounds.X + 12, e.Bounds.Y + 64, 46, 18);
        Gfx.FillRR(g, br, 4, item.Quartile == "Q1" ? BadgeQ1 : BadgeQ2);
        Gfx.String(g, item.Quartile, CaptionBd, Color.White, br, StringAlignment.Center);

        Gfx.String(g, item.Level1Status, Caption, TextMuted, new Rectangle(e.Bounds.X + 66, e.Bounds.Y + 64, e.Bounds.Width - 76, 18), StringAlignment.Near);
    }

    private void PaintDetailCanvas(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        var item = CurrentItem;
        int p = 20;

        // Header info
        var codeBox = new Rectangle(p, p, 110, 24);
        Gfx.FillRR(g, codeBox, 4, Primary);
        Gfx.String(g, item.Code, SmallBd, Color.White, codeBox, StringAlignment.Center);

        Gfx.String(g, $"Phiên bản: {item.Version}  •  {item.SubmittedAt}", Small, TextMuted, new Rectangle(p + 120, p + 2, 350, 20), StringAlignment.Near);

        var stBox = new Rectangle(_detailCanvas.Width - p - 220, p, 220, 24);
        Gfx.FillRR(g, stBox, 4, SurfaceAlt);
        Gfx.String(g, "✓ " + item.Level1Status, SmallBd, Success, stBox, StringAlignment.Center);

        // Title
        Gfx.String(g, item.Title, H2, TextPrimary, new Rectangle(p, p + 36, _detailCanvas.Width - p * 2, 48), StringAlignment.Near);
        Gfx.String(g, item.VnTitle, Small, TextSecond, new Rectangle(p, p + 84, _detailCanvas.Width - p * 2, 22), StringAlignment.Near);

        // Metadata grid
        int y = p + 116;
        DrawMetaRow(g, p, y, "Tác giả chính:", item.Author, "Đơn vị:", item.Department);
        DrawMetaRow(g, p, y + 32, "Nơi công bố:", item.Venue, "Phân vị & IF:", $"{item.Quartile} (Scopus/WoS) • IF: 7.842");

        // Box: Đối soát dữ liệu CSDL quốc tế
        y += 76;
        var auditBox = new Rectangle(p, y, _detailCanvas.Width - p * 2, 130);
        Gfx.FillRR(g, auditBox, 8, SurfaceAlt);
        Gfx.DrawRR(g, auditBox, 8, Border);

        Gfx.String(g, "KẾT QUẢ ĐỐI SOÁT TỰ ĐỘNG VỚI CSDL QUỐC TẾ (CROSSREF / SCOPUS)", SmallBd, Primary, new Rectangle(p + 16, y + 12, auditBox.Width - 32, 20), StringAlignment.Near);
        Gfx.String(g, "• Trạng thái Crossref DOI: 100% khớp siêu dữ liệu (Title, Authors, ISSN, Volume/Issue)", Small, TextPrimary, new Rectangle(p + 16, y + 36, auditBox.Width - 32, 20), StringAlignment.Near);
        Gfx.String(g, "• Trùng lặp nội dung iThenticate / Turnitin: 7.2% (Đạt tiêu chuẩn < 20% theo QĐ 412)", Small, Success, new Rectangle(p + 16, y + 58, auditBox.Width - 32, 20), StringAlignment.Near);
        Gfx.String(g, "• Minh chứng nộp kèm: Toàn văn PDF (Có gắn dấu watermark EPU) + Hợp đồng xuất bản", Small, TextPrimary, new Rectangle(p + 16, y + 80, auditBox.Width - 32, 20), StringAlignment.Near);
        Gfx.String(g, $"• Ghi chú biến động phiên bản: {item.DiffSummary}", SmallBd, Secondary, new Rectangle(p + 16, y + 102, auditBox.Width - 32, 20), StringAlignment.Near);

        // Quy đổi điểm MCDA dự kiến
        y += 144;
        var scoreBox = new Rectangle(p, y, _detailCanvas.Width - p * 2, 80);
        Gfx.FillRR(g, scoreBox, 8, Card);
        Gfx.DrawRR(g, scoreBox, 8, Border);
        Gfx.String(g, "DỰ KIẾN QUY ĐỔI GIỜ NCKH & KHEN THƯỞNG (QĐ 412/QĐ-ĐHDL):", CaptionBd, TextMuted, new Rectangle(p + 16, y + 10, scoreBox.Width - 32, 18), StringAlignment.Near);
        Gfx.String(g, "+250 Giờ NCKH (Đạt 100% định mức năm)", H2, Primary, new Rectangle(p + 16, y + 32, 350, 36), StringAlignment.Near);
        Gfx.String(g, "Mức thưởng đề xuất: 40.000.000 VNĐ", H2, Secondary, new Rectangle(p + 380, y + 32, 350, 36), StringAlignment.Near);
    }

    private void DrawMetaRow(Graphics g, int x, int y, string lbl1, string val1, string lbl2, string val2)
    {
        int colW = (_detailCanvas.Width - x * 2) / 2;
        Gfx.String(g, lbl1, CaptionBd, TextMuted, new Rectangle(x, y, 100, 18), StringAlignment.Near);
        Gfx.String(g, val1, SmallBd, TextPrimary, new Rectangle(x + 100, y, colW - 100, 18), StringAlignment.Near);

        Gfx.String(g, lbl2, CaptionBd, TextMuted, new Rectangle(x + colW, y, 100, 18), StringAlignment.Near);
        Gfx.String(g, val2, SmallBd, TextPrimary, new Rectangle(x + colW + 100, y, colW - 100, 18), StringAlignment.Near);
    }

    public void OnNavigatedTo(object? parameter = null)
    {
        if (parameter is string code && !string.IsNullOrWhiteSpace(code))
        {
            int idx = _items.FindIndex(i => i.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
            if (idx >= 0)
            {
                _lstQueue.SelectedIndex = idx;
            }
        }
    }
}

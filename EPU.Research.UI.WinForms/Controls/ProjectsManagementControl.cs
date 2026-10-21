using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Màn hình Quản lý Đề tài & Dự án NCKH các cấp (screen_11_research_projects_management).
/// Hỗ trợ quản lý vòng đời đề tài (Thuyết minh, Thẩm định, Triển khai, Giải ngân, Nghiệm thu).
/// </summary>
public class ProjectsManagementControl : UserControl, INavigatable
{
    private readonly EpuPanel _scrollContainer = new() { AutoScroll = true, BackColor = Surface };
    private readonly EpuPanel _header = new();
    private readonly EpuPanel _statsBar = new();
    private readonly EpuPanel _filterBar = new();
    private readonly EpuPanel _cardsContainer = new();
    private readonly FlatButton _btnNewProject = new();

    public event EventHandler<string>? StatusHint;
    public event Action? NewProjectRequested;

    public record ProjectItem(
        string Code,
        string Title,
        string Level,
        string Leader,
        string Department,
        string Budget,
        string Spent,
        int ProgressPercent,
        string Status,
        Color StatusColor);

    private readonly List<ProjectItem> _projects = new();

    public ProjectsManagementControl()
    {
        Dock = DockStyle.Fill;
        BackColor = Surface;
        DoubleBuffered = true;
        Font = Body;

        SeedDemoProjects();
        BuildUI();
        WireEvents();
    }

    private void SeedDemoProjects()
    {
        _projects.Add(new(
            "EPU-2025-NN01",
            "Nghiên cứu làm chủ công nghệ điều khiển và bảo vệ rơ-le số thích nghi cho trạm biến áp thông minh 500kV",
            "Cấp Nhà nước",
            "PGS.TS. Nguyễn Văn A",
            "Khoa Hệ thống điện",
            "3.850.000.000 VNĐ",
            "2.100.000.000 VNĐ",
            65,
            "Đang triển khai",
            Success));

        _projects.Add(new(
            "BCT-2024-RD08",
            "Ứng dụng trí tuệ nhân tạo dự báo phụ tải điện tử và công suất phát điện gió miền Bắc",
            "Cấp Bộ Công Thương",
            "TS. Trần Văn B",
            "Khoa Công nghệ thông tin",
            "1.450.000.000 VNĐ",
            "1.200.000.000 VNĐ",
            85,
            "Chuẩn bị nghiệm thu",
            Primary));

        _projects.Add(new(
            "EVN-2025-HD12",
            "Phát triển hệ thống pin lưu trữ năng lượng BESS tích hợp lưới phân phối thông minh đảo Phú Quý",
            "Hợp đồng Doanh nghiệp (EVN)",
            "PGS.TS. Lê Hoàng C",
            "Khoa Năng lượng tái tạo",
            "2.200.000.000 VNĐ",
            "850.000.000 VNĐ",
            40,
            "Đang giải ngân đợt 2",
            Warning));

        _projects.Add(new(
            "EPU-2025-T04",
            "Nghiên cứu chế tạo thiết bị giám sát trực tuyến độ phóng điện cục bộ (PD) cho cáp ngầm cao thế",
            "Cấp Cơ sở EPU",
            "ThS. Phạm Thị D",
            "Khoa Kỹ thuật điện",
            "120.000.000 VNĐ",
            "60.000.000 VNĐ",
            50,
            "Đang triển khai",
            Success));
    }

    private void BuildUI()
    {
        _scrollContainer.Dock = DockStyle.Fill;

        // 1. Header
        _header.Dock = DockStyle.Top;
        _header.Height = 88;
        _header.BackColor = Card;
        _header.Paint += (s, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            Gfx.String(g, "EPU Research Hub  ›  Tác vụ Nghiên cứu  ›  Quản lý Đề tài & Dự án NCKH các cấp  [FR-PROJ-01]", Small, TextMuted, new Rectangle(16, 12, 750, 20), StringAlignment.Near);
            Gfx.String(g, "HỆ THỐNG QUẢN LÝ ĐỀ TÀI & DỰ ÁN NCKH CÁC CẤP (EPU-RPMS)", H1, Primary, new Rectangle(16, 36, 750, 26), StringAlignment.Near);
            Gfx.String(g, "Theo dõi vòng đời đề tài từ thuyết minh, giải ngân kinh phí đến nghiệm thu và liên kết sản phẩm ISI/Scopus tự động.", Small, TextSecond, new Rectangle(16, 62, 850, 20), StringAlignment.Near);
        };

        _btnNewProject.Text = "+ Đăng ký Đề tài Mới (Ctrl+Shift+P)";
        _btnNewProject.TextFont = SmallBd;
        _btnNewProject.Fill = Secondary;
        _btnNewProject.TextColor = Color.White;
        _btnNewProject.Size = new Size(260, 36);
        _btnNewProject.Location = new Point(1100, 26);
        _btnNewProject.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _header.Controls.Add(_btnNewProject);

        // 2. Stats KPI Strip
        _statsBar.Dock = DockStyle.Top;
        _statsBar.Height = 86;
        _statsBar.BackColor = Surface;
        _statsBar.Paint += PaintStatsBar;

        // 3. Cards Container
        _cardsContainer.Dock = DockStyle.Top;
        _cardsContainer.Height = 600;
        _cardsContainer.BackColor = Surface;
        _cardsContainer.Paint += PaintProjectsList;

        _scrollContainer.Controls.Add(_cardsContainer);
        _scrollContainer.Controls.Add(_statsBar);
        _scrollContainer.Controls.Add(_header);

        Controls.Add(_scrollContainer);
    }

    private void WireEvents()
    {
        _btnNewProject.Clicked += (_, _) =>
        {
            NewProjectRequested?.Invoke();
            using var dlg = new ProjectCreateDialog();
            if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
            {
                StatusHint?.Invoke(this, "Đã khởi tạo hồ sơ thuyết minh đề tài NCKH mới thành công — FR-PROJ-01");
            }
        };
    }

    private void PaintStatsBar(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        int p = 16;
        int gap = 12;
        int w = (_statsBar.Width - p * 2 - gap * 3) / 4;
        int h = 70;

        DrawMiniKpi(g, new Rectangle(p, 8, w, h), "TỔNG KINH PHÍ ĐỀ TÀI", "7.62 Tỷ", "4 Cấp tài trợ (NN, Bộ, EVN, EPU)", Primary);
        DrawMiniKpi(g, new Rectangle(p + (w + gap), 8, w, h), "ĐỀ TÀI ĐANG TRIỂN KHAI", "18", "6 Đề tài trọng điểm", BadgeQ1);
        DrawMiniKpi(g, new Rectangle(p + (w + gap) * 2, 8, w, h), "CHỜ XÉT DUYỆT THUYẾT MINH", "07", "Hội đồng xét trong tháng", Warning);
        DrawMiniKpi(g, new Rectangle(p + (w + gap) * 3, 8, w, h), "SẢN PHẨM CAM KẾT (ISI/SCOPUS)", "34 bài Q1/Q2", "Tỷ lệ hoàn thành: 91.2%", Success);
    }

    private static void DrawMiniKpi(Graphics g, Rectangle r, string title, string val, string sub, Color accent)
    {
        Gfx.FillRR(g, r, 6, Card);
        Gfx.DrawRR(g, r, 6, Border);

        using var bar = new SolidBrush(accent);
        g.FillRectangle(bar, r.X, r.Y, 5, r.Height);

        Gfx.String(g, title, CaptionBd, TextMuted, new Rectangle(r.X + 14, r.Y + 8, r.Width - 20, 16), StringAlignment.Near);
        Gfx.String(g, val, SmallBd, TextPrimary, new Rectangle(r.X + 14, r.Y + 26, r.Width - 20, 20), StringAlignment.Near);
        Gfx.String(g, sub, Caption, TextSecond, new Rectangle(r.X + 14, r.Y + 46, r.Width - 20, 16), StringAlignment.Near);
    }

    private void PaintProjectsList(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        int p = 16;
        int w = _cardsContainer.Width - p * 2;
        int y = 8;
        int cardH = 130;

        foreach (var proj in _projects)
        {
            var r = new Rectangle(p, y, w, cardH);
            Gfx.FillRR(g, r, 8, Card);
            Gfx.DrawRR(g, r, 8, Border);

            // Left strip
            using var bar = new SolidBrush(proj.StatusColor);
            g.FillRectangle(bar, r.X, r.Y, 5, r.Height);

            // Code & Level
            var codeBox = new Rectangle(r.X + 16, y + 12, 120, 22);
            Gfx.FillRR(g, codeBox, 4, SurfaceAlt);
            Gfx.String(g, proj.Code, CaptionBd, Primary, codeBox, StringAlignment.Center);

            var lvlBox = new Rectangle(r.X + 145, y + 12, 130, 22);
            Gfx.FillRR(g, lvlBox, 4, PrimaryCont);
            Gfx.String(g, proj.Level, CaptionBd, Color.White, lvlBox, StringAlignment.Center);

            var stBox = new Rectangle(r.Right - 180, y + 12, 160, 22);
            Gfx.FillRR(g, stBox, 4, WithAlpha(proj.StatusColor, 30));
            Gfx.String(g, "● " + proj.Status, CaptionBd, proj.StatusColor, stBox, StringAlignment.Center);

            // Title
            Gfx.String(g, proj.Title, SmallBd, TextPrimary, new Rectangle(r.X + 16, y + 40, r.Width - 200, 24), StringAlignment.Near);

            // Metadata
            Gfx.String(g, $"Chủ nhiệm: {proj.Leader}  •  Đơn vị: {proj.Department}", Small, TextSecond, new Rectangle(r.X + 16, y + 68, r.Width - 200, 20), StringAlignment.Near);

            // Budget & Progress
            Gfx.String(g, $"Tổng kinh phí: {proj.Budget}  (Đã giải ngân: {proj.Spent})", SmallBd, Primary, new Rectangle(r.X + 16, y + 92, 450, 20), StringAlignment.Near);

            // Progress Bar
            int pbX = r.Right - 220;
            int pbY = y + 74;
            Gfx.String(g, $"Tiến độ: {proj.ProgressPercent}%", CaptionBd, TextPrimary, new Rectangle(pbX, pbY - 20, 200, 16), StringAlignment.Far);
            var track = new Rectangle(pbX, pbY, 200, 10);
            Gfx.FillRR(g, track, 5, SurfaceAlt);
            using var fill = new SolidBrush(proj.StatusColor);
            g.FillRectangle(fill, pbX, pbY, 200 * proj.ProgressPercent / 100, 10);

            y += cardH + 12;
        }
    }

    public void OnNavigatedTo(object? parameter = null)
    {
        _statsBar.Invalidate();
        _cardsContainer.Invalidate();
    }
}

/// <summary>Modal Đăng ký Đề tài NCKH Mới (screen_11_research_project_create_modal).</summary>
public sealed class ProjectCreateDialog : Form
{
    public ProjectCreateDialog()
    {
        Text = "Đăng ký Đề tài Nghiên cứu Khoa học Mới — EPU Research Hub";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(820, 620);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Card;

        var header = new Panel { Dock = DockStyle.Top, Height = 75, BackColor = PrimaryCont, Padding = new Padding(20) };
        header.Paint += (s, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            Gfx.String(g, "KHỞI TẠO THUYẾT MINH ĐỀ TÀI NCKH MỚI (FR-PROJ-01)", H2, Color.White, new Rectangle(20, 16, 750, 26), StringAlignment.Near);
            Gfx.String(g, "Thiết lập cam kết sản phẩm đầu ra (Scopus Q1/Q2, giải pháp hữu ích) theo Quyết định số 412/QĐ-ĐHDL.", Small, SurfaceAlt, new Rectangle(20, 42, 750, 20), StringAlignment.Near);
        };

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24), BackColor = Card, AutoScroll = true };

        var lblName = new Label { Text = "Tên đề tài nghiên cứu khoa học:", Font = SmallBd, Location = new Point(20, 15), AutoSize = true };
        var txtName = new TextBox { Font = Small, Location = new Point(20, 36), Size = new Size(760, 32), PlaceholderText = "Nhập tên đầy đủ của đề tài..." };

        var lblLevel = new Label { Text = "Cấp quản lý đề tài:", Font = SmallBd, Location = new Point(20, 78), AutoSize = true };
        var cboLevel = new ComboBox { Font = Small, Location = new Point(20, 100), Size = new Size(360, 32), DropDownStyle = ComboBoxStyle.DropDownList };
        cboLevel.Items.AddRange(new object[] { "Cấp Nhà nước (NAFOSTED/Bộ KH&CN)", "Cấp Bộ Công Thương / Tập đoàn EVN", "Hợp đồng Chuyển giao Doanh nghiệp", "Cấp Cơ sở ĐH Điện Lực" });
        cboLevel.SelectedIndex = 1;

        var lblBudget = new Label { Text = "Tổng kinh phí dự toán (VNĐ):", Font = SmallBd, Location = new Point(410, 78), AutoSize = true };
        var txtBudget = new TextBox { Font = Small, Location = new Point(410, 100), Size = new Size(370, 32), Text = "850.000.000" };

        var lblLeader = new Label { Text = "Chủ nhiệm đề tài (Mã CB / Họ tên):", Font = SmallBd, Location = new Point(20, 142), AutoSize = true };
        var txtLeader = new TextBox { Font = Small, Location = new Point(20, 164), Size = new Size(360, 32), Text = "CB201201 — PGS.TS. Nguyễn Văn A" };

        var lblDeliverable = new Label { Text = "Cam kết sản phẩm đầu ra:", Font = SmallBd, Location = new Point(410, 142), AutoSize = true };
        var txtDeliverable = new TextBox { Font = Small, Location = new Point(410, 164), Size = new Size(370, 32), Text = "02 bài báo Scopus Q1 + 01 Bằng độc quyền giải pháp hữu ích" };

        var lblSummary = new Label { Text = "Tóm tắt mục tiêu & nội dung nghiên cứu:", Font = SmallBd, Location = new Point(20, 206), AutoSize = true };
        var txtSummary = new TextBox { Font = Small, Location = new Point(20, 228), Size = new Size(760, 120), Multiline = true, PlaceholderText = "Trình bày ngắn gọn tính cấp thiết và giải pháp kỹ thuật dự kiến thực hiện..." };

        body.Controls.AddRange(new Control[] { lblName, txtName, lblLevel, cboLevel, lblBudget, txtBudget, lblLeader, txtLeader, lblDeliverable, txtDeliverable, lblSummary, txtSummary });

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 64, BackColor = SurfaceAlt, Padding = new Padding(16) };
        var btnSubmit = new FlatButton { Text = "✓ Nộp Thuyết minh Đề tài", TextFont = SmallBd, Fill = Primary, TextColor = Color.White, Size = new Size(200, 34), Location = new Point(580, 14), Anchor = AnchorStyles.Top | AnchorStyles.Right };
        var btnCancel = new FlatButton { Text = "Hủy bỏ (Esc)", TextFont = SmallBd, Fill = Surface, TextColor = TextPrimary, Size = new Size(110, 34), Location = new Point(460, 14), Anchor = AnchorStyles.Top | AnchorStyles.Right };

        btnSubmit.Clicked += (_, _) =>
        {
            MessageBox.Show("Đã nộp thuyết minh đề tài thành công.\nHồ sơ đang được chuyển tới Hội đồng Khoa học cấp đơn vị xét duyệt.", "Đăng ký thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
            Close();
        };

        btnCancel.Clicked += (_, _) => Close();
        footer.Controls.AddRange(new Control[] { btnSubmit, btnCancel });

        Controls.Add(body);
        Controls.Add(footer);
        Controls.Add(header);
    }
}

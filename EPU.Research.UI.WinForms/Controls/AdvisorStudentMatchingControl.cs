using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Cổng kết nối Giảng viên Hướng dẫn & Đề tài NCKH Sinh viên (screen_13_advisor_student_matching).
/// Hỗ trợ ghép nối sinh viên với đề tài, xem chỉ tiêu hướng dẫn còn trống và gửi đơn xin hướng dẫn.
/// </summary>
public class AdvisorStudentMatchingControl : UserControl, INavigatable
{
    private readonly EpuPanel _scrollContainer = new() { AutoScroll = true, BackColor = Surface };
    private readonly EpuPanel _header = new();
    private readonly EpuPanel _statsBar = new();
    private readonly EpuPanel _cardsContainer = new();
    private readonly FlatButton _btnNewRequest = new();

    public event EventHandler<string>? StatusHint;
    public event Action? NewRequestRequested;

    public record AdvisorCardItem(
        string Name,
        string Title,
        string Department,
        string ResearchInterest,
        int QuotaMax,
        int QuotaUsed,
        string OpenLab,
        string ActiveTopics,
        bool Accepting);

    private readonly List<AdvisorCardItem> _advisors = new();

    public AdvisorStudentMatchingControl()
    {
        Dock = DockStyle.Fill;
        BackColor = Surface;
        DoubleBuffered = true;
        Font = Body;

        SeedDemoAdvisors();
        BuildUI();
        WireEvents();
    }

    private void SeedDemoAdvisors()
    {
        _advisors.Add(new(
            "PGS.TS. Nguyễn Văn A",
            "Giảng viên Cao cấp • Trưởng PTN Trọng điểm",
            "Khoa Hệ thống điện",
            "Xe điện thông minh, Quản lý nhiệt pin BESS, Lưới điện vi mô Microgrid",
            5,
            3,
            "Lab EPU-ElectricVehicles (Nhà B, P.302)",
            "Đề tài: Tối ưu sạc nhanh pin Lithium-Ion xe điện tại trạm biến áp",
            true));

        _advisors.Add(new(
            "TS. Trần Văn B",
            "Phó Trưởng khoa • Trưởng Bộ môn Khoa học máy tính",
            "Khoa Công nghệ thông tin",
            "AI trong dự báo phụ tải, IoT Edge Computing, Computer Vision an toàn lưới",
            6,
            4,
            "Lab AI & Data Science (Nhà E, P.504)",
            "Đề tài: Phát hiện phóng điện cục bộ từ ảnh nhiệt Flycam bằng YOLOv10",
            true));

        _advisors.Add(new(
            "PGS.TS. Lê Hoàng C",
            "Giảng viên Cao cấp",
            "Khoa Năng lượng tái tạo",
            "Điều khiển tuabin gió ngoài khơi, Tích hợp nguồn điện phân tán DER",
            4,
            4,
            "Lab Năng lượng Tái tạo (Nhà C, P.201)",
            "Đề tài: Mô phỏng điện gió tích hợp BESS theo thời gian thực RT-LAB",
            false));

        _advisors.Add(new(
            "TS. Phạm Thị D",
            "Trưởng nhóm Nghiên cứu Trẻ",
            "Khoa Tự động hóa",
            "Bộ biến đổi điện tử công suất đa mức, BMS xe điện, Hệ thống SCADA",
            5,
            2,
            "Lab Tự động hóa & Đo lường (Nhà A, P.105)",
            "Đề tài: Thiết kế mạch cân bằng pin chủ động Active Cell Balancing",
            true));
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

            Gfx.String(g, "EPU Research Hub  ›  Tác vụ GV & SV  ›  Cổng kết nối GVHD & Đồ án Sinh viên  [FR-STUD-01]", Small, TextMuted, new Rectangle(16, 12, 750, 20), StringAlignment.Near);
            Gfx.String(g, "CỔNG KẾT NỐI GIẢNG VIÊN HƯỚNG DẪN & ĐỀ TÀI NCKH SINH VIÊN", H1, Primary, new Rectangle(16, 36, 750, 26), StringAlignment.Near);
            Gfx.String(g, "Hệ thống phát hiện ghép nối năng lực nghiên cứu, chỉ tiêu đề tài tốt nghiệp & phòng thí nghiệm trọng điểm EPU.", Small, TextSecond, new Rectangle(16, 62, 850, 20), StringAlignment.Near);
        };

        _btnNewRequest.Text = "✉ Gửi Đơn Đăng ký Hướng dẫn (Ctrl+Shift+R)";
        _btnNewRequest.TextFont = SmallBd;
        _btnNewRequest.Fill = Secondary;
        _btnNewRequest.TextColor = Color.White;
        _btnNewRequest.Size = new Size(310, 36);
        _btnNewRequest.Location = new Point(1050, 26);
        _btnNewRequest.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _header.Controls.Add(_btnNewRequest);

        // 2. Stats Bar
        _statsBar.Dock = DockStyle.Top;
        _statsBar.Height = 86;
        _statsBar.BackColor = Surface;
        _statsBar.Paint += PaintStatsBar;

        // 3. Advisors List
        _cardsContainer.Dock = DockStyle.Top;
        _cardsContainer.Height = 620;
        _cardsContainer.BackColor = Surface;
        _cardsContainer.Paint += PaintAdvisorsList;

        _scrollContainer.Controls.Add(_cardsContainer);
        _scrollContainer.Controls.Add(_statsBar);
        _scrollContainer.Controls.Add(_header);

        Controls.Add(_scrollContainer);
    }

    private void WireEvents()
    {
        _btnNewRequest.Clicked += (_, _) =>
        {
            NewRequestRequested?.Invoke();
            using var dlg = new AdvisorRequestDialog();
            if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
            {
                StatusHint?.Invoke(this, "Đã gửi đơn đăng ký hướng dẫn NCKH/ĐATN tới Giảng viên thành công — FR-STUD-01");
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

        DrawMiniKpi(g, new Rectangle(p, 8, w, h), "GIẢNG VIÊN MỞ LAB HƯỚNG DẪN", "48 Thầy/Cô", "100% Đạt chuẩn Scopus/MCDA", Primary);
        DrawMiniKpi(g, new Rectangle(p + (w + gap), 8, w, h), "CHỈ TIÊU CÒN TRỐNG", "36 Sinh viên", "Kỳ xét duyệt học kỳ 2 (2025 - 2026)", Success);
        DrawMiniKpi(g, new Rectangle(p + (w + gap) * 2, 8, w, h), "ĐỀ TÀI ĐATN CÓ TÀI TRỢ", "19 Đề tài", "Hợp tác EVN & Doanh nghiệp", BadgeQ1);
        DrawMiniKpi(g, new Rectangle(p + (w + gap) * 3, 8, w, h), "HẠN NỘP ĐƠN NGUYỆN VỌNG", "30/09/2026", "Hệ thống tự động khóa cổng", Warning);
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

    private void PaintAdvisorsList(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        int p = 16;
        int w = _cardsContainer.Width - p * 2;
        int y = 8;
        int cardH = 135;

        foreach (var adv in _advisors)
        {
            var r = new Rectangle(p, y, w, cardH);
            Gfx.FillRR(g, r, 8, Card);
            Gfx.DrawRR(g, r, 8, Border);

            using var bar = new SolidBrush(adv.Accepting ? Success : Danger);
            g.FillRectangle(bar, r.X, r.Y, 5, r.Height);

            // Name & Title
            Gfx.String(g, adv.Name, SmallBd, TextPrimary, new Rectangle(r.X + 16, y + 12, 350, 22), StringAlignment.Near);
            Gfx.String(g, $"{adv.Title}  •  {adv.Department}", Small, TextSecond, new Rectangle(r.X + 16, y + 36, 450, 20), StringAlignment.Near);

            // Status Quota Badge
            var quotaBox = new Rectangle(r.Right - 220, y + 12, 200, 24);
            Gfx.FillRR(g, quotaBox, 4, adv.Accepting ? SuccessTint : DangerTint);
            Gfx.String(g, adv.Accepting ? $"Đang nhận: {adv.QuotaUsed}/{adv.QuotaMax} SV" : "Đã hết chỉ tiêu (Full)", SmallBd, adv.Accepting ? Success : Danger, quotaBox, StringAlignment.Center);

            // Interests
            Gfx.String(g, $"Hướng nghiên cứu: {adv.ResearchInterest}", SmallBd, Primary, new Rectangle(r.X + 16, y + 62, r.Width - 240, 20), StringAlignment.Near);

            // Open Lab & Topics
            Gfx.String(g, $"{adv.OpenLab}  |  {adv.ActiveTopics}", Caption, TextMuted, new Rectangle(r.X + 16, y + 88, r.Width - 240, 20), StringAlignment.Near);

            y += cardH + 12;
        }
    }

    public void OnNavigatedTo(object? parameter = null)
    {
        _statsBar.Invalidate();
        _cardsContainer.Invalidate();
    }
}

/// <summary>Modal Đăng ký Xin Hướng dẫn NCKH / ĐATN (screen_13_advisor_request_modal).</summary>
public sealed class AdvisorRequestDialog : Form
{
    public AdvisorRequestDialog()
    {
        Text = "Đơn đăng ký Giảng viên Hướng dẫn & Đề tài NCKH — EPU Research Hub";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(820, 600);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Card;

        var header = new Panel { Dock = DockStyle.Top, Height = 75, BackColor = PrimaryCont, Padding = new Padding(20) };
        header.Paint += (s, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            Gfx.String(g, "GỬI NGUYỆN VỌNG HƯỚNG DẪN NCKH & ĐATN (FR-STUD-01)", H2, Color.White, new Rectangle(20, 16, 750, 26), StringAlignment.Near);
            Gfx.String(g, "Đăng ký đề tài với Giảng viên hướng dẫn, cam kết thời gian thực nghiệm tại PTN trọng điểm EPU.", Small, SurfaceAlt, new Rectangle(20, 42, 750, 20), StringAlignment.Near);
        };

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24), BackColor = Card, AutoScroll = true };

        var lblAdv = new Label { Text = "Giảng viên hướng dẫn nguyện vọng 1:", Font = SmallBd, Location = new Point(20, 15), AutoSize = true };
        var cboAdv = new ComboBox { Font = Small, Location = new Point(20, 36), Size = new Size(760, 32), DropDownStyle = ComboBoxStyle.DropDownList };
        cboAdv.Items.AddRange(new object[] { "PGS.TS. Nguyễn Văn A — Khoa Hệ thống điện (Còn 2 chỉ tiêu)", "TS. Trần Văn B — Khoa Công nghệ thông tin (Còn 2 chỉ tiêu)", "TS. Phạm Thị D — Khoa Tự động hóa (Còn 3 chỉ tiêu)" });
        cboAdv.SelectedIndex = 0;

        var lblTopic = new Label { Text = "Tên đề tài dự kiến / Hướng nghiên cứu quan tâm:", Font = SmallBd, Location = new Point(20, 78), AutoSize = true };
        var txtTopic = new TextBox { Font = Small, Location = new Point(20, 100), Size = new Size(760, 32), Text = "Nghiên cứu ứng dụng BMS cân bằng pin tích cực trên xe điện EPU-Eco" };

        var lblStudent = new Label { Text = "Thông tin sinh viên / Nhóm trưởng (Mã SV - Lớp - GPA):", Font = SmallBd, Location = new Point(20, 142), AutoSize = true };
        var txtStudent = new TextBox { Font = Small, Location = new Point(20, 164), Size = new Size(760, 32), Text = "SV20220142 — Nguyễn Hoàng Long — D15CNPM1 — GPA: 3.48/4.0" };

        var lblProposal = new Label { Text = "Kế hoạch nghiên cứu & năng lực bản thân:", Font = SmallBd, Location = new Point(20, 206), AutoSize = true };
        var txtProposal = new TextBox { Font = Small, Location = new Point(20, 228), Size = new Size(760, 120), Multiline = true, Text = "Đã có chứng chỉ IELTS 6.5, thành thạo lập trình nhúng C/C++ và phần mềm mô phỏng Matlab/Simulink. Cam kết tham gia nghiên cứu tại Lab tối thiểu 15 giờ/tuần." };

        body.Controls.AddRange(new Control[] { lblAdv, cboAdv, lblTopic, txtTopic, lblStudent, txtStudent, lblProposal, txtProposal });

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 64, BackColor = SurfaceAlt, Padding = new Padding(16) };
        var btnSubmit = new FlatButton { Text = "✓ Gửi Đơn Xin Hướng Dẫn", TextFont = SmallBd, Fill = Primary, TextColor = Color.White, Size = new Size(210, 34), Location = new Point(570, 14), Anchor = AnchorStyles.Top | AnchorStyles.Right };
        var btnCancel = new FlatButton { Text = "Hủy bỏ (Esc)", TextFont = SmallBd, Fill = Surface, TextColor = TextPrimary, Size = new Size(110, 34), Location = new Point(450, 14), Anchor = AnchorStyles.Top | AnchorStyles.Right };

        btnSubmit.Clicked += (_, _) =>
        {
            MessageBox.Show("Đã gửi đơn đăng ký hướng dẫn tới Giảng viên.\nThông báo phản hồi sẽ gửi qua email sinh viên và Trung tâm Thông báo EPU.", "Gửi đơn thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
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

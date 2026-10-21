using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Màn hình Quản lý Sở hữu Trí tuệ & Chuyển giao Công nghệ (screen_12_patents_tech_transfer).
/// Quản lý văn bằng bảo hộ sáng chế, giải pháp hữu ích và hợp đồng thương mại hóa công nghệ EPU - EVN.
/// </summary>
public class PatentsTechTransferControl : UserControl, INavigatable
{
    private readonly EpuPanel _scrollContainer = new() { AutoScroll = true, BackColor = Surface };
    private readonly EpuPanel _header = new();
    private readonly EpuPanel _statsBar = new();
    private readonly EpuPanel _cardsContainer = new();
    private readonly FlatButton _btnNewPatent = new();

    public event EventHandler<string>? StatusHint;
    public event Action? NewPatentRequested;

    public record PatentItem(
        string RegNumber,
        string Title,
        string Kind,
        string Inventors,
        string Department,
        string CommercialPartner,
        string ContractValue,
        string Status,
        Color StatusColor);

    private readonly List<PatentItem> _patents = new();

    public PatentsTechTransferControl()
    {
        Dock = DockStyle.Fill;
        BackColor = Surface;
        DoubleBuffered = true;
        Font = Body;

        SeedDemoPatents();
        BuildUI();
        WireEvents();
    }

    private void SeedDemoPatents()
    {
        _patents.Add(new(
            "VN 1-0034212",
            "Thiết bị và phương pháp giám sát trực tuyến độ phóng điện cục bộ trong máy biến áp lực dầu bằng cảm biến quang âm tích hợp",
            "Bằng Độc quyền Sáng chế",
            "PGS.TS. Nguyễn Văn A, ThS. Trần Văn B",
            "Khoa Hệ thống điện",
            "Tổng công ty Truyền tải điện Quốc gia (EVNNPT)",
            "1.85 Tỷ VNĐ",
            "Đã cấp văn bằng độc quyền",
            Success));

        _patents.Add(new(
            "VN 2-0008412",
            "Hệ thống điều khiển nạp xả thông minh cho cụm lưu trữ pin BESS kết nối biến tần đa mức trong trạm sạc xe điện nhanh",
            "Bằng Độc quyền Giải pháp hữu ích",
            "TS. Lê Hoàng C, Nhóm NCKH EPU-SmartGrid",
            "Khoa Tự động hóa",
            "Công ty CP Năng lượng xanh EVN",
            "980 Triệu VNĐ",
            "Đã cấp văn bằng độc quyền",
            Success));

        _patents.Add(new(
            "SC-2025-0142",
            "Thuật toán tối ưu hóa đa mục tiêu điều độ phân tán nguồn quang điện áp mái dựa trên chuỗi khối Blockchain",
            "Đơn đăng ký Sáng chế",
            "TS. Phạm Thị D, KS. Hoàng Văn E",
            "Khoa Công nghệ thông tin",
            "Chưa thương mại hóa",
            "Đang định giá tài sản SHTT",
            "Đã chấp nhận đơn hợp lệ (Cục SHTT)",
            Warning));

        _patents.Add(new(
            "SW-2025-0089",
            "Bộ phần mềm mô phỏng dòng trào công suất và đánh giá ổn định tần số hệ thống điện tích hợp năng lượng tái tạo quy mô lớn (EPU-PowerSim v3.0)",
            "Bản quyền Tác giả Phần mềm",
            "Khoa Hệ thống điện & Nhóm Lab Trọng điểm",
            "Khoa Hệ thống điện",
            "Công ty Mua bán điện EVNEPTC",
            "540 Triệu VNĐ",
            "Đã cấp Giấy chứng nhận bản quyền",
            Primary));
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

            Gfx.String(g, "EPU Research Hub  ›  Tác vụ Nghiên cứu  ›  Sở hữu Trí tuệ & Chuyển giao Công nghệ  [FR-PAT-01]", Small, TextMuted, new Rectangle(16, 12, 750, 20), StringAlignment.Near);
            Gfx.String(g, "QUẢN LÝ SỞ HỮU TRÍ TUỆ & CHUYỂN GIAO CÔNG NGHỆ", H1, Primary, new Rectangle(16, 36, 750, 26), StringAlignment.Near);
            Gfx.String(g, "Quản lý vòng đời bảo hộ sáng chế, giải pháp hữu ích, bản quyền phần mềm và thương mại hóa kết quả nghiên cứu EPU - EVN.", Small, TextSecond, new Rectangle(16, 62, 850, 20), StringAlignment.Near);
        };

        _btnNewPatent.Text = "+ Khai báo SHTT Mới (Ctrl+Shift+I)";
        _btnNewPatent.TextFont = SmallBd;
        _btnNewPatent.Fill = Secondary;
        _btnNewPatent.TextColor = Color.White;
        _btnNewPatent.Size = new Size(260, 36);
        _btnNewPatent.Location = new Point(1100, 26);
        _btnNewPatent.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _header.Controls.Add(_btnNewPatent);

        // 2. Stats KPI Strip
        _statsBar.Dock = DockStyle.Top;
        _statsBar.Height = 86;
        _statsBar.BackColor = Surface;
        _statsBar.Paint += PaintStatsBar;

        // 3. Cards Container
        _cardsContainer.Dock = DockStyle.Top;
        _cardsContainer.Height = 620;
        _cardsContainer.BackColor = Surface;
        _cardsContainer.Paint += PaintPatentsList;

        _scrollContainer.Controls.Add(_cardsContainer);
        _scrollContainer.Controls.Add(_statsBar);
        _scrollContainer.Controls.Add(_header);

        Controls.Add(_scrollContainer);
    }

    private void WireEvents()
    {
        _btnNewPatent.Clicked += (_, _) =>
        {
            NewPatentRequested?.Invoke();
            using var dlg = new PatentCreateDialog();
            if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
            {
                StatusHint?.Invoke(this, "Đã gửi hồ sơ khai báo sở hữu trí tuệ mới thành công — FR-PAT-01");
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

        DrawMiniKpi(g, new Rectangle(p, 8, w, h), "TỔNG TÀI SẢN SHTT", "48 Văn bằng", "14 Sáng chế độc quyền đã cấp", Primary);
        DrawMiniKpi(g, new Rectangle(p + (w + gap), 8, w, h), "ĐANG THẨM ĐỊNH (CỤC SHTT)", "19 Đơn nộp", "6 Đơn đã có thông báo hợp lệ", Warning);
        DrawMiniKpi(g, new Rectangle(p + (w + gap) * 2, 8, w, h), "DOANH THU CHUYỂN GIAO", "3.82 Tỷ", "Hợp tác EVN & Doanh nghiệp", Secondary);
        DrawMiniKpi(g, new Rectangle(p + (w + gap) * 3, 8, w, h), "GIỜ NCKH ĐƯỢC BẢO LƯU", "+350 Giờ/Bằng", "Quy đổi theo QĐ 412/QĐ-ĐHDL", Success);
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

    private void PaintPatentsList(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        int p = 16;
        int w = _cardsContainer.Width - p * 2;
        int y = 8;
        int cardH = 135;

        foreach (var item in _patents)
        {
            var r = new Rectangle(p, y, w, cardH);
            Gfx.FillRR(g, r, 8, Card);
            Gfx.DrawRR(g, r, 8, Border);

            using var bar = new SolidBrush(item.StatusColor);
            g.FillRectangle(bar, r.X, r.Y, 5, r.Height);

            // Reg Number & Kind
            var codeBox = new Rectangle(r.X + 16, y + 12, 130, 22);
            Gfx.FillRR(g, codeBox, 4, Primary);
            Gfx.String(g, item.RegNumber, CaptionBd, Color.White, codeBox, StringAlignment.Center);

            var kindBox = new Rectangle(r.X + 155, y + 12, 210, 22);
            Gfx.FillRR(g, kindBox, 4, SurfaceAlt);
            Gfx.String(g, item.Kind, CaptionBd, Primary, kindBox, StringAlignment.Center);

            var stBox = new Rectangle(r.Right - 220, y + 12, 200, 22);
            Gfx.FillRR(g, stBox, 4, WithAlpha(item.StatusColor, 30));
            Gfx.String(g, "● " + item.Status, CaptionBd, item.StatusColor, stBox, StringAlignment.Center);

            // Title
            Gfx.String(g, item.Title, SmallBd, TextPrimary, new Rectangle(r.X + 16, y + 40, r.Width - 240, 26), StringAlignment.Near);

            // Inventors
            Gfx.String(g, $"Tác giả sáng chế: {item.Inventors}  •  Đơn vị: {item.Department}", Small, TextSecond, new Rectangle(r.X + 16, y + 70, r.Width - 240, 20), StringAlignment.Near);

            // Commercial Partner & Value
            Gfx.String(g, $"Đối tác thương mại hóa: {item.CommercialPartner}  |  Giá trị hợp đồng: {item.ContractValue}", SmallBd, Secondary, new Rectangle(r.X + 16, y + 96, r.Width - 240, 20), StringAlignment.Near);

            y += cardH + 12;
        }
    }

    public void OnNavigatedTo(object? parameter = null)
    {
        _statsBar.Invalidate();
        _cardsContainer.Invalidate();
    }
}

/// <summary>Modal Khai báo Văn bằng Bảo hộ Sáng chế Mới (screen_12_patent_create_modal).</summary>
public sealed class PatentCreateDialog : Form
{
    public PatentCreateDialog()
    {
        Text = "Khai báo Văn bằng Bảo hộ Sở hữu Trí tuệ Mới — EPU Research Hub";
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
            Gfx.String(g, "KHAI BÁO TÀI SẢN SHTT & GIẢI PHÁP HỮU ÍCH MỚI (FR-PAT-01)", H2, Color.White, new Rectangle(20, 16, 750, 26), StringAlignment.Near);
            Gfx.String(g, "Khai báo thông tin đơn bảo hộ sáng chế, bản quyền phần mềm nộp tại Cục Sở hữu Trí tuệ (NOIP).", Small, SurfaceAlt, new Rectangle(20, 42, 750, 20), StringAlignment.Near);
        };

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24), BackColor = Card, AutoScroll = true };

        var lblName = new Label { Text = "Tên sáng chế / Giải pháp hữu ích / Phần mềm:", Font = SmallBd, Location = new Point(20, 15), AutoSize = true };
        var txtName = new TextBox { Font = Small, Location = new Point(20, 36), Size = new Size(760, 32), PlaceholderText = "Nhập tên giải pháp kỹ thuật cần bảo hộ..." };

        var lblType = new Label { Text = "Loại hình văn bằng bảo hộ:", Font = SmallBd, Location = new Point(20, 78), AutoSize = true };
        var cboType = new ComboBox { Font = Small, Location = new Point(20, 100), Size = new Size(360, 32), DropDownStyle = ComboBoxStyle.DropDownList };
        cboType.Items.AddRange(new object[] { "Bằng độc quyền Sáng chế", "Bằng độc quyền Giải pháp hữu ích", "Bản quyền Tác giả Phần mềm máy tính", "Kiểu dáng công nghiệp" });
        cboType.SelectedIndex = 0;

        var lblAppNo = new Label { Text = "Số đơn nộp / Số văn bằng bảo hộ:", Font = SmallBd, Location = new Point(410, 78), AutoSize = true };
        var txtAppNo = new TextBox { Font = Small, Location = new Point(410, 100), Size = new Size(370, 32), Text = "1-2026-00412" };

        var lblInventors = new Label { Text = "Tác giả sáng chế & Tỷ lệ đóng góp (%):", Font = SmallBd, Location = new Point(20, 142), AutoSize = true };
        var txtInventors = new TextBox { Font = Small, Location = new Point(20, 164), Size = new Size(760, 32), Text = "PGS.TS. Nguyễn Văn A (60%), ThS. Trần Văn B (40%)" };

        var lblPartner = new Label { Text = "Doanh nghiệp tiếp nhận chuyển giao (nếu có):", Font = SmallBd, Location = new Point(20, 206), AutoSize = true };
        var txtPartner = new TextBox { Font = Small, Location = new Point(20, 228), Size = new Size(360, 32), Text = "Tổng công ty Điện lực miền Bắc (EVNNPC)" };

        var lblValue = new Label { Text = "Giá trị hợp đồng thương mại hóa dự kiến:", Font = SmallBd, Location = new Point(410, 206), AutoSize = true };
        var txtValue = new TextBox { Font = Small, Location = new Point(410, 228), Size = new Size(370, 32), Text = "650.000.000 VNĐ" };

        body.Controls.AddRange(new Control[] { lblName, txtName, lblType, cboType, lblAppNo, txtAppNo, lblInventors, txtInventors, lblPartner, txtPartner, lblValue, txtValue });

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 64, BackColor = SurfaceAlt, Padding = new Padding(16) };
        var btnSubmit = new FlatButton { Text = "✓ Khai báo Văn bằng SHTT", TextFont = SmallBd, Fill = Primary, TextColor = Color.White, Size = new Size(210, 34), Location = new Point(570, 14), Anchor = AnchorStyles.Top | AnchorStyles.Right };
        var btnCancel = new FlatButton { Text = "Hủy bỏ (Esc)", TextFont = SmallBd, Fill = Surface, TextColor = TextPrimary, Size = new Size(110, 34), Location = new Point(450, 14), Anchor = AnchorStyles.Top | AnchorStyles.Right };

        btnSubmit.Clicked += (_, _) =>
        {
            MessageBox.Show("Đã ghi nhận khai báo tài sản sở hữu trí tuệ.\nPhòng QLKH sẽ thẩm tra đơn nộp đối chiếu Cục SHTT.", "Khai báo thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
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

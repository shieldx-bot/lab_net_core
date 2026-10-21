using System;
using System.Drawing;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Màn hình Bảng quy đổi Giờ chuẩn NCKH & Khen thưởng Học thuật (screen_14_workload_incentive_calculator).
/// Ánh xạ nghiệp vụ: FR-WORK-01, Quyết định số 412/QĐ-ĐHDL & Quy chế chi tiêu nội bộ EPU.
/// Tự động tính toán số giờ quy đổi giảm trừ định mức giảng dạy và mức tiền khen thưởng.
/// </summary>
public class WorkloadIncentiveControl : UserControl, INavigatable
{
    private readonly EpuPanel _scrollContainer = new() { AutoScroll = true, BackColor = Surface };
    private readonly EpuPanel _header = new();
    private readonly EpuPanel _calcWorkbench = new();
    private readonly EpuPanel _incentiveTable = new();

    private readonly ComboBox _cboAcademicRank = new();
    private readonly NumericUpDown _numQ1 = new();
    private readonly NumericUpDown _numQ2 = new();
    private readonly NumericUpDown _numDomestic = new();
    private readonly NumericUpDown _numPatents = new();
    private readonly FlatButton _btnExportSummary = new();

    public event EventHandler<string>? StatusHint;

    public WorkloadIncentiveControl()
    {
        Dock = DockStyle.Fill;
        BackColor = Surface;
        DoubleBuffered = true;
        Font = Body;

        BuildUI();
        WireEvents();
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

            Gfx.String(g, "EPU Research Hub  ›  Tác vụ GV & SV  ›  Bảng quy đổi Giờ chuẩn NCKH & Khen thưởng  [FR-WORK-01]", Small, TextMuted, new Rectangle(16, 12, 750, 20), StringAlignment.Near);
            Gfx.String(g, "BẢNG QUY ĐỔI GIỜ CHUẨN NCKH & KHEN THƯỞNG HỌC THUẬT", H1, Primary, new Rectangle(16, 36, 750, 26), StringAlignment.Near);
            Gfx.String(g, "Hệ thống tự động tính toán định mức nghĩa vụ nghiên cứu, quy đổi giờ chuẩn khoa học và đối soát quyền lợi theo QĐ 412/QĐ-ĐHDL.", Small, TextSecond, new Rectangle(16, 62, 850, 20), StringAlignment.Near);
        };

        _btnExportSummary.Text = "Xuất Phiếu Kê khai (PDF)";
        _btnExportSummary.TextFont = SmallBd;
        _btnExportSummary.Fill = Secondary;
        _btnExportSummary.TextColor = Color.White;
        _btnExportSummary.Size = new Size(220, 36);
        _btnExportSummary.Location = new Point(1150, 26);
        _btnExportSummary.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _header.Controls.Add(_btnExportSummary);

        // 2. Calculator Workbench
        _calcWorkbench.Dock = DockStyle.Top;
        _calcWorkbench.Height = 280;
        _calcWorkbench.BackColor = Surface;
        _calcWorkbench.Paint += PaintCalcWorkbench;

        _cboAcademicRank.Font = Small;
        _cboAcademicRank.DropDownStyle = ComboBoxStyle.DropDownList;
        _cboAcademicRank.Items.AddRange(new object[] {
            "Phó Giáo sư — Giảng viên Cao cấp (Định mức: 350 giờ NCKH/năm)",
            "Tiến sĩ — Giảng viên Chính (Định mức: 280 giờ NCKH/năm)",
            "Thạc sĩ — Giảng viên (Định mức: 210 giờ NCKH/năm)",
            "Nghiên cứu viên cơ hữu (Định mức: 500 giờ NCKH/năm)"
        });
        _cboAcademicRank.SelectedIndex = 0;
        _cboAcademicRank.Size = new Size(520, 32);
        _cboAcademicRank.Location = new Point(36, 80);

        ConfigureSpin(_numQ1, 2, 36, 150);
        ConfigureSpin(_numQ2, 1, 160, 150);
        ConfigureSpin(_numDomestic, 3, 284, 150);
        ConfigureSpin(_numPatents, 1, 408, 150);

        _calcWorkbench.Controls.AddRange(new Control[] { _cboAcademicRank, _numQ1, _numQ2, _numDomestic, _numPatents });

        // 3. Table rules
        _incentiveTable.Dock = DockStyle.Top;
        _incentiveTable.Height = 360;
        _incentiveTable.BackColor = Surface;
        _incentiveTable.Paint += PaintIncentiveTable;

        _scrollContainer.Controls.Add(_incentiveTable);
        _scrollContainer.Controls.Add(_calcWorkbench);
        _scrollContainer.Controls.Add(_header);

        Controls.Add(_scrollContainer);
    }

    private static void ConfigureSpin(NumericUpDown num, int val, int x, int y)
    {
        num.Minimum = 0;
        num.Maximum = 50;
        num.Value = val;
        num.Font = SmallBd;
        num.Size = new Size(100, 32);
        num.Location = new Point(x, y);
    }

    private void WireEvents()
    {
        void Recalculate()
        {
            _calcWorkbench.Invalidate();
            int totalHours = (int)_numQ1.Value * 250 + (int)_numQ2.Value * 180 + (int)_numDomestic.Value * 60 + (int)_numPatents.Value * 350;
            decimal totalBonus = (decimal)_numQ1.Value * 40000000m + (decimal)_numQ2.Value * 25000000m + (decimal)_numDomestic.Value * 5000000m + (decimal)_numPatents.Value * 50000000m;
            StatusHint?.Invoke(this, $"Tổng quy đổi: {totalHours} Giờ NCKH  •  Tổng thưởng: {totalBonus:N0} VNĐ");
        }

        _cboAcademicRank.SelectedIndexChanged += (_, _) => Recalculate();
        _numQ1.ValueChanged += (_, _) => Recalculate();
        _numQ2.ValueChanged += (_, _) => Recalculate();
        _numDomestic.ValueChanged += (_, _) => Recalculate();
        _numPatents.ValueChanged += (_, _) => Recalculate();

        _btnExportSummary.Clicked += (_, _) =>
        {
            MessageBox.Show("Đã xuất phiếu kê khai quy đổi nghĩa vụ giờ NCKH và đề nghị chi khen thưởng học thuật năm học 2025 - 2026.", "Xuất phiếu kê khai", MessageBoxButtons.OK, MessageBoxIcon.Information);
            StatusHint?.Invoke(this, "Xuất phiếu kê khai giờ chuẩn NCKH hoàn tất — FR-WORK-01");
        };
    }

    private void PaintCalcWorkbench(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        int p = 16;
        int w = _calcWorkbench.Width - p * 2;
        var r = new Rectangle(p, 10, w, _calcWorkbench.Height - 20);
        Gfx.FillRR(g, r, 8, Card);
        Gfx.DrawRR(g, r, 8, Border);

        Gfx.String(g, "CÔNG CỤ QUY ĐỔI GIỜ CHUẨN NCKH & TIỀN THƯỞNG THEO THỰC ĐẠT:", SmallBd, Primary, new Rectangle(p + 16, 20, 500, 20), StringAlignment.Near);

        Gfx.String(g, "1. Chọn ngạch chức danh giảng dạy / nghiên cứu:", CaptionBd, TextMuted, new Rectangle(36, 56, 400, 18), StringAlignment.Near);

        Gfx.String(g, "2. Nhập số lượng sản phẩm công bố trong năm học:", CaptionBd, TextMuted, new Rectangle(36, 126, 400, 18), StringAlignment.Near);
        Gfx.String(g, "Bài Scopus Q1", Caption, TextPrimary, new Rectangle(36, 186, 100, 16), StringAlignment.Center);
        Gfx.String(g, "Bài Scopus Q2", Caption, TextPrimary, new Rectangle(160, 186, 100, 16), StringAlignment.Center);
        Gfx.String(g, "Tạp chí EPU/Trong nước", Caption, TextPrimary, new Rectangle(284, 186, 120, 16), StringAlignment.Near);
        Gfx.String(g, "Sáng chế/SHTT", Caption, TextPrimary, new Rectangle(408, 186, 100, 16), StringAlignment.Center);

        // Right Result Preview Box
        int resX = p + 580;
        int resW = r.Right - resX - 20;
        if (resW > 250)
        {
            var resBox = new Rectangle(resX, 48, resW, 200);
            Gfx.FillRR(g, resBox, 8, SurfaceAlt);
            Gfx.DrawRR(g, resBox, 8, Border);

            int totalHours = (int)_numQ1.Value * 250 + (int)_numQ2.Value * 180 + (int)_numDomestic.Value * 60 + (int)_numPatents.Value * 350;
            int requiredHours = 350;
            if (_cboAcademicRank.SelectedIndex == 1) requiredHours = 280;
            else if (_cboAcademicRank.SelectedIndex == 2) requiredHours = 210;
            else if (_cboAcademicRank.SelectedIndex == 3) requiredHours = 500;

            int excessHours = Math.Max(0, totalHours - requiredHours);
            decimal totalBonus = (decimal)_numQ1.Value * 40000000m + (decimal)_numQ2.Value * 25000000m + (decimal)_numDomestic.Value * 5000000m + (decimal)_numPatents.Value * 50000000m;

            Gfx.String(g, "KẾT QUẢ ĐỐI SOÁT ĐỊNH MỨC NCKH", SmallBd, Primary, new Rectangle(resX + 16, 60, resW - 32, 20), StringAlignment.Near);
            Gfx.String(g, $"• Giờ NCKH đạt được: {totalHours} giờ / định mức {requiredHours} giờ", SmallBd, Success, new Rectangle(resX + 16, 88, resW - 32, 20), StringAlignment.Near);
            Gfx.String(g, $"• Giờ vượt định mức được thanh toán: +{excessHours} giờ chuẩn", Small, TextPrimary, new Rectangle(resX + 16, 112, resW - 32, 20), StringAlignment.Near);
            Gfx.String(g, $"• Đánh giá hoàn thành nghĩa vụ: ĐẠT XUẤT SẮC ({(totalHours * 100 / requiredHours)}%)", SmallBd, PrimaryCont, new Rectangle(resX + 16, 136, resW - 32, 20), StringAlignment.Near);
            Gfx.String(g, $"TỔNG TIỀN KHEN THƯỞNG: {totalBonus:N0} VNĐ", H2, Secondary, new Rectangle(resX + 16, 168, resW - 32, 32), StringAlignment.Near);
        }
    }

    private void PaintIncentiveTable(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        int p = 16;
        var r = new Rectangle(p, 10, _incentiveTable.Width - p * 2, _incentiveTable.Height - 20);
        Gfx.FillRR(g, r, 8, Card);
        Gfx.DrawRR(g, r, 8, Border);

        Gfx.String(g, "KHUNG ĐỊNH MỨC QUY ĐỔI GIỜ CHUẨN & MỨC THƯỞNG THEO QĐ 412/QĐ-ĐHDL:", SmallBd, Primary, new Rectangle(p + 16, 20, 600, 22), StringAlignment.Near);

        int thY = 48;
        var thRect = new Rectangle(p + 16, thY, r.Width - 32, 28);
        Gfx.FillRR(g, thRect, 4, SurfaceAlt);
        Gfx.String(g, "LOẠI HÌNH CÔNG BỐ KHOA HỌC", CaptionBd, TextMuted, new Rectangle(thRect.X + 10, thY + 6, 280, 18), StringAlignment.Near);
        Gfx.String(g, "GIỜ CHUẨN QUY ĐỔI", CaptionBd, TextMuted, new Rectangle(thRect.X + 300, thY + 6, 150, 18), StringAlignment.Center);
        Gfx.String(g, "MỨC THƯỞNG EPU", CaptionBd, TextMuted, new Rectangle(thRect.X + 460, thY + 6, 180, 18), StringAlignment.Center);
        Gfx.String(g, "ĐIỀU KIỆN ÁP DỤNG", CaptionBd, TextMuted, new Rectangle(thRect.Right - 220, thY + 6, 200, 18), StringAlignment.Far);

        string[,] rows = {
            { "Bài báo Scopus/WoS Phân vị Q1", "250 Giờ NCKH / bài", "40.000.000 VNĐ", "Tác giả đứng tên ĐH Điện Lực" },
            { "Bài báo Scopus/WoS Phân vị Q2", "180 Giờ NCKH / bài", "25.000.000 VNĐ", "Có mã định danh Scopus EPU" },
            { "Bài báo Scopus/WoS Phân vị Q3/Q4", "120 Giờ NCKH / bài", "12.000.000 VNĐ", "Đã xuất bản bản in chính thức" },
            { "Bằng độc quyền Sáng chế", "350 Giờ NCKH / bằng", "50.000.000 VNĐ", "Được cấp bởi Cục SHTT (NOIP)" },
            { "Tạp chí Khoa học & Công nghệ EPU", "60 Giờ NCKH / bài", "5.000.000 VNĐ", "Được Hội đồng GS Nhà nước tính điểm" },
            { "Đề tài cấp Nhà nước nghiệm thu Đạt", "500 Giờ NCKH / đề tài", "Theo quyết toán", "Chủ nhiệm đề tài chính" }
        };

        int rowY = thY + 32;
        for (int i = 0; i < 6; i++)
        {
            using var line = new Pen(BorderLight);
            g.DrawLine(line, thRect.X, rowY + 30, thRect.Right, rowY + 30);

            Gfx.String(g, rows[i, 0], SmallBd, TextPrimary, new Rectangle(thRect.X + 10, rowY + 6, 280, 20), StringAlignment.Near);
            Gfx.String(g, rows[i, 1], SmallBd, Primary, new Rectangle(thRect.X + 300, rowY + 6, 150, 20), StringAlignment.Center);
            Gfx.String(g, rows[i, 2], SmallBd, Secondary, new Rectangle(thRect.X + 460, rowY + 6, 180, 20), StringAlignment.Center);
            Gfx.String(g, rows[i, 3], Caption, TextMuted, new Rectangle(thRect.Right - 220, rowY + 6, 200, 20), StringAlignment.Far);

            rowY += 32;
        }
    }

    public void OnNavigatedTo(object? parameter = null)
    {
        _calcWorkbench.Invalidate();
        _incentiveTable.Invalidate();
    }
}

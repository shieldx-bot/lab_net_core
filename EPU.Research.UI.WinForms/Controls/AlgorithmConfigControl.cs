using System;
using System.Drawing;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Màn hình Quản trị Hệ thống & Cấu hình Thuật toán MCDA (screen_10_admin_mcda_algorithm_config).
/// Ánh xạ SRS: FR-RANK-01 (Cấu hình tham số thuật toán MCDA toàn trường), FR-USER-04 (Admin phân quyền).
/// Cho phép điều chỉnh 5 trọng số α, β, γ, δ, ε, điểm phân vị Q1-Q4 và mở Modal xác nhận tính toán lại điểm toàn trường.
/// </summary>
public class AlgorithmConfigControl : UserControl, INavigatable
{
    private readonly EpuPanel _scrollContainer = new() { AutoScroll = true, BackColor = Surface };
    private readonly EpuPanel _header = new();
    private readonly EpuPanel _weightsPanel = new();
    private readonly EpuPanel _scoringRulesPanel = new();

    private readonly TrackBar _tbAlpha = new();
    private readonly TrackBar _tbBeta = new();
    private readonly TrackBar _tbGamma = new();
    private readonly TrackBar _tbDelta = new();
    private readonly TrackBar _tbEpsilon = new();

    private readonly Label _lblSum = new();
    private readonly FlatButton _btnSaveConfig = new();
    private readonly FlatButton _btnResetDefault = new();

    public event EventHandler<string>? StatusHint;

    public AlgorithmConfigControl()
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
        _header.Height = 90;
        _header.BackColor = Card;
        _header.Paint += (s, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            Gfx.String(g, "EPU Research Hub  ›  Quản trị & Thẩm định  ›  Cấu hình Thuật toán MCDA & Quản trị Hệ thống  [FR-RANK-01 • FR-USER-04]", Small, TextMuted, new Rectangle(16, 12, 850, 20), StringAlignment.Near);
            Gfx.String(g, "QUẢN TRỊ HỆ THỐNG & CẤU HÌNH THUẬT TOÁN THI ĐUA MCDA", H1, Primary, new Rectangle(16, 36, 750, 26), StringAlignment.Near);
            Gfx.String(g, "Tùy biến trọng số đa tiêu chí (Weighted Sum), chuẩn hóa Min-Max [0..100] và thiết lập chính sách thi đua học thuật EPU.", Small, TextSecond, new Rectangle(16, 62, 850, 20), StringAlignment.Near);
        };

        _btnResetDefault.Text = "Khôi phục chuẩn QĐ 412";
        _btnResetDefault.TextFont = SmallBd;
        _btnResetDefault.Fill = SurfaceAlt;
        _btnResetDefault.TextColor = Primary;
        _btnResetDefault.Size = new Size(190, 34);
        _btnResetDefault.Location = new Point(1020, 28);
        _btnResetDefault.Anchor = AnchorStyles.Top | AnchorStyles.Right;

        _btnSaveConfig.Text = "Lưu & Áp dụng (Toàn trường)";
        _btnSaveConfig.TextFont = SmallBd;
        _btnSaveConfig.Fill = Secondary;
        _btnSaveConfig.TextColor = Color.White;
        _btnSaveConfig.Size = new Size(220, 34);
        _btnSaveConfig.Location = new Point(1220, 28);
        _btnSaveConfig.Anchor = AnchorStyles.Top | AnchorStyles.Right;

        _header.Controls.AddRange(new Control[] { _btnResetDefault, _btnSaveConfig });

        // 2. Weights Workbench Panel
        _weightsPanel.Dock = DockStyle.Top;
        _weightsPanel.Height = 360;
        _weightsPanel.BackColor = Surface;
        _weightsPanel.Paint += PaintWeightsPanel;

        ConfigureSlider(_tbAlpha, 18, 0, 60);
        ConfigureSlider(_tbBeta, 35, 0, 70);
        ConfigureSlider(_tbGamma, 20, 0, 50);
        ConfigureSlider(_tbDelta, 15, 0, 40);
        ConfigureSlider(_tbEpsilon, 12, 0, 30);

        _tbAlpha.Location = new Point(36, 92);
        _tbBeta.Location = new Point(36, 148);
        _tbGamma.Location = new Point(36, 204);
        _tbDelta.Location = new Point(36, 260);
        _tbEpsilon.Location = new Point(36, 316);

        _weightsPanel.Controls.AddRange(new Control[] { _tbAlpha, _tbBeta, _tbGamma, _tbDelta, _tbEpsilon });

        // 3. Scoring Rules & Conversion table
        _scoringRulesPanel.Dock = DockStyle.Top;
        _scoringRulesPanel.Height = 320;
        _scoringRulesPanel.BackColor = Surface;
        _scoringRulesPanel.Paint += PaintScoringRulesPanel;

        _scrollContainer.Controls.Add(_scoringRulesPanel);
        _scrollContainer.Controls.Add(_weightsPanel);
        _scrollContainer.Controls.Add(_header);

        Controls.Add(_scrollContainer);
    }

    private static void ConfigureSlider(TrackBar tb, int val, int min, int max)
    {
        tb.Minimum = min;
        tb.Maximum = max;
        tb.Value = val;
        tb.TickFrequency = 5;
        tb.Size = new Size(650, 36);
        tb.Anchor = AnchorStyles.Top | AnchorStyles.Left;
    }

    private void WireEvents()
    {
        void UpdateWeights()
        {
            _weightsPanel.Invalidate();
            double sum = (_tbAlpha.Value + _tbBeta.Value + _tbGamma.Value + _tbDelta.Value + _tbEpsilon.Value) / 100.0;
            StatusHint?.Invoke(this, $"Tổng 5 trọng số MCDA hiện tại: {sum:F2} / 1.00");
        }

        _tbAlpha.ValueChanged += (_, _) => UpdateWeights();
        _tbBeta.ValueChanged += (_, _) => UpdateWeights();
        _tbGamma.ValueChanged += (_, _) => UpdateWeights();
        _tbDelta.ValueChanged += (_, _) => UpdateWeights();
        _tbEpsilon.ValueChanged += (_, _) => UpdateWeights();

        _btnResetDefault.Clicked += (_, _) =>
        {
            _tbAlpha.Value = 20;
            _tbBeta.Value = 35;
            _tbGamma.Value = 20;
            _tbDelta.Value = 15;
            _tbEpsilon.Value = 10;
            UpdateWeights();
            MessageBox.Show("Đã khôi phục ma trận trọng số tiêu chuẩn theo Quyết định số 412/QĐ-ĐHDL.", "Khôi phục thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
        };

        _btnSaveConfig.Clicked += (_, _) =>
        {
            using var dlg = new ConfirmRecalculateDialog(
                _tbAlpha.Value / 100.0,
                _tbBeta.Value / 100.0,
                _tbGamma.Value / 100.0,
                _tbDelta.Value / 100.0,
                _tbEpsilon.Value / 100.0);

            if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
            {
                StatusHint?.Invoke(this, "Đã cập nhật trọng số MCDA thành công & tái tính toán điểm toàn trường — FR-RANK-01");
            }
        };
    }

    private void PaintWeightsPanel(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        int p = 16;
        int w = _weightsPanel.Width - p * 2;
        var r = new Rectangle(p, 10, w, _weightsPanel.Height - 20);
        Gfx.FillRR(g, r, 8, Card);
        Gfx.DrawRR(g, r, 8, Border);

        // Header
        Gfx.String(g, "MA TRẬN 5 TRỌNG SỐ THÀNH PHẦN MCDA (TỔNG = 100%):", SmallBd, Primary, new Rectangle(p + 16, 22, 500, 20), StringAlignment.Near);

        double total = (_tbAlpha.Value + _tbBeta.Value + _tbGamma.Value + _tbDelta.Value + _tbEpsilon.Value) / 100.0;
        bool valid = Math.Abs(total - 1.0) < 0.001;
        var sumBadge = new Rectangle(r.Right - 260, 20, 240, 24);
        Gfx.FillRR(g, sumBadge, 4, valid ? SuccessTint : DangerTint);
        Gfx.String(g, $"Σ Trọng số = {total:F2} ({(int)(total * 100)}%) • {(valid ? "HỢP LỆ" : "CẦN = 1.00")}", SmallBd, valid ? Success : Danger, sumBadge, StringAlignment.Center);

        // Labels for Sliders
        DrawSliderLabel(g, p + 16, 72, "α — Trọng số Số lượng công bố (S_quant):", $"{_tbAlpha.Value}% ({(double)_tbAlpha.Value / 100:F2})");
        DrawSliderLabel(g, p + 16, 128, "β — Trọng số Chất lượng Scopus/WoS (S_qual) [TRỌNG TÂM EPU]:", $"{_tbBeta.Value}% ({(double)_tbBeta.Value / 100:F2})");
        DrawSliderLabel(g, p + 16, 184, "γ — Trọng số Lượt trích dẫn khoa học (S_cite):", $"{_tbGamma.Value}% ({(double)_tbGamma.Value / 100:F2})");
        DrawSliderLabel(g, p + 16, 240, "δ — Trọng số Đóng góp vai trò tác giả (S_role):", $"{_tbDelta.Value}% ({(double)_tbDelta.Value / 100:F2})");
        DrawSliderLabel(g, p + 16, 296, "ε — Trọng số Tính thời sự & Tính gần đây (S_recent):", $"{_tbEpsilon.Value}% ({(double)_tbEpsilon.Value / 100:F2})");

        // Right summary card
        int cardX = p + 720;
        int cardW = r.Right - cardX - 20;
        if (cardW > 240)
        {
            var summaryCard = new Rectangle(cardX, 64, cardW, 260);
            Gfx.FillRR(g, summaryCard, 6, SurfaceAlt);
            Gfx.DrawRR(g, summaryCard, 6, Border);

            Gfx.String(g, "MÔ THỨC TÍNH ĐIỂM CHUẨN HOÁ", SmallBd, Primary, new Rectangle(cardX + 16, 78, cardW - 32, 20), StringAlignment.Near);
            Gfx.String(g, "• Công thức: Điểm = α·S₁ + β·S₂ + γ·S₃ + δ·S₄ + ε·S₅\n• Thang điểm chuẩn: 0 đến 100 điểm tối đa\n• Tiêu chí Q1: 100đ, Q2: 75đ, Q3: 50đ, Q4: 25đ\n• Vai trò: First Author 100%, Corresponding 70%\n• Áp dụng cho: 380 Cán bộ, Giảng viên toàn trường\n• Phiên bản hiện hành: v2026.2 (Active Live)", Small, TextPrimary, new Rectangle(cardX + 16, 106, cardW - 32, 170), StringAlignment.Near);
        }
    }

    private static void DrawSliderLabel(Graphics g, int x, int y, string label, string val)
    {
        Gfx.String(g, label, CaptionBd, TextPrimary, new Rectangle(x, y, 480, 18), StringAlignment.Near);
        Gfx.String(g, val, CaptionBd, Secondary, new Rectangle(x + 500, y, 150, 18), StringAlignment.Near);
    }

    private void PaintScoringRulesPanel(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        int p = 16;
        var r = new Rectangle(p, 10, _scoringRulesPanel.Width - p * 2, _scoringRulesPanel.Height - 20);
        Gfx.FillRR(g, r, 8, Card);
        Gfx.DrawRR(g, r, 8, Border);

        Gfx.String(g, "BẢNG QUY ĐỔI ĐIỂM THÀNH PHẦN THEO PHÂN LOẠI ẤN PHẨM & VAI TRÒ:", SmallBd, Primary, new Rectangle(p + 16, 20, 600, 22), StringAlignment.Near);

        // Mini Table
        int thY = 48;
        var thRect = new Rectangle(p + 16, thY, r.Width - 32, 28);
        Gfx.FillRR(g, thRect, 4, SurfaceAlt);
        Gfx.String(g, "TIÊU CHÍ PHÂN HẠNG", CaptionBd, TextMuted, new Rectangle(thRect.X + 10, thY + 6, 240, 18), StringAlignment.Near);
        Gfx.String(g, "ĐIỂM NGUYÊN (MAX 100)", CaptionBd, TextMuted, new Rectangle(thRect.X + 260, thY + 6, 160, 18), StringAlignment.Center);
        Gfx.String(g, "GIỜ CHUẨN NCKH", CaptionBd, TextMuted, new Rectangle(thRect.X + 440, thY + 6, 160, 18), StringAlignment.Center);
        Gfx.String(g, "MỨC THƯỞNG EPU (VNĐ)", CaptionBd, TextMuted, new Rectangle(thRect.Right - 200, thY + 6, 180, 18), StringAlignment.Far);

        string[,] rows = {
            { "Bài báo Scopus / WoS Phân vị Q1 (Top 25%)", "100 Điểm", "+250 Giờ", "40.000.000 VNĐ" },
            { "Bài báo Scopus / WoS Phân vị Q2 (Top 50%)", "75 Điểm", "+180 Giờ", "25.000.000 VNĐ" },
            { "Bài báo Scopus / WoS Phân vị Q3 (Top 75%)", "50 Điểm", "+120 Giờ", "15.000.000 VNĐ" },
            { "Bài báo Scopus / WoS Phân vị Q4", "25 Điểm", "+80 Giờ", "8.000.000 VNĐ" },
            { "Bài báo Tạp chí Khoa học & Công nghệ EPU", "30 Điểm", "+60 Giờ", "5.000.000 VNĐ" }
        };

        int rowY = thY + 32;
        for (int i = 0; i < 5; i++)
        {
            using var line = new Pen(BorderLight);
            g.DrawLine(line, thRect.X, rowY + 30, thRect.Right, rowY + 30);

            Gfx.String(g, rows[i, 0], SmallBd, TextPrimary, new Rectangle(thRect.X + 10, rowY + 6, 240, 20), StringAlignment.Near);
            Gfx.String(g, rows[i, 1], SmallBd, BadgeQ1, new Rectangle(thRect.X + 260, rowY + 6, 160, 20), StringAlignment.Center);
            Gfx.String(g, rows[i, 2], Small, Primary, new Rectangle(thRect.X + 440, rowY + 6, 160, 20), StringAlignment.Center);
            Gfx.String(g, rows[i, 3], SmallBd, Secondary, new Rectangle(thRect.Right - 200, rowY + 6, 180, 20), StringAlignment.Far);

            rowY += 32;
        }
    }

    public void OnNavigatedTo(object? parameter = null)
    {
        _weightsPanel.Invalidate();
        _scoringRulesPanel.Invalidate();
    }
}

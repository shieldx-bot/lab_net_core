using System;
using System.Drawing;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Hộp thoại cảnh báo và xác nhận cập nhật trọng số MCDA (screen_10_admin_mcda_confirm_modal).
/// Ánh xạ SRS: FR-RANK-01, FR-SYS-09 (Xác thực hành động quản trị quan trọng, yêu cầu nhập mã xác thực).
/// </summary>
public sealed class ConfirmRecalculateDialog : Form
{
    private readonly double _alpha, _beta, _gamma, _delta, _epsilon;
    private readonly TextBox _txtConfirmCode = new();
    private readonly CheckBox _chkAgreement = new();
    private readonly FlatButton _btnExecute = new();
    private readonly FlatButton _btnCancel = new();

    public ConfirmRecalculateDialog(double a, double b, double g, double d, double e)
    {
        _alpha = a; _beta = b; _gamma = g; _delta = d; _epsilon = e;

        Text = "Xác nhận hành động quan trọng — Cập nhật Thuật toán MCDA toàn trường";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(740, 560);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Card;
        KeyPreview = true;
        KeyDown += (_, evt) => { if (evt.KeyCode == Keys.Escape) Close(); };

        BuildUI();
    }

    private void BuildUI()
    {
        // Top Warning Header
        var header = new Panel { Dock = DockStyle.Top, Height = 95, BackColor = Secondary, Padding = new Padding(20) };
        header.Paint += (s, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            Icons.Draw(g, IconId.Shield, 20, 24, 32, Color.White);
            Gfx.String(g, "CRITICAL SYS-ALERT: MÃ FR-RANK-01", CaptionBd, WithAlpha(Color.White, 200), new Rectangle(62, 18, 300, 16), StringAlignment.Near);
            Gfx.String(g, "XÁC NHẬN CẬP NHẬT TRỌNG SỐ THUẬT TOÁN MCDA TOÀN TRƯỜNG", H2, Color.White, new Rectangle(62, 36, 620, 26), StringAlignment.Near);
            Gfx.String(g, "Hành động này sẽ kích hoạt tính toán lại thứ hạng thi đua cho 380 giảng viên trên CSDL hệ thống.", Small, WithAlpha(Color.White, 230), new Rectangle(62, 64, 620, 20), StringAlignment.Near);
        };

        // Body Canvas
        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24), BackColor = Card };
        body.Paint += (s, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            int y = 14;
            // Impact box
            var box = new Rectangle(20, y, body.Width - 40, 120);
            Gfx.FillRR(g, box, 6, DangerTint);
            Gfx.DrawRR(g, box, 6, Danger);

            Gfx.String(g, "ĐÁNH GIÁ TÁC ĐỘNG HỆ THỐNG (SYSTEM IMPACT ASSESSMENT):", SmallBd, Danger, new Rectangle(32, y + 10, box.Width - 24, 20), StringAlignment.Near);
            Gfx.String(g, $"• Áp dụng bộ trọng số mới: α={_alpha:F2}, β={_beta:F2}, γ={_gamma:F2}, δ={_delta:F2}, ε={_epsilon:F2} (Tổng: {(_alpha + _beta + _gamma + _delta + _epsilon):F2})", Small, TextPrimary, new Rectangle(32, y + 32, box.Width - 24, 20), StringAlignment.Near);
            Gfx.String(g, "• Toàn bộ bảng xếp hạng thi đua phân vị Q1..Q4 sẽ được ghi đè tự động vào CSDL.", Small, TextPrimary, new Rectangle(32, y + 54, box.Width - 24, 20), StringAlignment.Near);
            Gfx.String(g, "• Phát sinh bản ghi nhật ký vĩnh viễn (Audit Log) lưu vết tài khoản thực hiện.", Small, TextPrimary, new Rectangle(32, y + 76, box.Width - 24, 20), StringAlignment.Near);
            Gfx.String(g, "• Tác vụ nền mất khoảng 1.5 - 3.0 giây để hoàn tất cho toàn bộ các khoa viện.", Small, TextPrimary, new Rectangle(32, y + 96, box.Width - 24, 20), StringAlignment.Near);

            y = 150;
            Gfx.String(g, "Để xác nhận, vui lòng nhập chính xác chuỗi xác thực bên dưới:", SmallBd, TextPrimary, new Rectangle(20, y, body.Width - 40, 20), StringAlignment.Near);
            Gfx.String(g, "Mã yêu cầu: CONFIRM-MCDA-2026", SmallBd, Primary, new Rectangle(20, y + 22, body.Width - 40, 20), StringAlignment.Near);
        };

        _txtConfirmCode.Font = BodyBold;
        _txtConfirmCode.Location = new Point(20, 220);
        _txtConfirmCode.Size = new Size(680, 36);
        _txtConfirmCode.PlaceholderText = "Nhập CONFIRM-MCDA-2026 vào đây...";

        _chkAgreement.Font = Small;
        _chkAgreement.Text = "Tôi xác nhận hiểu rõ mọi tác động pháp lý và đã có sự phê duyệt từ Hội đồng Khoa học EPU.";
        _chkAgreement.Location = new Point(20, 270);
        _chkAgreement.Size = new Size(680, 40);

        void ValidateInput()
        {
            bool codeMatch = _txtConfirmCode.Text.Trim().Equals("CONFIRM-MCDA-2026", StringComparison.Ordinal);
            _btnExecute.Fill = (codeMatch && _chkAgreement.Checked) ? Secondary : Border;
            _btnExecute.Enabled = codeMatch && _chkAgreement.Checked;
        }

        _txtConfirmCode.TextChanged += (_, _) => ValidateInput();
        _chkAgreement.CheckedChanged += (_, _) => ValidateInput();

        // Footer Actions
        var footer = new Panel { Dock = DockStyle.Bottom, Height = 64, BackColor = SurfaceAlt, Padding = new Padding(16) };
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };

        _btnExecute.Text = "✓ Xác nhận & Tái tính toán";
        _btnExecute.TextFont = SmallBd;
        _btnExecute.Fill = Border;
        _btnExecute.TextColor = Color.White;
        _btnExecute.Size = new Size(220, 36);
        _btnExecute.Enabled = false;
        _btnExecute.Clicked += (_, _) =>
        {
            DialogResult = DialogResult.OK;
            Close();
        };

        _btnCancel.Text = "Hủy bỏ (Esc)";
        _btnCancel.TextFont = SmallBd;
        _btnCancel.Fill = Surface;
        _btnCancel.TextColor = TextPrimary;
        _btnCancel.Size = new Size(120, 36);
        _btnCancel.Clicked += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        flow.Controls.AddRange(new Control[] { _btnExecute, _btnCancel });
        footer.Controls.Add(flow);

        body.Controls.Add(_txtConfirmCode);
        body.Controls.Add(_chkAgreement);

        Controls.Add(body);
        Controls.Add(footer);
        Controls.Add(header);
    }
}

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Data;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// MÀN HÌNH 6b — Modal "Bảng giải trình đóng góp học thuật &amp; công thức tính điểm
/// MCDA" (screen_06_mcda_score_breakdown_modal). Hiển thị công thức TOPSIS
/// Weighted Sum với số liệu thật của nhà khoa học, 5 thẻ chỉ số chuẩn hóa
/// Min-Max, bảng đối soát công trình tiêu biểu và chú giải pháp lý kiểm toán.
/// ESC hoặc nút đóng để đóng modal; kéo vùng header để di chuyển.
/// </summary>
public sealed class ScoreBreakdownDialog : Form
{
    private readonly ScoreBreakdownModel _model;
    private readonly EpuPanel _scrollHost = new() { AutoScroll = true };
    private readonly BreakdownCanvas _canvas;
    private readonly FlatButton _closeBtn;
    private readonly FlatButton _pdfBtn, _reviewBtn, _dismissBtn;

    /// <summary>Gợi ý trạng thái bắn về màn hình chủ sau khi bấm tác vụ.</summary>
    public event Action<string>? Hint;

    public ScoreBreakdownDialog(ScoreBreakdownModel model)
    {
        _model = model;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        KeyPreview = true;
        BackColor = Card;
        DoubleBuffered = true;
        Size = new Size(BreakdownCanvas.ContentW + 2 * 24 + 14, Math.Min(840, SystemInformation.VirtualScreen.Height - 60));

        _closeBtn = new FlatButton
        {
            Text = "ESC  Đóng", TextFont = SmallBd,
            Fill = WithAlpha(TextPrimary, 12), BorderColor = Border, TextColor = TextSecond,
            Size = new Size(96, 30), Radius = 6
        };
        _closeBtn.Clicked += (_, _) => Close();

        _pdfBtn = new FlatButton
        {
            Text = "Xuất Phiếu Giải trình (PDF QR & Ký số)", Icon = IconId.FilePdf, TextFont = SmallBd,
            Fill = Secondary, TextColor = Color.White, Size = new Size(320, 38), Radius = 8
        };
        _reviewBtn = new FlatButton
        {
            Text = "Đề nghị rà soát Hội đồng", Icon = IconId.FactCheck, TextFont = SmallBd,
            Fill = Card, BorderColor = Border, TextColor = TextSecond, Size = new Size(246, 38), Radius = 8
        };
        _dismissBtn = new FlatButton
        {
            Text = "Đóng cửa sổ", TextFont = SmallBd,
            Fill = Card, BorderColor = Border, TextColor = TextSecond, Size = new Size(140, 38), Radius = 8
        };
        _pdfBtn.Clicked += (_, _) => Hint?.Invoke($"Đã xuất Phiếu giải trình MCDA PDF & Ký số — {_model.Entry.Name} (FR-REPORT-02)");
        _reviewBtn.Clicked += (_, _) => Hint?.Invoke($"Đã ghi nhận đề nghị rà soát điểm trong 07 ngày làm việc — {_model.Entry.Name} (FR-RANK-05)");
        _dismissBtn.Clicked += (_, _) => Close();

        _canvas = new BreakdownCanvas(_model) { Hint = h => Hint?.Invoke(h) };
        _scrollHost.Controls.Add(_canvas);
        Controls.Add(_scrollHost);
        Controls.AddRange(new Control[] { _closeBtn, _pdfBtn, _reviewBtn, _dismissBtn });

        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) Close(); };
        LayoutControls();
    }

    private void LayoutControls()
    {
        _scrollHost.SetBounds(1, 0, ClientSize.Width - 2, ClientSize.Height - 52);
        _scrollHost.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

        _canvas.Location = new Point(24, 0);
        _canvas.Size = new Size(BreakdownCanvas.ContentW, _canvas.ComputeHeight());

        _closeBtn.Location = new Point(ClientSize.Width - _closeBtn.Width - 18, 14);
        _pdfBtn.Location = new Point(18, ClientSize.Height - 46);
        _reviewBtn.Location = new Point(18 + 330, ClientSize.Height - 46);
        _dismissBtn.Location = new Point(ClientSize.Width - _dismissBtn.Width - 18, ClientSize.Height - 46);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        LayoutControls(); // kịch bản DPI khác nhau → đặt lại sau khi hiển thị
    }

    // ----- Kéo cửa sổ bằng vùng header -----
    [DllImport("user32.dll")] private static extern bool ReleaseCapture();
    [DllImport("user32.dll")] private static extern int SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Y < 108)
        {
            ReleaseCapture();
            _ = SendMessage(Handle, 0xA1, 0x2, 0);
        }
    }
}

/// <summary>Vẽ toàn bộ nội dung giải trình điểm — canvas cao cố định nằm trong scrollHost.</summary>
public sealed class BreakdownCanvas : EpuPanel
{
    public const int ContentW = 1140;
    private readonly ScoreBreakdownModel _model;

    public Action<string>? Hint;

    public BreakdownCanvas(ScoreBreakdownModel model)
    {
        _model = model;
        BackColor = Card;
        DoubleBuffered = true;
    }
    public int ComputeHeight()
    {
        // header 122 + công thức 104 + 5 thẻ 158 + bảng (34 + 5×58) + pháp lý 116 + audit 24
        int h = 122 + 104 + 158 + 34 + _model.Evidence.Count * 58 + 16 + 116;
        if (_model.Entry.AuditFactor < 1.0) h += 24;
        return h + 16;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.Clear(Card);
        var E = _model.Entry;

        int pad = 8;
        int w = Width - pad * 2;

        // ================= HEADER =================
        var iconBox = new Rectangle(pad, 16, 46, 46);
        Gfx.FillRR(g, iconBox, 10, Primary);
        Icons.Draw(g, IconId.Chart, iconBox.X + 11, iconBox.Y + 11, 24, Gold);

        Gfx.String(g, "TOPSIS - MCDA ENGINE", MicroBold, Info, new Rectangle(iconBox.Right + 14, 18, 260, 14), StringAlignment.Near);
        Gfx.String(g, "FR-RANK-03 • MỤC 3.6", Micro, TextMuted, new Rectangle(iconBox.Right + 14, 34, 260, 13), StringAlignment.Near);
        Gfx.String(g, "BẢNG GIẢI TRÌNH ĐÓNG GÓP HỌC THUẬT & CÔNG THỨC TÍNH ĐIỂM MCDA",
            new Font("Segoe UI", 16f, FontStyle.Bold, GraphicsUnit.Pixel), Primary,
            new Rectangle(iconBox.Right + 14, 50, w - 220, 24), StringAlignment.Near);

        string rankTxt = $"HẠNG {Math.Max(1, E.SandboxRank)} TOÀN TRƯỜNG";
        var rw = Gfx.Measure(g, rankTxt, MicroBold);
        var rankChip = new Rectangle(Width - pad - (int)rw.Width - 26, 22, (int)rw.Width + 26, 24);
        Gfx.FillRR(g, rankChip, 12, Primary);
        Gfx.String(g, rankTxt, MicroBold, Color.White, rankChip, StringAlignment.Center);

        Gfx.String(g,
            $"Minh bạch hóa thuật toán đa tiêu chí chuẩn hóa theo Quyết định số 412/QĐ-ĐHĐL  •  Đối tượng: {E.Name} ({E.Department})  •  Niên khóa: {_model.Cycle}",
            Small, TextSecond, new Rectangle(pad, 88, w, 18), StringAlignment.Near);

        using (var sep = new Pen(Border)) g.DrawLine(sep, pad, 112, Width - pad, 112);

        // ================= CÔNG THỨC =================
        int y = 126;
        Gfx.String(g, "CÔNG THỨC TỔNG QUÁT ĐA TIÊU CHÍ (TOPSIS WEIGHTED SUM)", SmallBd, TextPrimary,
            new Rectangle(pad, y, 560, 18), StringAlignment.Near);
        string sumTxt = $"Trọng số tổng hòa Σ(W) = {_model.Weights.Sum:0.00}{(_model.Weights.IsValid ? " — Hợp lệ ✓" : " — Chưa hợp lệ")}";
        var sumW = Gfx.Measure(g, sumTxt, MicroBold);
        var sumChip = new Rectangle(Width - pad - (int)sumW.Width - 20, y - 2, (int)sumW.Width + 20, 22);
        Gfx.FillRR(g, sumChip, 4, _model.Weights.IsValid ? SuccessTint : WarningTint);
        Gfx.String(g, sumTxt, MicroBold, _model.Weights.IsValid ? Success : Warning, sumChip, StringAlignment.Center);
        y += 26;

        var formulaBox = new Rectangle(pad, y, w - 260, 92);
        Gfx.FillRR(g, formulaBox, 8, SurfaceLow);
        Gfx.DrawRR(g, formulaBox, 8, Border);
        Gfx.String(g, "Mô hình", Micro, TextMuted, new Rectangle(formulaBox.X + 16, y + 10, 200, 14), StringAlignment.Near);
        Gfx.String(g, "Score_MCDA = α·S_quant + β·S_qual + γ·S_cit + δ·S_role + ε·S_rec",
            new Font("Consolas", 13f, FontStyle.Bold, GraphicsUnit.Pixel), Primary,
            new Rectangle(formulaBox.X + 16, y + 28, formulaBox.Width - 24, 20), StringAlignment.Near);
        Gfx.String(g, _model.FormulaLine,
            new Font("Consolas", 12f, FontStyle.Regular, GraphicsUnit.Pixel), TextSecond,
            new Rectangle(formulaBox.X + 16, y + 54, formulaBox.Width - 24, 32), StringAlignment.Near);

        var totalBox = new Rectangle(Width - pad - 244, y, 244, 92);
        Gfx.FillRR(g, totalBox, 8, Primary);
        Gfx.String(g, "Điểm tổng kết", Micro, WithAlpha(Color.White, 180), new Rectangle(totalBox.X + 16, y + 12, 120, 14), StringAlignment.Near);
        Gfx.String(g, _model.FinalScore.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
            new Font("Segoe UI", 26f, FontStyle.Bold, GraphicsUnit.Pixel), Gold,
            new Rectangle(totalBox.X + 16, y + 28, 150, 38), StringAlignment.Near);
        Gfx.String(g, "/ 100 pt", Small, WithAlpha(Color.White, 170), new Rectangle(totalBox.Right - 84, y + 42, 72, 18), StringAlignment.Near);
        y += 106;

        // ================= 5 CHỈ SỐ THÀNH PHẦN =================
        Gfx.String(g, "CẤU TRÚC 5 CHỈ SỐ THÀNH PHẦN CHUẨN HÓA MIN-MAX", SmallBd, TextPrimary,
            new Rectangle(pad, y, 560, 18), StringAlignment.Near);
        Gfx.String(g, "Cập nhật lúc: 14/08/2026 • Đồng bộ định kỳ Scopus & WoS", Micro, TextMuted,
            new Rectangle(Width - pad - 340, y, 340, 16), StringAlignment.Far);
        y += 26;

        var norm = _model.Weights.Normalized;
        var items = E.WeightedItems(norm);
        var norms = new[]
        {
            (E.Norm.Quant, "S_quant", "α", norm.Quant, items.Quant, "Số lượng công bố"),
            (E.Norm.Qual,  "S_qual",  "β", norm.Qual,  items.Qual,  "Chất lượng Scopus Q1-Q4"),
            (E.Norm.Cit,   "S_cit",   "γ", norm.Cit,   items.Cit,   "Trích dẫn (log-scale chuẩn hóa)"),
            (E.Norm.Role,  "S_role",  "δ", norm.Role,  items.Role,  "CRediT: Tác giả chính/Corr."),
            (E.Norm.Rec,   "S_rec",   "ε", norm.Rec,   items.Rec,   "Tính cập nhật 3 năm: e^(-λ·t)")
        };
        int cardW = (w - 4 * 12) / 5;
        for (int i = 0; i < norms.Length; i++)
        {
            var (score, key, greek, weight, weighted, desc) = norms[i];
            var box = new Rectangle(pad + i * (cardW + 12), y, cardW, 118);
            Gfx.FillRR(g, box, 8, Card);
            Gfx.DrawRR(g, box, 8, Border);

            string title = $"{key} ({greek}={Math.Round(weight * 100)}%)";
            Gfx.String(g, title, MicroBold, i == 1 ? OnErrorCont : Primary, new Rectangle(box.X + 12, box.Y + 10, box.Width - 66, 16), StringAlignment.Near);
            Gfx.String(g, $"{score:0.0} pt", MicroBold, TextSecond, new Rectangle(box.Right - 64, box.Y + 10, 54, 16), StringAlignment.Far);

            int cap = (int)Math.Round(100 * weight);
            Gfx.String(g, $"{weighted:0.00}", new Font("Segoe UI", 15f, FontStyle.Bold, GraphicsUnit.Pixel), Primary,
                new Rectangle(box.X + 12, box.Y + 30, 80, 22), StringAlignment.Near);
            Gfx.String(g, $"/ {cap}", Micro, TextMuted, new Rectangle(box.X + 94, box.Y + 36, 60, 14), StringAlignment.Near);

            var bar = new Rectangle(box.X + 12, box.Y + 62, box.Width - 24, 6);
            Gfx.FillRR(g, bar, 3, SurfaceAlt);
            int fill = Math.Min(bar.Width, (int)(bar.Width * score / 100.0));
            if (fill > 0) Gfx.FillRR(g, new Rectangle(bar.X, bar.Y, fill, bar.Height), 3, McdaCriteria.ColorOf((McdaKey)i));

            Gfx.String(g, desc, Micro, TextMuted, new Rectangle(box.X + 12, box.Y + 78, box.Width - 24, 34), StringAlignment.Near);
        }
        y += 134;

        // ================= BẢNG CÔNG TRÌNH TIÊU BIỂU =================
        Gfx.String(g, "BẢNG DỮ LIỆU ĐỐI SOÁT CHI TIẾT TỪNG CÔNG TRÌNH TIÊU BIỂU", SmallBd, TextPrimary,
            new Rectangle(pad, y, 560, 18), StringAlignment.Near);
        var coreChip = new Rectangle(pad + 486, y - 2, 152, 22);
        Gfx.FillRR(g, coreChip, 4, InfoTint);
        Gfx.String(g, $"{_model.Evidence.Count} Hồ sơ nòng cốt", MicroBold, Info, coreChip, StringAlignment.Center);
        Gfx.String(g, "Sắp xếp: Điểm giảm dần  ⇅", Micro, TextSecond, new Rectangle(Width - pad - 220, y, 220, 16), StringAlignment.Far);
        y += 26;

        int[] cw = { 108, 396, 58, 148, 88, 158, 92, 92 };
        int totalW = cw.Sum();
        using (var hb = new SolidBrush(SurfaceLow))
            g.FillRectangle(hb, pad, y, totalW, 34);
        var heads = new[] { "MÃ CÔNG\nTRÌNH", "TÊN ẤN PHẨM / ĐỀ TÀI NCKH", "NĂM", "PHÂN VỊ / CẤP", "HỆ SỐ\nIF/ĐIỂM", "VAI TRÒ &\nCREDIT", "ĐIỂM\nQUY ĐỔI", "TRẠNG\nTHÁI" };
        using var hf = new Font("Segoe UI", 9.5f, FontStyle.Bold, GraphicsUnit.Pixel);
        int hx = pad;
        for (int i = 0; i < heads.Length; i++)
        {
            Gfx.String(g, heads[i], hf, TextSecond, new Rectangle(hx + 8, y, cw[i] - 10, 34), StringAlignment.Near, StringAlignment.Center);
            hx += cw[i];
        }
        y += 34;

        for (int r = 0; r < _model.Evidence.Count; r++)
        {
            var row = _model.Evidence[r];
            int rh = 58;
            if (r % 2 == 1)
                using (var b = new SolidBrush(WithAlpha(SurfaceAlt, 90)))
                    g.FillRectangle(b, pad, y, totalW, rh);

            int x = pad;
            Gfx.String(g, row.Code, SmallBd, Info, new Rectangle(x + 8, y + 6, cw[0] - 10, 18), StringAlignment.Near);
            x += cw[0];

            Gfx.String(g, row.Title, SmallBd, TextPrimary, new Rectangle(x + 8, y + 6, cw[1] - 12, 18), StringAlignment.Near);
            Gfx.String(g, row.Source, Micro, TextMuted, new Rectangle(x + 8, y + 28, cw[1] - 12, 24), StringAlignment.Near);
            x += cw[1];

            Gfx.String(g, row.Year.ToString(), Small, TextSecond, new Rectangle(x + 8, y, cw[2] - 10, rh), StringAlignment.Near, StringAlignment.Center);
            x += cw[2];

            var (chipBack, chipFore) = row.ChipColors;
            Gfx.String(g, row.QuartileDetail, MicroBold, chipFore, new Rectangle(x + 8, y, cw[3] - 10, rh), StringAlignment.Near, StringAlignment.Center);
            x += cw[3];

            Gfx.String(g, row.IfOrFund, Small, TextSecond, new Rectangle(x + 8, y, cw[4] - 10, rh), StringAlignment.Near, StringAlignment.Center);
            x += cw[4];

            Gfx.String(g, row.Role, Micro, TextSecond, new Rectangle(x + 8, y + 8, cw[5] - 10, 20), StringAlignment.Near);
            Gfx.String(g, $"CRediT: {row.CreditPercent}%", MicroBold, TextPrimary, new Rectangle(x + 8, y + 30, cw[5] - 10, 16), StringAlignment.Near);
            x += cw[5];

            Gfx.String(g, $"+{row.Points:0.00} pt", SmallBd, Success, new Rectangle(x + 8, y, cw[6] - 10, rh), StringAlignment.Near, StringAlignment.Center);
            x += cw[6];

            bool done = row.Status.StartsWith("Đã", StringComparison.Ordinal);
            using (var db = new SolidBrush(done ? Success : Warning))
                g.FillEllipse(db, x + 8, y + rh / 2 - 4, 8, 8);
            var stParts = SplitStatus(row.Status);
            Gfx.String(g, stParts.head, MicroBold, TextPrimary, new Rectangle(x + 20, y + rh / 2 - 14, cw[7] - 22, 16), StringAlignment.Near);
            Gfx.String(g, stParts.tail, MicroBold, TextPrimary, new Rectangle(x + 20, y + rh / 2 + 2, cw[7] - 22, 16), StringAlignment.Near);

            y += rh;
            using (var lp = new Pen(WithAlpha(Border, 200)))
                g.DrawLine(lp, pad, y - 1, pad + totalW, y - 1);
        }
        y += 16;

        // ================= CHÚ GIẢI PHÁP LÝ =================
        var legal = new Rectangle(pad, y, w, 88);
        Gfx.FillRR(g, legal, 8, InfoTint);
        Icons.Draw(g, IconId.Shield, legal.X + 14, y + 14, 20, Info);
        Gfx.String(g, "Chú giải Pháp lý & Kiểm toán Thuật toán Học thuật Tự động", MicroBold, Info,
            new Rectangle(legal.X + 44, y + 12, legal.Width - 60, 16), StringAlignment.Near);
        Gfx.String(g,
            "Thuật toán MCDA được kiểm toán tự động độc lập qua thư viện khoa học. Mọi dữ liệu trích dẫn được đồng bộ tự động hàng tuần từ Clarivate Web of Science và Elsevier Scopus API. " +
            "Nhà khoa học có quyền gửi kiến nghị rà soát điểm số trong vòng 07 ngày làm việc kể từ ngày công bố bảng xếp hạng dự thảo.",
            Micro, TextSecond, new Rectangle(legal.X + 44, y + 32, legal.Width - 60, 48), StringAlignment.Near);
        y += 102;

        // Dòng kiểm toán — chỉ hiện khi có hệ số hiệu chỉnh
        if (E.AuditFactor < 1.0)
        {
            Gfx.String(g, _model.AuditLine, new Font("Consolas", 11f, FontStyle.Regular, GraphicsUnit.Pixel), TextMuted,
                new Rectangle(pad, y, w, 16), StringAlignment.Near);
        }
    }

    private static (string head, string tail) SplitStatus(string status)
    {
        var parts = status.Split(' ');
        if (parts.Length <= 2) return (status, "");
        int mid = (int)Math.Ceiling(parts.Length / 2.0);
        return (string.Join(" ", parts.Take(mid)), string.Join(" ", parts.Skip(mid)));
    }
}

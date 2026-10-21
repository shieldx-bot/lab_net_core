using System;
using System.Drawing;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Trình so sánh chi tiết phiên bản bài nộp (screen_08_publication_version_diff_viewer).
/// Ánh xạ SRS: FR-PUB-03 (Version Diff Viewer: so sánh bản gốc v1.0 và bản sửa đổi v2.0).
/// </summary>
public sealed class VersionDiffViewerDialog : Form
{
    private readonly EpuPanel _header = new();
    private readonly SplitContainer _splitter = new();
    private readonly EpuPanel _leftCol = new();
    private readonly EpuPanel _rightCol = new();
    private readonly FlatButton _btnClose = new();

    public VersionDiffViewerDialog(string publicationCode = "PUB-2026-0412")
    {
        Text = $"EPU Research Hub — Trình so sánh phiên bản: {publicationCode}";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(1300, 800);
        MinimumSize = new Size(1000, 650);
        BackColor = Surface;
        KeyPreview = true;
        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) Close(); };

        _header.Dock = DockStyle.Top;
        _header.Height = 110;
        _header.BackColor = Card;
        _header.Paint += (s, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            Gfx.String(g, "EPU Research Hub  ›  Quản trị & Thẩm định  ›  So sánh chi tiết Phiên bản (Version Diff Viewer)", Small, TextMuted, new Rectangle(20, 12, 700, 20), StringAlignment.Near);
            
            var badge = new Rectangle(20, 36, 110, 22);
            Gfx.FillRR(g, badge, 4, Primary);
            Gfx.String(g, publicationCode, SmallBd, Color.White, badge, StringAlignment.Center);

            var diffBadge = new Rectangle(140, 36, 170, 22);
            Gfx.FillRR(g, diffBadge, 4, DangerTint);
            Gfx.String(g, "● REVISION RESUBMITTED", SmallBd, Danger, diffBadge, StringAlignment.Center);

            Gfx.String(g, "Deep Learning Framework for Power Grid Fault Diagnosis and Automated Recovery in Smart Substations", H2, TextPrimary, new Rectangle(20, 64, _header.Width - 220, 26), StringAlignment.Near);
        };

        _btnClose.Text = "✕ Đóng chế độ so sánh (Esc)";
        _btnClose.TextFont = SmallBd;
        _btnClose.Fill = SurfaceAlt;
        _btnClose.TextColor = TextPrimary;
        _btnClose.Size = new Size(210, 34);
        _btnClose.Location = new Point(1050, 48);
        _btnClose.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _btnClose.Clicked += (_, _) => Close();
        _header.Controls.Add(_btnClose);

        _splitter.Dock = DockStyle.Fill;
        _splitter.Orientation = Orientation.Vertical;
        _splitter.SplitterDistance = 640;
        _splitter.SplitterWidth = 6;
        _splitter.BackColor = Border;

        // Left Col: v1.0
        _leftCol.Dock = DockStyle.Fill;
        _leftCol.BackColor = Card;
        _leftCol.AutoScroll = true;
        _leftCol.Paint += PaintLeftVersion;

        // Right Col: v2.0
        _rightCol.Dock = DockStyle.Fill;
        _rightCol.BackColor = Card;
        _rightCol.AutoScroll = true;
        _rightCol.Paint += PaintRightVersion;

        _splitter.Panel1.Controls.Add(_leftCol);
        _splitter.Panel2.Controls.Add(_rightCol);

        Controls.Add(_splitter);
        Controls.Add(_header);
    }

    private void PaintLeftVersion(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        int p = 16;
        int w = _leftCol.Width - p * 2;

        // Header block v1
        var headBox = new Rectangle(p, p, w, 48);
        Gfx.FillRR(g, headBox, 6, SurfaceAlt);
        Gfx.String(g, "V1.0  •  BẢN GỐC (LƯU TRỮ)", SmallBd, Primary, new Rectangle(p + 12, p + 6, 300, 20), StringAlignment.Near);
        Gfx.String(g, "Nộp lúc: 09:15 12/03/2026 — Thẩm định viên: Trần Thị B (Yêu cầu sửa đổi)", Caption, TextMuted, new Rectangle(p + 12, p + 26, w - 24, 16), StringAlignment.Near);

        int y = p + 60;
        DrawField(g, p, ref y, w, "1. Tác giả & Thứ tự vai trò:", "PGS.TS. Nguyễn Văn A, ThS. Trần Văn B", isDiff: false);
        DrawField(g, p, ref y, w, "2. Khai báo CRediT Taxonomy:", "Chưa phân rã vai trò chi tiết cho đồng tác giả.", isDiff: true, isOld: true);
        DrawField(g, p, ref y, w, "3. DOI & Minh chứng xuất bản:", "10.1109/TPWRD.2025.109283 (Chưa đính kèm PDF có Watermark)", isDiff: true, isOld: true);
        DrawField(g, p, ref y, w, "4. Tóm tắt Abstract:", "Nghiên cứu ứng dụng Deep Learning trong phát hiện sự cố lưới điện phân phối thông minh...", isDiff: false);
        DrawField(g, p, ref y, w, "5. Giờ NCKH & Khen thưởng:", "0 Giờ NCKH / 0 VNĐ (Đang giữ lại chờ thẩm định)", isDiff: true, isOld: true);
    }

    private void PaintRightVersion(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        int p = 16;
        int w = _rightCol.Width - p * 2;

        // Header block v2
        var headBox = new Rectangle(p, p, w, 48);
        Gfx.FillRR(g, headBox, 6, PrimaryCont);
        Gfx.String(g, "V2.0  •  BẢN SỬA ĐỔI NỘP LẠI (HIỆN HÀNH)", SmallBd, Color.White, new Rectangle(p + 12, p + 6, 350, 20), StringAlignment.Near);
        Gfx.String(g, "Nộp lúc: 10:48 14/08/2026 — Đã bổ sung đầy đủ minh chứng theo ý kiến Cấp 1", Caption, SurfaceAlt, new Rectangle(p + 12, p + 26, w - 24, 16), StringAlignment.Near);

        int y = p + 60;
        DrawField(g, p, ref y, w, "1. Tác giả & Thứ tự vai trò:", "PGS.TS. Nguyễn Văn A (First), ThS. Trần Văn B (Co-Author)", isDiff: false);
        DrawField(g, p, ref y, w, "2. Khai báo CRediT Taxonomy [ĐÃ CẬP NHẬT]:", "Nguyễn Văn A: Methodology, Software, Writing.\nTrần Văn B: Investigation, Data curation, Validation.", isDiff: true, isOld: false);
        DrawField(g, p, ref y, w, "3. DOI & Minh chứng xuất bản [ĐÃ BỔ SUNG]:", "10.1109/TPWRD.2025.109283 — Đã tải file: Proof_Fulltext_EPU_Watermark.pdf (14 trang, 4.2 MB)", isDiff: true, isOld: false);
        DrawField(g, p, ref y, w, "4. Tóm tắt Abstract:", "Nghiên cứu ứng dụng Deep Learning trong phát hiện sự cố lưới điện phân phối thông minh...", isDiff: false);
        DrawField(g, p, ref y, w, "5. Giờ NCKH & Khen thưởng [DỰ KIẾN DUYỆT]:", "+250 Giờ NCKH  •  40.000.000 VNĐ (Khen thưởng Scopus Q1 EPU)", isDiff: true, isOld: false);
    }

    private void DrawField(Graphics g, int x, ref int y, int w, string label, string content, bool isDiff, bool isOld = false)
    {
        var box = new Rectangle(x, y, w, 68);
        Color bg = isDiff ? (isOld ? DangerTint : SuccessTint) : SurfaceAlt;
        Color border = isDiff ? (isOld ? Danger : Success) : Border;

        Gfx.FillRR(g, box, 6, bg);
        Gfx.DrawRR(g, box, 6, border);

        Gfx.String(g, label, SmallBd, isDiff ? (isOld ? Danger : Success) : Primary, new Rectangle(x + 10, y + 6, w - 20, 18), StringAlignment.Near);
        Gfx.String(g, content, Small, TextPrimary, new Rectangle(x + 10, y + 26, w - 20, 36), StringAlignment.Near);

        y += 76;
    }
}

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Data;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Thẻ "Bảng Xếp Hạng Chi Tiết Đa Tiêu Chí" — bảng vẽ tay 9 cột với hàng hover,
/// chip Q1-Q4, chip biến động hạng, bộ ba tác vụ minh bạch (giải trình / hồ sơ /
/// PDF), ô lọc nhanh, sắp xếp theo điểm và phân trang tái dùng PaginationStripControl.
/// </summary>
public sealed class RankingTableBlock : EpuPanel
{
    // ----- Dữ liệu & trạng thái -----
    private IReadOnlyList<RankingEntry> _view = Array.Empty<RankingEntry>();
    private McdaWeights _weights = McdaWeights.Council;
    private string _query = "";
    private bool _sortDesc = true;
    private int _page = 1;
    private int _pageSize = 10;
    private int _hoverRow = -1;
    private int _hoverIcon = -1;

    private List<RankingEntry> _pageRows = new();

    // ----- Cấu trúc cột: (tiêu đề, bề rộng cố định, co dãn) -----
    private const int RowH = 62;
    private const int HeadH = 40;
    private int[] _colX = Array.Empty<int>();
    private int[] _colW = Array.Empty<int>();

    // ----- Controls -----
    private readonly TextBox _search = new()
    {
        BorderStyle = BorderStyle.None,
        Font = new Font("Segoe UI", 12f, FontStyle.Regular, GraphicsUnit.Pixel)
    };
    private readonly PaginationStripControl _pager = new();

    public event Action<RankingEntry>? BreakdownRequested;
    public event Action<RankingEntry>? ProfileRequested;
    public event Action<RankingEntry>? ExportRowRequested;
    public event Action? LayoutInvalidated;   // báo parent tính lại chiều cao (đổi số dòng/trang)
    public event Action<string>? Hint;

    public int CurrentPageSize => _pageSize;

    public RankingTableBlock()
    {
        BackColor = Card;
        DoubleBuffered = true;

        _search.BackColor = Card;
        _search.ForeColor = TextPrimary;
        _search.TextChanged += (_, _) => { _query = _search.Text.Trim(); _page = 1; Invalidate(); };
        Controls.Add(_search);

        _pager.Dock = DockStyle.None;
        _pager.ConfigurePageSizes(new[] { 10, 20, 50 }, 10);
        _pager.PageChanged += (_, p) => { _page = Math.Max(1, p); Invalidate(); };
        _pager.PageSizeChanged += (_, ps) => { _pageSize = ps; _page = 1; Invalidate(); LayoutInvalidated?.Invoke(); };
        Controls.Add(_pager);
    }

    // ------------------------------------------------------------------
    // Nạp dữ liệu — gọi lại mỗi khi trọng số/bộ lọc thay đổi
    // ------------------------------------------------------------------
    public void SetData(IReadOnlyList<RankingEntry> entries, McdaWeights weights)
    {
        _weights = weights;
        _view = entries;
        _pager.UpdateState(_page, TotalPages, Filtered().Count(), _pageSize);
        Invalidate();
    }

    private IEnumerable<RankingEntry> Filtered()
    {
        IEnumerable<RankingEntry> q = _view;
        if (_query.Length > 0)
        {
            q = q.Where(e => e.Name.Contains(_query, StringComparison.OrdinalIgnoreCase)
                          || e.EmployeeId.Contains(_query, StringComparison.OrdinalIgnoreCase)
                          || e.Department.Contains(_query, StringComparison.OrdinalIgnoreCase));
        }
        return _sortDesc ? q.OrderByDescending(e => e.SandboxScore) : q.OrderBy(e => e.SandboxScore);
    }

    private int TotalPages => Math.Max(1, (Filtered().Count() + _pageSize - 1) / _pageSize);

    // ------------------------------------------------------------------
    // Bố cục
    // ------------------------------------------------------------------
    public int NeededHeight(int width)
    {
        int rows = Math.Min(_pageSize, Math.Max(1, Filtered().Count()));
        return 56 + HeadH + rows * RowH + 8 + 54 + 44;
    }

    public void Reflow(int width)
    {
        // Bảng: HẠNG | NHÀ KHOA HỌC | ĐIỂM | S_QUANT | S_QUAL | S_CIT | S_ROLE | S_REC | TÁC VỤ
        int[] min = { 86, 250, 96, 96, 220, 96, 96, 96, 118 };
        int total = width - 2;
        int flexExtra = Math.Max(0, total - min.Sum());
        _colW = new[] { min[0], min[1] + flexExtra * 35 / 100, min[2], min[3], min[4] + flexExtra * 45 / 100,
                        min[5], min[6], min[7], min[8] + flexExtra * 20 / 100 };
        _colX = new int[9];
        int x = 0;
        for (int i = 0; i < 9; i++) { _colX[i] = x; x += _colW[i]; }

        // Ô tìm kiếm trong header phải
        int searchW = Math.Min(320, width / 3);
        _search.SetBounds(width - searchW - 34, 18, searchW, 20);
        _pager.SetBounds(0, Height - 96, width, 44);
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Reflow(Width);
    }

    // ------------------------------------------------------------------
    // Vẽ
    // ------------------------------------------------------------------
    private string ColTitle(int i) => i switch
    {
        0 => "HẠNG",
        1 => "NHÀ KHOA HỌC & ĐƠN VỊ",
        2 => "ĐIỂM MCDA",
        3 => $"S_QUANT ({Math.Round(_weights.Quant * 100)}%)",
        4 => "S_QUAL (SCOPUS Q1-Q4)",
        5 => $"S_CIT ({Math.Round(_weights.Cit * 100)}%)",
        6 => $"S_ROLE ({Math.Round(_weights.Role * 100)}%)",
        7 => $"S_REC ({Math.Round(_weights.Rec * 100)}%)",
        _ => "MINH BẠCH & TÁC VỤ"
    };

    private Rectangle RowRect(int i) => new(0, 56 + HeadH + i * RowH, Width, RowH);

    private Rectangle IconRect(int row, int icon) =>
        new(_colX[8] + 10 + icon * 34, RowRect(row).Y + RowH / 2 - 14, 28, 28);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        if (_colW.Length == 0) return;

        DrawHeader(g);

        var rows = Filtered().Skip((_page - 1) * _pageSize).Take(_pageSize).ToList();
        _pageRows = rows;

        // Ô tìm kiếm: khung + icon + cue text
        var sr = new Rectangle(_search.Left - 34, _search.Top - 9, _search.Width + 44, 38);
        Gfx.FillRR(g, sr, 8, Card);
        Gfx.DrawRR(g, sr, 8, Border);
        Icons.Draw(g, IconId.Search, sr.X + 10, sr.Y + 11, 16, TextMuted);
        if (_query.Length == 0 && !_search.Focused)
            Gfx.String(g, "Lọc theo tên, MS giảng viên, bộ môn...", Small, TextMuted,
                new Rectangle(sr.X + 32, sr.Y, sr.Width - 40, sr.Height), StringAlignment.Near, StringAlignment.Center);
        Gfx.String(g, $"Trang {_page} / {TotalPages}", MicroBold, Secondary,
            new Rectangle(_colX[0] + 2, 20, 200, 18), StringAlignment.Near);

        Gfx.String(g, "Bảng Xếp Hạng Chi Tiết Đa Tiêu Chí", BodyBd, Primary,
            new Rectangle(_colX[0] + 2, 14, Width - 500, 22), StringAlignment.Near);

        for (int i = 0; i < rows.Count; i++)
            DrawRow(g, i, rows[i]);

        DrawFooter(g, rows.Count);
    }

    private void DrawHeader(Graphics g)
    {
        // Hàng tiêu đề cột nền xám nhạt
        var head = new Rectangle(0, 56, Width, HeadH);
        using (var b = new SolidBrush(SurfaceLow)) g.FillRectangle(b, head);

        for (int i = 0; i < 9; i++)
        {
            var box = new Rectangle(_colX[i] + 12, 56, _colW[i] - 16, HeadH);
            if (i == 2)
            {
                // Cột điểm: tiêu đề bấm được để sắp xếp + mũi tên hướng
                var t = ColTitle(2);
                var tw = Gfx.Measure(g, t, MicroBold);
                Gfx.String(g, t, MicroBold, TextSecond, new Rectangle(box.X, box.Y, box.Width, HeadH), StringAlignment.Near, StringAlignment.Center);
                Icons.Draw(g, IconId.ChevronDown, box.X + (int)tw.Width + 6, box.Y + HeadH / 2 - 6,
                    12, _sortDesc ? Primary : TextMuted);
                if (!_sortDesc)
                {
                    using var p = new Pen(Primary, 1.6f);
                    g.DrawLine(p, box.X + (int)tw.Width + 6, box.Y + HeadH / 2 + 9, box.X + (int)tw.Width + 17, box.Y + HeadH / 2 + 9);
                }
            }
            else
            {
                Gfx.String(g, ColTitle(i), MicroBold, TextSecond, box, StringAlignment.Near, StringAlignment.Center);
            }
        }
        using var line = new Pen(Border);
        g.DrawLine(line, 0, 56 + HeadH, Width, 56 + HeadH);
    }

    private void DrawRow(Graphics g, int idx, RankingEntry e)
    {
        var rr = RowRect(idx);

        // Nền hàng + hover
        if (idx % 2 == 1)
            using (var b = new SolidBrush(WithAlpha(SurfaceAlt, 120))) g.FillRectangle(b, rr);
        if (idx == _hoverRow)
            using (var b = new SolidBrush(WithAlpha(InfoTint, 130))) g.FillRectangle(b, rr);
        using (var p = new Pen(WithAlpha(Border, 200)))
            g.DrawLine(p, 0, rr.Bottom - 1, Width, rr.Bottom - 1);

        // Cột 0: huy hiệu / số thứ tự + chip biến động hạng
        int cx = _colX[0] + 12;
        int cy = rr.Y + 12;
        if (e.SandboxRank <= 3)
            PodiumBlock.DrawMedal(g, cx, cy, 24, e.SandboxRank switch { 1 => Gold, 2 => FromHex("#9CA3AF"), _ => FromHex("#C47F3E") }, e.SandboxRank);
        else
        {
            Gfx.String(g, e.SandboxRank.ToString("00"), SmallBd, TextSecond, new Rectangle(cx - 2, cy + 1, 26, 22), StringAlignment.Near);
        }
        int delta = McdaEngine.RankDelta(e);
        if (delta != 0)
        {
            string dTxt = delta < 0 ? $"▲{Math.Abs(delta)}" : $"▼{delta}";
            using var df = new Font("Segoe UI", 9f, FontStyle.Bold, GraphicsUnit.Pixel);
            Gfx.String(g, dTxt, df, delta < 0 ? Success : Error, new Rectangle(cx + 26, cy + 4, 34, 16), StringAlignment.Near);
        }
        else
        {
            Gfx.String(g, "—", Micro, TextMuted, new Rectangle(cx + 26, cy + 4, 20, 16), StringAlignment.Near);
        }

        // Cột 1: avatar initials + tên + badge Top 1 + MSCB • đơn vị
        int ax = _colX[1] + 12;
        var av = new Rectangle(ax, rr.Y + 14, 34, 34);
        using (var ab = new SolidBrush(Blend(PrimaryCont, Primary, 0.4f))) g.FillEllipse(ab, av);
        Gfx.String(g, e.Initials, MicroBold, Color.White, av, StringAlignment.Center, StringAlignment.Center);

        int tx = ax + 44;
        var nameW = Gfx.Measure(g, e.Name, SmallBd);
        Gfx.String(g, e.Name, SmallBd, TextPrimary, new Rectangle(tx, rr.Y + 11, (int)nameW.Width + 8, 18), StringAlignment.Near);
        if (e.SandboxRank == 1)
        {
            var chip = new Rectangle(tx + (int)nameW.Width + 8, rr.Y + 10, 44, 18);
            Gfx.FillRR(g, chip, 4, GoldTint);
            Gfx.String(g, "Top 1", MicroBold, FromHex("#8A6200"), chip, StringAlignment.Center);
        }
        Gfx.String(g, $"MSCB: {e.EmployeeId}", Micro, TextMuted, new Rectangle(tx, rr.Y + 30, 150, 13), StringAlignment.Near);
        Gfx.String(g, "•", Micro, TextMuted, new Rectangle(tx + 146, rr.Y + 30, 10, 13), StringAlignment.Near);
        Gfx.String(g, e.Department, Micro, TextSecond, new Rectangle(tx + 156, rr.Y + 30, _colW[1] - 180, 13), StringAlignment.Near);

        // Cột 2: điểm + biến động điểm so kỳ trước
        var items = e.WeightedItems(_weights.Normalized);
        Gfx.String(g, e.SandboxScore.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), BodyBd, Primary,
            new Rectangle(_colX[2] + 12, rr.Y + 12, _colW[2] - 16, 18), StringAlignment.Near);
        string trend = e.ScoreTrend == 0 ? "0.00" : $"{(e.ScoreTrend > 0 ? "+" : "")}{e.ScoreTrend:0.00}";
        Color trendColor = e.ScoreTrend > 0 ? Success : e.ScoreTrend < 0 ? Error : TextMuted;
        Gfx.String(g, trend, Micro, trendColor, new Rectangle(_colX[2] + 12, rr.Y + 32, _colW[2] - 16, 14), StringAlignment.Near);

        // Cột 3: S_quant điểm quy đổi + số bài
        DrawCell(g, 3, rr, items.Quant, $"{e.ScopusCount} bài");

        // Cột 4: chip Q1..Q4 xếp 2 hàng + tổng điểm chất lượng
        int qx = _colX[4] + 12;
        var chips = new[] { ("Q1", e.Q1Count, BadgeQ1), ("Q2", e.Q2Count, BadgeQ2), ("Q3", e.Q3Count, BadgeQ3), ("Q4", e.Q4Count, BadgeQ4) };
        for (int row = 0; row < 2; row++)
        {
            int chX = qx;
            for (int ci = row * 2; ci < row * 2 + 2; ci++)
            {
                var (label, count, color) = chips[ci];
                string txt = $"{label} {count}";
                int w = 34 + (count >= 10 ? 6 : 0);
                var cr = new Rectangle(chX, rr.Y + 12 + row * 21, w, 17);
                Gfx.FillRR(g, cr, 3, color);
                Gfx.String(g, txt, MicroBold, Color.White, cr, StringAlignment.Center);
                chX += w + 6;
            }
        }
        Gfx.String(g, $"{items.Qual:0.00} điểm chất lượng", Micro, TextMuted, new Rectangle(_colX[4] + _colW[4] - 118, rr.Y + 14, 106, 13), StringAlignment.Far);

        // Cột 5-7: S_cit / S_role / S_rec
        DrawCell(g, 5, rr, items.Cit, $"{e.Citations} trích dẫn");
        DrawCell(g, 6, rr, items.Role, $"{e.FirstAuthorPercent}% Tác giả 1");
        DrawCell(g, 7, rr, items.Rec, $"{e.RecentCount} bài 2025-26");

        // Cột 8: 3 icon tác vụ
        var icons = new[] { IconId.Chart, IconId.Person, IconId.FilePdf };
        for (int k = 0; k < 3; k++)
        {
            var ir = IconRect(idx, k);
            if (idx == _hoverRow && k == _hoverIcon)
            {
                Gfx.FillRR(g, ir, 6, WithAlpha(Info, 30));
            }
            Icons.Draw(g, icons[k], ir.X + 6, ir.Y + 6, 16, k == _hoverIcon && idx == _hoverRow ? Info : TextMuted);
        }
    }

    private void DrawCell(Graphics g, int col, Rectangle rr, double value, string sub)
    {
        Gfx.String(g, value.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), SmallBd, TextPrimary,
            new Rectangle(_colX[col] + 12, rr.Y + 12, _colW[col] - 16, 16), StringAlignment.Near);
        Gfx.String(g, sub, Micro, TextMuted,
            new Rectangle(_colX[col] + 12, rr.Y + 32, _colW[col] - 16, 13), StringAlignment.Near);
    }

    private void DrawFooter(Graphics g, int shown)
    {
        // Dòng pháp quy QĐ 412 (phần “Hiển thị x - y…” do PaginationStripControl đảm nhiệm)
        int ly = Height - 34;
        using (var b = new SolidBrush(SurfaceLow)) g.FillRectangle(b, new Rectangle(0, ly - 4, Width, 38));
        Icons.Draw(g, IconId.FactCheck, 14, ly + 2, 16, Warning);
        Gfx.String(g, "Thuật toán đánh giá & ma trận xếp hạng MCDA được ban hành chính thức theo Quyết định số 412/QĐ-ĐHĐL của Hiệu trưởng Trường Đại học Điện Lực.",
            Micro, TextSecond, new Rectangle(38, ly, Width - 320, 18), StringAlignment.Near, StringAlignment.Center);
        Gfx.String(g, "Xem văn bản pháp quy  ↗", MicroBold, Info, new Rectangle(Width - 260, ly, 246, 18), StringAlignment.Far, StringAlignment.Center);
    }

    // ------------------------------------------------------------------
    // Tương tác chuột
    // ------------------------------------------------------------------
    private int RowAt(Point p)
    {
        if (_colW.Length == 0 || p.X > Width) return -1;
        int y = p.Y - 56 - HeadH;
        int idx = y / RowH;
        return idx >= 0 && idx < _pageRows.Count && p.Y >= 56 + HeadH ? idx : -1;
    }

    private int IconAt(Point p)
    {
        int row = RowAt(p);
        if (row < 0) return -1;
        for (int k = 0; k < 3; k++)
            if (IconRect(row, k).Contains(p)) return k;
        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int row = RowAt(e.Location);
        int icon = IconAt(e.Location);
        if (row != _hoverRow || icon != _hoverIcon)
        {
            _hoverRow = row; _hoverIcon = icon;
            Cursor = icon >= 0 ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
        if (row >= 0 && row < _pageRows.Count && icon < 0)
            Hint?.Invoke($"{_pageRows[row].Name} — {_pageRows[row].Department} • Điểm MCDA {_pageRows[row].SandboxScore:0.00} (Hạng {_pageRows[row].SandboxRank})");
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverRow = -1; _hoverIcon = -1; Cursor = Cursors.Default; Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);

        // Bấm tiêu đề "ĐIỂM MCDA" → đảo hướng sắp xếp
        if (e.Y >= 56 && e.Y < 56 + HeadH && _colW.Length > 0 &&
            e.X >= _colX[2] && e.X < _colX[2] + _colW[2])
        {
            _sortDesc = !_sortDesc;
            Invalidate();
            Hint?.Invoke($"Sắp xếp theo Điểm MCDA {(_sortDesc ? "giảm dần" : "tăng dần")}");
            return;
        }

        int row = RowAt(e.Location);
        if (row < 0 || row >= _pageRows.Count) return;
        var entry = _pageRows[row];
        int icon = IconAt(e.Location);
        switch (icon)
        {
            case 0:
                BreakdownRequested?.Invoke(entry);
                Hint?.Invoke($"Mở Bảng giải trình điểm MCDA — {entry.Name}");
                break;
            case 1:
                ProfileRequested?.Invoke(entry);
                Hint?.Invoke($"Hồ sơ nhà khoa học: {entry.Name} • {entry.EmployeeId} — FR-USER-03");
                break;
            case 2:
                ExportRowRequested?.Invoke(entry);
                Hint?.Invoke($"Xuất Phiếu điểm PDF & Ký số — {entry.Name} (FR-REPORT-02)");
                break;
        }
    }
}

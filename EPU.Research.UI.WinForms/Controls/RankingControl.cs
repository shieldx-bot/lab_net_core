using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Windows.Forms;
using EPU.Research.Application.DTOs;
using EPU.Research.Application.Services;
using EPU.Research.Domain.Enums;
using EPU.Research.UI.WinForms.Data;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Bảng xếp hạng MCDA theo mẫu screen_06: tiêu đề + nút hành động, thanh lọc,
/// "Live Sensitivity Sandbox" (5 thanh trọng số trên nền navy, tự chuẩn hóa 100%),
/// 3 thẻ Top 3, bảng chi tiết đa tiêu chí có phân trang. Bấm một dòng/thẻ để xem phân rã điểm.
/// Có CSDL → IRankingService; không → dữ liệu demo.
/// </summary>
public class RankingControl : UserControl, INavigatable
{
    public static readonly string[] CriteriaNames = { "Số lượng", "Chất lượng", "Trích dẫn", "Vai trò", "Gần đây" };
    internal static readonly string[] CriteriaCodes = { "S_QUANT", "S_QUAL", "S_CIT", "S_ROLE", "S_REC" };
    internal static readonly Color[] CriteriaColors = { Primary, Secondary, Info, Success, Warning };
    private static readonly int[] DefaultWeights = { 20, 35, 15, 20, 10 };
    internal static readonly Font Mono = new("Consolas", 12f, FontStyle.Bold, GraphicsUnit.Pixel);
    internal static readonly Font MonoSm = new("Consolas", 10.5f, FontStyle.Regular, GraphicsUnit.Pixel);

    private readonly HeaderBar _header = new();
    private readonly FilterBar _filter = new();
    private readonly SandboxPanel _sandbox = new();
    private readonly PodiumPanel _podium = new();
    private readonly RankTable _table = new();
    private readonly NotePanel _note = new();

    private IReadOnlyList<RankingRowDto> _source = Array.Empty<RankingRowDto>();
    private List<RankView> _view = new();
    private bool _loaded;

    internal sealed record RankView(RankingRowDto Row, decimal Score, int Rank, int BaseRank, decimal BaseScore);

    public RankingControl()
    {
        Dock = DockStyle.Fill;
        BackColor = Surface;
        Font = Body;
        AutoScroll = true;
        DoubleBuffered = true;

        Controls.AddRange(new Control[] { _header, _filter, _sandbox, _podium, _table, _note });

        _header.SandboxToggled += on => { _sandbox.Visible = on; Relayout(); };
        _header.FormulaClicked += ShowFormula;
        _header.ExportClicked += ExportCsv;
        _filter.Changed += Recompute;
        _filter.YearChanged += async () => await LoadAsync();
        _sandbox.WeightsChanged += Recompute;
        _sandbox.SaveClicked += () => MessageBox.Show(this,
            "Đã lưu kịch bản trọng số:\n" + string.Join("\n", CriteriaNames.Select((n, i) => $"• {n}: {Weights[i]:P0}")),
            "Lưu kịch bản", MessageBoxButtons.OK, MessageBoxIcon.Information);
        _podium.CardClicked += v => ShowDetail(v.Row);
        _table.RowActivated += v => ShowDetail(v.Row);

        Resize += (_, __) => Relayout();
        Relayout();
    }

    private bool _inLayout;

    private void Relayout()
    {
        if (_inLayout) return;
        _inLayout = true;
        try
        {
            const int pad = 24, gap = 14;
            // Chừa sẵn chỗ thanh cuộn dọc để bề rộng không đổi khi thanh cuộn hiện/ẩn (tránh vòng lặp layout)
            int w = Math.Max(900, Width - SystemInformation.VerticalScrollBarWidth - 2 * pad);
            int y = 12 + AutoScrollPosition.Y;
            foreach (Control c in new Control[] { _header, _filter, _sandbox, _podium, _table, _note })
            {
                if (!c.Visible) continue;
                c.SetBounds(pad, y, w, c.Height);
                y += c.Height + gap;
            }
            AutoScrollMinSize = new Size(0, y - AutoScrollPosition.Y + 8);
        }
        finally { _inLayout = false; }
    }

    /// <summary>Trọng số đã chuẩn hóa (tổng = 1). Tất cả bằng 0 → chia đều.</summary>
    public decimal[] Weights => _sandbox.NormalizedWeights;

    public static decimal Score(RankingRowDto r, decimal[] w) =>
        Math.Round(w[0] * r.ScoreQuantity + w[1] * r.ScoreQuality + w[2] * r.ScoreCitation + w[3] * r.ScoreRole + w[4] * r.ScoreRecency, 2);

    private static readonly decimal[] BaseWeights = DefaultWeights.Select(x => x / 100m).ToArray();

    private async Task LoadAsync()
    {
        var service = AppSession.GetService<IRankingService>();
        try
        {
            _source = service is null
                ? DemoPagesData.Ranking()
                : await service.GetRankingAsync(AppSession.CurrentUser?.UserId, new RankingFilterDto());
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Không tải được bảng xếp hạng: " + ex.Message, "EPU Research Hub", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _source = DemoPagesData.Ranking();
        }
        _loaded = true;
        Recompute();
    }

    private void Recompute()
    {
        var w = Weights;
        var filtered = _source
            .Where(r => _filter.Department is null || r.DepartmentName == _filter.Department)
            .Where(r => _filter.Role switch { 1 => r.Role == UserRole.Lecturer, 2 => r.Role == UserRole.Student, _ => true })
            .ToList();

        var baseRank = filtered.OrderByDescending(r => Score(r, BaseWeights)).Select((r, i) => (r.UserId, i + 1))
            .ToDictionary(x => x.UserId, x => x.Item2);
        _view = filtered.Select(r => (r, s: Score(r, w)))
            .OrderByDescending(x => x.s)
            .Select((x, i) => new RankView(x.r, x.s, i + 1, baseRank[x.r.UserId], Score(x.r, BaseWeights)))
            .ToList();

        _filter.SetSummary(_view.Count);
        _sandbox.SetForecast(_view);
        _podium.SetTop(_view.Take(3).ToList(), w);
        _table.SetData(_view, w);
    }

    private async void ShowDetail(RankingRowDto row)
    {
        ScoreDetailDto detail;
        var service = AppSession.GetService<IRankingService>();
        try
        {
            detail = service is not null && AppSession.CurrentUser is { } u
                ? await service.GetScoreDetailAsync(u.UserId, row.UserId)
                : DemoPagesData.Detail(row);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Không tải được chi tiết điểm: " + ex.Message, "EPU Research Hub", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        using var dlg = new ScoreBreakdownDialog(detail, Weights);
        dlg.ShowDialog(FindForm());
    }

    private void ShowFormula()
    {
        var w = Weights;
        MessageBox.Show(this,
            "Điểm MCDA = Σ (wᵢ × Sᵢ), mỗi Sᵢ chuẩn hóa thang 0–100.\n\n" +
            string.Join("\n", CriteriaNames.Select((n, i) => $"{(char)('A' + i)}. {n} ({CriteriaCodes[i]}): w = {w[i]:0.00}")) +
            "\n\nTrọng số chuẩn của Hội đồng: 20% / 35% / 15% / 20% / 10%.",
            "Công thức & Trọng số chuẩn", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void ExportCsv()
    {
        using var dlg = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = $"xep-hang-mcda-{DateTime.Now:yyyyMMdd}.csv" };
        if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;
        try
        {
            var sb = new StringBuilder("Hạng,Họ tên,Đơn vị,Điểm MCDA," + string.Join(",", CriteriaCodes) + "\n");
            foreach (var v in _view)
                sb.AppendLine($"{v.Rank},\"{v.Row.FullName}\",\"{v.Row.DepartmentName}\",{v.Score:0.00}," +
                              $"{v.Row.ScoreQuantity:0.0},{v.Row.ScoreQuality:0.0},{v.Row.ScoreCitation:0.0},{v.Row.ScoreRole:0.0},{v.Row.ScoreRecency:0.0}");
            File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
            MessageBox.Show(this, "Đã xuất bảng xếp hạng:\n" + dlg.FileName, "EPU Research Hub", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Xuất thất bại: " + ex.Message, "EPU Research Hub", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public void OnNavigatedFrom() { }

    public void OnNavigatedTo(object? parameter = null)
    {
        if (!_loaded) _ = LoadAsync();
    }

    // ======================= Số liệu suy ra cho hiển thị (demo) =======================
    internal static class Stats
    {
        public static int Pubs(RankingRowDto r) => Math.Max(1, (int)(r.ScoreQuantity / 5));
        public static int[] Quartiles(RankingRowDto r)
        {
            int n = Pubs(r);
            int q1 = (int)Math.Round(n * (double)r.ScoreQuality / 220);
            int q2 = (int)Math.Round(n * 0.3);
            int q3 = Math.Max(0, (int)Math.Round(n * 0.18));
            int q4 = Math.Max(0, n - q1 - q2 - q3);
            return new[] { q1, q2, q3, q4 };
        }
        public static int Citations(RankingRowDto r) => (int)(r.ScoreCitation * r.ScoreCitation / 18);
        public static int HIndex(RankingRowDto r) => Math.Max(1, (int)(r.ScoreCitation / 7));
        public static int Recent(RankingRowDto r) => Math.Max(0, (int)(r.ScoreRecency / 13));
        public static string Code(RankingRowDto r) =>
            (r.Role == UserRole.Student ? "SV-" : "EPU-") + (1000 + Math.Abs(r.UserId.GetHashCode()) % 900);
        public static string Initials(string name)
        {
            var parts = name.Replace("(SV)", "").Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Where(p => !p.EndsWith('.') && !p.Contains('.')).ToArray();
            if (parts.Length == 0) return "?";
            return parts.Length == 1 ? parts[0][..1] : $"{parts[^2][0]}{parts[^1][0]}".ToUpper();
        }
    }

    internal static void DrawMedal(Graphics g, Rectangle r, int rank)
    {
        var c = rank switch { 1 => Gold, 2 => FromHex("#94A3B8"), _ => FromHex("#C2410C") };
        using (var ribbon = new SolidBrush(WithAlpha(Info, 160)))
        {
            g.FillPolygon(ribbon, new[] { new Point(r.X + 2, r.Y), new Point(r.X + r.Width / 2, r.Y + r.Height / 2), new Point(r.X + r.Width / 2 - 3, r.Y) });
            g.FillPolygon(ribbon, new[] { new Point(r.Right - 2, r.Y), new Point(r.X + r.Width / 2, r.Y + r.Height / 2), new Point(r.X + r.Width / 2 + 3, r.Y) });
        }
        var circle = new Rectangle(r.X + 2, r.Y + r.Height / 3, r.Width - 4, r.Width - 4);
        using (var b = new SolidBrush(c)) g.FillEllipse(b, circle);
        Gfx.String(g, rank.ToString(), MicroBold, Color.White, circle, StringAlignment.Center);
    }

    // ============================== 1. Tiêu đề trang ==============================
    private sealed class HeaderBar : EpuPanel
    {
        public event Action<bool>? SandboxToggled;
        public event Action? FormulaClicked, ExportClicked;
        private readonly FlatButton _sandbox, _formula, _export;
        private bool _sandboxOn = true;

        public HeaderBar()
        {
            Height = 66;
            _sandbox = new FlatButton { Text = "Mô phỏng độ nhạy MCDA   BẬT", Icon = IconId.Bolt, Fill = Secondary, HoverFill = SecondaryHover, TextColor = Color.White, TextFont = SmallBd, Size = new Size(236, 36) };
            _formula = new FlatButton { Text = "Công thức & Trọng số chuẩn", Icon = IconId.Grid, Fill = Card, TextColor = TextPrimary, BorderColor = BorderStrong, TextFont = SmallBd, Size = new Size(214, 36) };
            _export = new FlatButton { Text = "Xuất Báo cáo (CSV)", Icon = IconId.Download, Fill = Primary, HoverFill = PrimaryCont, TextColor = Color.White, TextFont = SmallBd, Size = new Size(176, 36) };
            _sandbox.Clicked += (_, __) =>
            {
                _sandboxOn = !_sandboxOn;
                _sandbox.Text = "Mô phỏng độ nhạy MCDA   " + (_sandboxOn ? "BẬT" : "TẮT");
                _sandbox.Fill = _sandboxOn ? Secondary : BadgeQ4;
                _sandbox.Invalidate();
                SandboxToggled?.Invoke(_sandboxOn);
            };
            _formula.Clicked += (_, __) => FormulaClicked?.Invoke();
            _export.Clicked += (_, __) => ExportClicked?.Invoke();
            Controls.AddRange(new Control[] { _sandbox, _formula, _export });
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_export is null) return;
            int x = Width;
            foreach (var b in new[] { _export, _formula, _sandbox }) { x -= b.Width; b.Location = new Point(x, 18); x -= 10; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            Gfx.String(g, "EPU Hub  ›  Đánh giá học thuật  ›", Caption, TextMuted, new Rectangle(0, 0, 220, 16));
            Gfx.String(g, "Bảng xếp hạng đóng góp học thuật (MCDA)", CaptionBd, TextPrimary, new Rectangle(176, 0, 320, 16));
            const string title = "Bảng Xếp Hạng Năng Lực Nghiên Cứu & Đóng Góp Học Thuật (MCDA)";
            int avail = _sandbox.Left - 190;
            var tf = Gfx.Measure(g, title, H2).Width + 4 <= avail ? H2 : Title;
            int tw = Math.Min(avail, (int)Gfx.Measure(g, title, tf).Width + 4);
            Gfx.String(g, title, tf, Primary, new Rectangle(0, 22, tw, 34));
            var pill = new Rectangle(tw + 10, 30, 168, 20);
            Gfx.FillRR(g, pill, 10, InfoTint);
            using (var dot = new SolidBrush(Secondary)) g.FillEllipse(dot, pill.X + 9, pill.Y + 7, 6, 6);
            Gfx.String(g, "Chu kỳ đánh giá 2025 - 2026", MicroBold, Info, new Rectangle(pill.X + 20, pill.Y, pill.Width - 22, pill.Height));
        }
    }

    // ============================== 2. Thanh bộ lọc ==============================
    private sealed class FilterBar : CardPanel
    {
        public event Action? Changed, YearChanged;
        private readonly ComboBox _year = PageKit.Combo(170, "2025 - 2026 (Hiện tại)", "2024 - 2025", "2023 - 2024");
        private readonly ComboBox _dept = PageKit.Combo(250, "Toàn trường (Tất cả Khoa/Viện)");
        private readonly string[] _segs = { "Tất cả", "Giảng viên", "NCS & Sinh viên" };
        private readonly Rectangle[] _segRects = new Rectangle[3];
        private int _count;
        public int Role { get; private set; }
        public string? Department => _dept.SelectedIndex > 0 ? _dept.SelectedItem as string : null;

        public FilterBar()
        {
            Height = 58;
            Padding = new Padding(0);
            _dept.Items.AddRange(DemoPagesData.Departments);
            _year.Location = new Point(84, 15);
            _dept.Location = new Point(338, 15);
            _year.SelectedIndexChanged += (_, __) => YearChanged?.Invoke();
            _dept.SelectedIndexChanged += (_, __) => Changed?.Invoke();
            Controls.Add(_year);
            Controls.Add(_dept);
            Cursor = Cursors.Default;
        }

        public void SetSummary(int count) { _count = count; Invalidate(); }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            for (int i = 0; i < 3; i++)
                if (_segRects[i].Contains(e.Location) && Role != i) { Role = i; Invalidate(); Changed?.Invoke(); }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Cursor = _segRects.Any(r => r.Contains(e.Location)) ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            Gfx.String(g, "Năm học:", SmallBd, TextSecond, new Rectangle(16, 15, 66, 24));
            Gfx.String(g, "Đơn vị:", SmallBd, TextSecond, new Rectangle(276, 15, 60, 24));

            int sx = 608, sy = 13;
            var box = new Rectangle(sx, sy, 3 * 112 + 8, 30);
            Gfx.FillRR(g, box, 6, SurfaceLow);
            for (int i = 0; i < 3; i++)
            {
                _segRects[i] = new Rectangle(sx + 4 + i * 112, sy + 3, 108, 24);
                if (i == Role) { Gfx.FillRR(g, _segRects[i], 5, Card); Gfx.DrawRR(g, _segRects[i], 5, Border); }
                Gfx.String(g, _segs[i], i == Role ? SmallBd : Small, i == Role ? Primary : TextSecond, _segRects[i], StringAlignment.Center);
            }
            string info = $"{_count} Nhà khoa học   |   Cập nhật: {DateTime.Now:dd/MM/yyyy HH:mm}";
            int iw = (int)Gfx.Measure(g, info, SmallBd).Width + 4;
            int ix = Math.Max(box.Right + 30, Width - 16 - iw);
            Icons.Draw(g, IconId.Group, ix - 22, 20, 16, Secondary);
            Gfx.String(g, info, SmallBd, TextPrimary, new Rectangle(ix, 15, Width - 16 - ix, 26));
        }
    }

    // ============================== 3. Sandbox trọng số ==============================
    private sealed class SandboxPanel : EpuPanel
    {
        public event Action? WeightsChanged, SaveClicked;
        private readonly WeightSlider[] _sliders = new WeightSlider[5];
        private readonly FlatButton _reset, _recalc, _save;
        private string _forecast = "";
        private static readonly string[][] Sub =
        {
            new[] { "Min: 0%", "Max: 60%" }, new[] { "Scopus Q1-Q4", "IF Factor" }, new[] { "H-index / WoS", "Ảnh hưởng" },
            new[] { "First / Corresp.", "Chủ trì" }, new[] { "2024 - 2026", "Độ trễ = 0" }
        };

        public SandboxPanel()
        {
            Height = 206;
            BackColor = Primary;
            for (int i = 0; i < 5; i++)
            {
                _sliders[i] = new WeightSlider($"{(char)('A' + i)} • {CriteriaNames[i].ToUpper()} ({CriteriaCodes[i]})", Sub[i][0], Sub[i][1], DefaultWeights[i]);
                _sliders[i].ValueChanged += () => { foreach (var s in _sliders) s.Normalized = NormalizedWeights[Array.IndexOf(_sliders, s)]; Invalidate(); WeightsChanged?.Invoke(); };
                Controls.Add(_sliders[i]);
            }
            _reset = new FlatButton { Text = "Mặc định Hội đồng", Icon = IconId.Sync, Fill = PrimaryCont, HoverFill = PrimaryLine, TextColor = Color.White, TextFont = CaptionBd, Size = new Size(146, 28) };
            _recalc = new FlatButton { Text = "Tái tính toán BXH", Icon = IconId.ArrowRight, Fill = Secondary, HoverFill = SecondaryHover, TextColor = Color.White, TextFont = CaptionBd, Size = new Size(140, 28) };
            _save = new FlatButton { Text = "Lưu kịch bản", Icon = IconId.Doc, Fill = PrimaryCont, HoverFill = PrimaryLine, TextColor = Color.White, TextFont = CaptionBd, Size = new Size(118, 28) };
            _reset.Clicked += (_, __) => { for (int i = 0; i < 5; i++) _sliders[i].SetValue(DefaultWeights[i], false); _sliders[0].RaiseChanged(); };
            _recalc.Clicked += (_, __) => WeightsChanged?.Invoke();
            _save.Clicked += (_, __) => SaveClicked?.Invoke();
            Controls.AddRange(new Control[] { _reset, _recalc, _save });
            foreach (var s in _sliders) s.Normalized = NormalizedWeights[Array.IndexOf(_sliders, s)];
        }

        public decimal[] NormalizedWeights
        {
            get
            {
                decimal sum = _sliders.Sum(s => s?.Value ?? 0);
                return _sliders.Select(s => sum == 0 ? 0.2m : (s?.Value ?? 0) / sum).ToArray();
            }
        }

        public void SetForecast(List<RankView> view)
        {
            int up = view.Count(v => v.Rank < v.BaseRank);
            int top10 = view.Take(10).Count(v => v.Rank != v.BaseRank);
            _forecast = up == 0 && top10 == 0
                ? "Đang dùng bộ trọng số chuẩn của Hội đồng — thứ hạng ổn định."
                : $"Dự báo biến động mô phỏng: {up} nhà khoa học thăng hạng, {top10} vị trí trong Top 10 thay đổi so với trọng số chuẩn.";
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_save is null) return;
            int x = 12, w = (Width - 24 - 4 * 10) / 5;
            for (int i = 0; i < 5; i++) _sliders[i].SetBounds(x + i * (w + 10), 66, w, 76);
            _reset.Location = new Point(Width - _reset.Width - 14, 16);
            _save.Location = new Point(Width - _save.Width - 14, 158);
            _recalc.Location = new Point(_save.Left - _recalc.Width - 8, 158);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            var icon = new Rectangle(14, 14, 30, 30);
            Gfx.FillRR(g, icon, 6, Secondary);
            Icons.Draw(g, IconId.Tune, icon.X + 6, icon.Y + 6, 18, Color.White);
            Gfx.String(g, "Live Sensitivity Sandbox: Điều Chỉnh Trọng Số Đa Tiêu Chí MCDA", Title, Color.White, new Rectangle(54, 10, 560, 22));
            var f = new Rectangle(560, 13, 150, 18);
            Gfx.FillRR(g, f, 3, PrimaryCont);
            Gfx.String(g, "Formula: Σ (wᵢ · Sᵢ)", MonoSm, OnPrimaryCont, f, StringAlignment.Center);
            Gfx.String(g, "Kéo thanh trượt để khảo sát biến động thứ bậc xếp hạng thời gian thực theo mô hình TOPSIS - AHP chuẩn hóa.",
                Small, OnPrimaryCont, new Rectangle(54, 32, 800, 18));

            decimal sum = NormalizedWeights.Sum();
            var ok = new Rectangle(_reset.Left - 232, 17, 222, 26);
            Gfx.FillRR(g, ok, 13, Success);
            Gfx.String(g, $"✓ Tổng trọng số: {sum:P0} ({sum:0.00} - Hợp lệ)", CaptionBd, Color.White, ok, StringAlignment.Center);

            var fr = new Rectangle(12, 152, Width - 24, 40);
            Gfx.FillRR(g, fr, 6, PrimaryDeep);
            Icons.Draw(g, IconId.Chart, fr.X + 12, fr.Y + 12, 16, Secondary);
            Gfx.String(g, _forecast, SmallBd, Color.White, new Rectangle(fr.X + 36, fr.Y, _recalc.Left - fr.X - 44, fr.Height));
        }
    }

    /// <summary>Thanh trượt trọng số vẽ tay trên nền navy (kéo/bấm để đổi giá trị 0–60).</summary>
    private sealed class WeightSlider : Control
    {
        public event Action? ValueChanged;
        private readonly string _label, _left, _right;
        public int Value { get; private set; }
        public decimal Normalized { get; set; }
        private bool _drag;
        private const int Max = 60;

        public WeightSlider(string label, string left, string right, int value)
        {
            _label = label; _left = left; _right = right; Value = value;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
        }

        public void SetValue(int v, bool raise = true)
        {
            v = Math.Clamp(v, 0, Max);
            if (v == Value) return;
            Value = v; Invalidate();
            if (raise) ValueChanged?.Invoke();
        }

        public void RaiseChanged() => ValueChanged?.Invoke();

        private Rectangle Track => new(10, 40, Width - 20, 4);
        private void SetFromX(int x) => SetValue((int)Math.Round((x - Track.X) / (double)Track.Width * Max));

        protected override void OnMouseDown(MouseEventArgs e) { _drag = true; SetFromX(e.X); }
        protected override void OnMouseMove(MouseEventArgs e) { if (_drag) SetFromX(e.X); }
        protected override void OnMouseUp(MouseEventArgs e) => _drag = false;

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Primary);
            var bg = new Rectangle(0, 0, Width - 1, Height - 1);
            Gfx.FillRR(g, bg, 6, PrimaryCont);
            Gfx.String(g, _label, MicroBold, Color.White, new Rectangle(10, 8, Width - 64, 18));
            var pct = new Rectangle(Width - 50, 7, 40, 20);
            Gfx.FillRR(g, pct, 3, PrimaryDeep);
            Gfx.String(g, $"{Normalized * 100:0}%", Mono, Color.White, pct, StringAlignment.Center);

            var t = Track;
            Gfx.FillRR(g, t, 2, PrimaryLine);
            int kx = t.X + (int)(t.Width * Value / (double)Max);
            Gfx.FillRR(g, new Rectangle(t.X, t.Y, Math.Max(4, kx - t.X), 4), 2, Secondary);
            using (var b = new SolidBrush(Secondary)) g.FillEllipse(b, kx - 7, t.Y - 5, 14, 14);
            using (var p = new Pen(Color.White, 2)) g.DrawEllipse(p, kx - 7, t.Y - 5, 14, 14);

            Gfx.String(g, _left, MonoSm, OnPrimaryCont, new Rectangle(10, 54, Width / 2 - 10, 16));
            Gfx.String(g, _right, MonoSm, OnPrimaryCont, new Rectangle(Width / 2, 54, Width / 2 - 10, 16), StringAlignment.Far);
            if (Width >= 300)
                Gfx.String(g, $"Trọng số: {Normalized:0.00}", MonoSm, OnPrimaryCont, new Rectangle(0, 54, Width, 16), StringAlignment.Center);
        }
    }

    // ============================== 4. Thẻ Top 3 ==============================
    private sealed class PodiumPanel : EpuPanel
    {
        public event Action<RankView>? CardClicked;
        private List<RankView> _top = new();
        private decimal[] _w = BaseWeights;
        private readonly Rectangle[] _cards = new Rectangle[3];
        private static readonly string[] Titles = { "QUÁN QUÂN • HẠNG 1", "HẠNG 2 • Á QUÂN", "HẠNG 3 • QUÝ QUÂN" };

        public PodiumPanel() { Height = 262; Cursor = Cursors.Hand; }

        public void SetTop(List<RankView> top, decimal[] w) { _top = top; _w = w; Invalidate(); }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            for (int i = 0; i < _top.Count; i++) if (_cards[i].Contains(e.Location)) CardClicked?.Invoke(_top[i]);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            int w = (Width - 20) / 3;
            int[] slotRank = { 1, 0, 2 };
            for (int slot = 0; slot < 3; slot++)
            {
                int i = slotRank[slot];
                if (i >= _top.Count) continue;
                bool champ = i == 0;
                var r = new Rectangle(slot * (w + 10), champ ? 0 : 8, w - 1, Height - (champ ? 1 : 17));
                _cards[i] = r;
                DrawCard(g, r, _top[i], i, champ);
            }
        }

        private void DrawCard(Graphics g, Rectangle r, RankView v, int i, bool champ)
        {
            var accent = i switch { 0 => Gold, 1 => FromHex("#94A3B8"), _ => FromHex("#C2410C") };
            Gfx.FillRR(g, r, 8, champ ? FromHex("#FFFDF5") : Card);
            Gfx.DrawRR(g, r, 8, champ ? Gold : Border, champ ? 2f : 1f);
            Gfx.FillRR(g, new Rectangle(r.X, r.Y, r.Width, 4), 2, accent);

            DrawMedal(g, new Rectangle(r.X + 12, r.Y + 14, 22, 30), i + 1);
            Gfx.String(g, Titles[i], CaptionBd, i == 0 ? FromHex("#B45309") : TextSecond, new Rectangle(r.X + 42, r.Y + 12, 200, 16));
            int delta = v.BaseRank - v.Rank;
            string mv = delta > 0 ? $"▲ +{delta} bậc (Sandbox)" : delta < 0 ? $"▼ {delta} bậc (Sandbox)" : "— Giữ vững vị thế";
            Gfx.String(g, mv, CaptionBd, delta > 0 ? Success : delta < 0 ? Error : TextMuted, new Rectangle(r.X + 42, r.Y + 28, 220, 16));
            Gfx.String(g, v.Score.ToString("0.00"), champ ? StatNum : H2, Primary, new Rectangle(r.Right - 140, r.Y + 8, 128, champ ? 36 : 28), StringAlignment.Far);
            Gfx.String(g, "ĐIỂM MCDA", MicroBold, TextMuted, new Rectangle(r.Right - 140, r.Y + (champ ? 44 : 36), 128, 14), StringAlignment.Far);

            int ay = r.Y + 62;
            var av = new Rectangle(r.X + 12, ay, 52, 52);
            Gfx.FillRR(g, av, 8, InfoTint);
            Gfx.String(g, Stats.Initials(v.Row.FullName), Title, Info, av, StringAlignment.Center);
            Gfx.String(g, v.Row.FullName, Title, TextPrimary, new Rectangle(av.Right + 10, ay, r.Width - 90, 20));
            Gfx.String(g, v.Row.DepartmentName ?? "—", Small, TextSecond, new Rectangle(av.Right + 10, ay + 20, r.Width - 90, 16));
            Gfx.String(g, "MSCB: " + Stats.Code(v.Row), MonoSm, TextMuted, new Rectangle(av.Right + 10, ay + 36, r.Width - 90, 16));

            var sb = new Rectangle(r.X + 12, ay + 62, r.Width - 24, 48);
            Gfx.FillRR(g, sb, 6, champ ? FromHex("#FBF6E6") : SurfaceLow);
            var q = Stats.Quartiles(v.Row);
            var cells = new[] { ("Scopus", $"{Stats.Pubs(v.Row)} bài", TextPrimary), ("Q1 Scopus", $"{q[0]} bài", Secondary), ("H-Index", Stats.HIndex(v.Row).ToString(), Secondary) };
            int cw = sb.Width / 3;
            for (int k = 0; k < 3; k++)
            {
                Gfx.String(g, cells[k].Item1, Caption, TextSecond, new Rectangle(sb.X + k * cw, sb.Y + 4, cw, 18), StringAlignment.Center);
                Gfx.String(g, cells[k].Item2, BodyBd, cells[k].Item3, new Rectangle(sb.X + k * cw, sb.Y + 22, cw, 20), StringAlignment.Center);
            }

            int by = r.Bottom - 18;
            Gfx.String(g, "Phân rã tiêu chí: Quant / Qual / Cit / Role / Rec", Caption, TextSecond, new Rectangle(r.X + 12, by - 18, r.Width - 100, 16));
            Gfx.String(g, $"{v.Score:0.0} / 100", MonoSm, champ ? FromHex("#B45309") : TextPrimary, new Rectangle(r.Right - 100, by - 18, 88, 16), StringAlignment.Far);
            var bar = new Rectangle(r.X + 12, by, r.Width - 24, 6);
            Gfx.FillRR(g, bar, 3, SurfaceAlt);
            decimal[] parts = { _w[0] * v.Row.ScoreQuantity, _w[1] * v.Row.ScoreQuality, _w[2] * v.Row.ScoreCitation, _w[3] * v.Row.ScoreRole, _w[4] * v.Row.ScoreRecency };
            float x = bar.X;
            for (int k = 0; k < 5; k++)
            {
                float pw = (float)(parts[k] / 100m) * bar.Width;
                using var b = new SolidBrush(CriteriaColors[k]);
                g.FillRectangle(b, x, bar.Y, pw, bar.Height);
                x += pw;
            }
        }
    }

    // ============================== 5. Bảng chi tiết ==============================
    private sealed class RankTable : CardPanel
    {
        public event Action<RankView>? RowActivated;
        private readonly TextBox _search = new() { BorderStyle = BorderStyle.None, Font = Small, PlaceholderText = "Lọc theo tên, MS giảng viên, bộ môn..." };
        private readonly ComboBox _pageSize = PageKit.Combo(80, "10 dòng", "20 dòng", "50 dòng");
        private List<RankView> _all = new(), _rows = new();
        private decimal[] _w = BaseWeights;
        private int _page = 1, _size = 10, _hover = -1;
        private readonly List<(Rectangle R, int Page)> _pageBtns = new();
        private const int HeadH = 52, ColH = 38, RowH = 60, FootH = 56;

        public RankTable()
        {
            Padding = new Padding(0);
            Height = HeadH + ColH + 10 * RowH + FootH;
            _search.TextChanged += (_, __) => { _page = 1; Apply(); };
            _pageSize.SelectedIndexChanged += (_, __) =>
            {
                _size = new[] { 10, 20, 50 }[_pageSize.SelectedIndex];
                Height = HeadH + ColH + _size * RowH + FootH;
                _page = 1; Apply();
                (Parent as RankingControl)?.Relayout();
            };
            Controls.Add(_search);
            Controls.Add(_pageSize);
        }

        public void SetData(List<RankView> rows, decimal[] w) { _all = rows; _w = w; Apply(); }

        private void Apply()
        {
            var kw = _search.Text.Trim();
            _rows = kw.Length == 0 ? _all : _all.Where(v =>
                v.Row.FullName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                (v.Row.DepartmentName ?? "").Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                Stats.Code(v.Row).Contains(kw, StringComparison.OrdinalIgnoreCase)).ToList();
            _page = Math.Clamp(_page, 1, Math.Max(1, Pages));
            Invalidate();
        }

        private int Pages => (_rows.Count + _size - 1) / _size;
        private IEnumerable<RankView> PageRows => _rows.Skip((_page - 1) * _size).Take(_size);

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            _search.SetBounds(Width - 330, 18, 300, 18);
            _pageSize.Location = new Point(400, Height - FootH + 14);
        }

        private int RowAt(Point p)
        {
            int y0 = HeadH + ColH;
            if (p.Y < y0 || p.Y > Height - FootH) return -1;
            int idx = (p.Y - y0) / RowH;
            return idx < PageRows.Count() ? idx : -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int h = RowAt(e.Location);
            bool overBtn = _pageBtns.Any(b => b.R.Contains(e.Location));
            Cursor = h >= 0 || overBtn ? Cursors.Hand : Cursors.Default;
            if (h != _hover) { _hover = h; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = -1; Invalidate(); }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            foreach (var (r, p) in _pageBtns)
                if (r.Contains(e.Location)) { _page = Math.Clamp(p, 1, Math.Max(1, Pages)); Invalidate(); return; }
            int i = RowAt(e.Location);
            if (i >= 0) RowActivated?.Invoke(PageRows.ElementAt(i));
        }

        // Tỉ lệ cột: Hạng | Nhà khoa học | Điểm | 5 tiêu chí | Tác vụ
        private int[] ColX()
        {
            float[] wts = { 0.05f, 0.25f, 0.09f, 0.09f, 0.17f, 0.09f, 0.09f, 0.08f, 0.09f };
            var xs = new int[wts.Length + 1];
            float x = 12, total = Width - 24;
            for (int i = 0; i < wts.Length; i++) { xs[i] = (int)x; x += wts[i] * total; }
            xs[^1] = Width - 12;
            return xs;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            Gfx.String(g, "Bảng Xếp Hạng Chi Tiết Đa Tiêu Chí", Title, TextPrimary, new Rectangle(16, 14, 300, 24));
            var pg = new Rectangle(310, 17, 90, 20);
            Gfx.FillRR(g, pg, 3, Primary);
            Gfx.String(g, $"Trang {_page} / {Math.Max(1, Pages)}", CaptionBd, Color.White, pg, StringAlignment.Center);
            var sbox = new Rectangle(Width - 360, 10, 344, 32);
            Gfx.FillRR(g, sbox, 6, SurfaceLow);
            Gfx.DrawRR(g, sbox, 6, Border);
            Icons.Draw(g, IconId.Search, sbox.X + 10, sbox.Y + 8, 16, TextMuted);
            _search.BackColor = SurfaceLow;

            var xs = ColX();
            int cy = HeadH;
            using (var hb = new SolidBrush(SurfaceLow)) g.FillRectangle(hb, 1, cy, Width - 2, ColH);
            string[] heads = new[] { "HẠNG", "NHÀ KHOA HỌC & ĐƠN VỊ", "ĐIỂM MCDA ↓" }
                .Concat(CriteriaCodes.Select((c, k) => k == 1 ? $"{c} (SCOPUS Q1-Q4)" : $"{c} ({_w[k]:P0})")).Append("MINH BẠCH").ToArray();
            for (int c = 0; c < heads.Length; c++)
            {
                var align = c == 0 || c == 1 ? StringAlignment.Near : c == 4 || c == 8 ? StringAlignment.Center : StringAlignment.Far;
                Gfx.String(g, heads[c], MicroBold, TextSecond, new Rectangle(xs[c] + 4, cy, xs[c + 1] - xs[c] - 8, ColH), align);
            }

            int y = HeadH + ColH, idx = 0;
            using var line = new Pen(Border);
            foreach (var v in PageRows)
            {
                var rr = new Rectangle(1, y, Width - 2, RowH);
                if (v.Rank == 1) using (var b = new SolidBrush(FromHex("#FFFDF5"))) g.FillRectangle(b, rr);
                if (idx == _hover) using (var b = new SolidBrush(InfoTint)) g.FillRectangle(b, rr);
                DrawRow(g, v, xs, y);
                g.DrawLine(line, 1, y + RowH - 1, Width - 2, y + RowH - 1);
                y += RowH; idx++;
            }
            if (_rows.Count == 0)
                Gfx.String(g, "Không có nhà khoa học phù hợp bộ lọc.", Body, TextMuted, new Rectangle(0, y, Width, RowH), StringAlignment.Center);

            DrawFooter(g);
        }

        private void DrawRow(Graphics g, RankView v, int[] xs, int y)
        {
            var r = v.Row;
            int mid = y + RowH / 2;
            if (v.Rank <= 3) DrawMedal(g, new Rectangle(xs[0] + 6, y + 8, 18, 26), v.Rank);
            else Gfx.String(g, v.Rank.ToString("00"), Mono, TextPrimary, new Rectangle(xs[0] + 4, y + 10, 40, 20));
            int d = v.BaseRank - v.Rank;
            Gfx.String(g, d > 0 ? $"▲ {d}" : d < 0 ? $"▼ {-d}" : "—", MicroBold, d > 0 ? Success : d < 0 ? Error : TextMuted, new Rectangle(xs[0] + 4, y + 34, 40, 14));

            var av = new Rectangle(xs[1] + 4, mid - 17, 34, 34);
            Gfx.FillRR(g, av, 6, v.Rank == 2 ? ErrorCont : SurfaceAlt);
            Gfx.String(g, Stats.Initials(r.FullName), CaptionBd, v.Rank == 2 ? Secondary : TextSecond, av, StringAlignment.Center);
            int nx = av.Right + 10;
            int nw = (int)Gfx.Measure(g, r.FullName, BodyBd).Width + 2;
            Gfx.String(g, r.FullName, BodyBd, TextPrimary, new Rectangle(nx, y + 12, nw, 18));
            if (v.Rank == 1)
            {
                var tag = new Rectangle(nx + nw + 6, y + 13, 40, 16);
                Gfx.FillRR(g, tag, 3, GoldTint);
                Gfx.String(g, "Top 1", MicroBold, FromHex("#B45309"), tag, StringAlignment.Center);
            }
            Gfx.String(g, $"MSCB: {Stats.Code(r)}  •  {r.DepartmentName}", Caption, TextSecond, new Rectangle(nx, y + 32, xs[2] - nx, 16));

            decimal ds = v.Score - v.BaseScore;
            Cell(g, xs, 2, y, v.Score.ToString("0.00"), (ds >= 0 ? "+" : "") + ds.ToString("0.00"), ds > 0 ? Success : ds < 0 ? Error : TextMuted, Primary, Mono);
            Cell(g, xs, 3, y, (_w[0] * r.ScoreQuantity).ToString("0.00"), $"{Stats.Pubs(r)} bài");

            var q = Stats.Quartiles(r);
            Color[] qc = { BadgeQ1, BadgeQ2, BadgeQ3, BadgeQ4 };
            int bw = 34, totalW = 4 * bw + 3 * 3, bx = xs[4] + (xs[5] - xs[4] - totalW) / 2;
            for (int k = 0; k < 4; k++)
            {
                var b = new Rectangle(bx + k * (bw + 3), mid - 10, bw, 20);
                if (q[k] > 0) Gfx.FillRR(g, b, 3, qc[k]);
                else { Gfx.FillRR(g, b, 3, SurfaceAlt); }
                Gfx.String(g, $"{q[k]} Q{k + 1}", MicroBold, q[k] > 0 ? Color.White : TextMuted, b, StringAlignment.Center);
            }
            Cell(g, xs, 5, y, (_w[2] * r.ScoreCitation).ToString("0.00"), $"{Stats.Citations(r)} trích dẫn");
            Cell(g, xs, 6, y, (_w[3] * r.ScoreRole).ToString("0.00"), $"{r.ScoreRole:0}% Tác giả 1");
            Cell(g, xs, 7, y, (_w[4] * r.ScoreRecency).ToString("0.00"), $"{Stats.Recent(r)} bài 2025-26");

            int ix = xs[8] + (xs[9] - xs[8] - 76) / 2;
            Icons.Draw(g, IconId.Chart, ix, mid - 9, 18, Primary);
            Icons.Draw(g, IconId.Person, ix + 29, mid - 9, 18, Secondary);
            Icons.Draw(g, IconId.Doc, ix + 58, mid - 9, 18, TextSecond);
        }

        private static void Cell(Graphics g, int[] xs, int c, int y, string main, string sub, Color? subColor = null, Color? mainColor = null, Font? font = null)
        {
            var box = new Rectangle(xs[c], y + 10, xs[c + 1] - xs[c] - 8, 20);
            Gfx.String(g, main, font ?? Mono, mainColor ?? TextPrimary, box, StringAlignment.Far);
            Gfx.String(g, sub, MonoSm, subColor ?? TextMuted, new Rectangle(box.X, y + 32, box.Width, 16), StringAlignment.Far);
        }

        private void DrawFooter(Graphics g)
        {
            int fy = Height - FootH;
            using (var p = new Pen(Border)) g.DrawLine(p, 1, fy, Width - 2, fy);
            int from = _rows.Count == 0 ? 0 : (_page - 1) * _size + 1, to = Math.Min(_page * _size, _rows.Count);
            Gfx.String(g, $"Hiển thị {from} - {to} trong tổng số {_rows.Count} nhà khoa học", Small, TextSecond, new Rectangle(16, fy, 300, FootH));
            Gfx.String(g, "Dòng / trang:", Caption, TextMuted, new Rectangle(326, fy, 74, FootH));

            _pageBtns.Clear();
            int pages = Math.Max(1, Pages);
            var items = new List<(string Text, int Page)> { ("«", 1), ("‹", _page - 1) };
            var nums = new SortedSet<int> { 1, pages, _page - 1, _page, _page + 1 };
            int last = 0;
            foreach (var n in nums.Where(n => n >= 1 && n <= pages))
            {
                if (last > 0 && n - last > 1) items.Add(("...", -1));
                items.Add((n.ToString(), n)); last = n;
            }
            items.Add(("›", _page + 1)); items.Add(("»", pages));
            int x = Width - 16 - items.Count * 36;
            foreach (var (text, page) in items)
            {
                var r = new Rectangle(x, fy + 13, 32, 30);
                bool cur = page == _page && char.IsDigit(text[0]);
                if (cur) Gfx.FillRR(g, r, 4, Primary);
                else if (page > 0) Gfx.DrawRR(g, r, 4, Border);
                Gfx.String(g, text, SmallBd, cur ? Color.White : page > 0 ? TextPrimary : TextMuted, r, StringAlignment.Center);
                if (page > 0) _pageBtns.Add((r, page));
                x += 36;
            }
        }
    }

    // ============================== 6. Ghi chú pháp quy ==============================
    private sealed class NotePanel : CardPanel
    {
        public NotePanel() { Height = 40; Padding = new Padding(0); }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            Icons.Draw(g, IconId.Shield, 14, 12, 16, TextMuted);
            Gfx.String(g, "Thuật toán đánh giá & ma trận xếp hạng MCDA được ban hành chính thức theo Quyết định của Hiệu trưởng Trường Đại học Điện Lực. Bấm một dòng để xem cách tính điểm.",
                Caption, TextSecond, new Rectangle(38, 0, Width - 50, Height));
        }
    }
}

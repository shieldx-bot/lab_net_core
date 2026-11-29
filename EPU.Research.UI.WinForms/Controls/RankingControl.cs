using System.Drawing;
using System.Drawing.Drawing2D;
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
/// Bảng xếp hạng MCDA (FR-RANK-03/04): lọc theo khoa/vai trò, Top 3 podium,
/// 5 thanh trượt trọng số (tự chuẩn hóa về 100%) tính lại xếp hạng tức thì,
/// bấm đúp một dòng để xem phân rã điểm. Có CSDL → IRankingService; không → dữ liệu demo.
/// </summary>
public class RankingControl : UserControl, INavigatable
{
    public static readonly string[] CriteriaNames = { "Số lượng", "Chất lượng", "Trích dẫn", "Vai trò", "Gần đây" };

    private readonly ComboBox _cboDept = PageKit.Combo(240, "Tất cả đơn vị");
    private readonly ComboBox _cboRole = PageKit.Combo(150, "Tất cả vai trò", "Giảng viên", "Sinh viên");
    private readonly PodiumPanel _podium = new();
    private readonly DataGridView _grid = PageKit.Grid();
    private readonly TrackBar[] _sliders = new TrackBar[5];
    private readonly Label[] _sliderPct = new Label[5];
    private readonly Label _lblSum = PageKit.Text("", SmallBd, Success);

    private IReadOnlyList<RankingRowDto> _source = Array.Empty<RankingRowDto>();
    private List<(RankingRowDto Row, decimal Score)> _view = new();
    private bool _loaded;

    public RankingControl()
    {
        Dock = DockStyle.Fill;
        BackColor = Surface;
        Font = Body;
        Padding = PageKit.PagePadding;

        _cboDept.Items.AddRange(DemoPagesData.Departments);
        var refresh = PageKit.Button("Làm mới", width: 100, icon: IconId.Search);
        refresh.Clicked += async (_, __) => await LoadAsync();
        _cboDept.SelectedIndexChanged += (_, __) => Recompute();
        _cboRole.SelectedIndexChanged += (_, __) => Recompute();

        _grid.Col("Hạng", 45, true); _grid.Col("Họ và tên", 170); _grid.Col("Đơn vị", 150); _grid.Col("Vai trò", 75);
        _grid.Col("Tổng điểm", 70, true);
        foreach (var n in CriteriaNames) _grid.Col(n, 62, true);
        _grid.Columns[4].DefaultCellStyle.Font = BodyBd;
        _grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) ShowDetail(e.RowIndex); };

        var gridCard = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(1) };
        gridCard.Controls.Add(_grid);

        var hint = PageKit.Text("Bấm đúp một dòng để xem chi tiết cách tính điểm.", Caption, TextMuted);
        hint.Dock = DockStyle.Bottom;

        // Docking: thêm theo thứ tự ngoài → trong, phần Fill thêm cuối cùng
        Controls.Add(PageKit.Header("Bảng xếp hạng nghiên cứu MCDA",
            "Xếp hạng đóng góp khoa học theo 5 tiêu chí — kéo thanh trọng số để thấy thứ hạng thay đổi ngay."));
        Controls.Add(PageKit.Toolbar(PageKit.Text("Đơn vị:"), _cboDept, PageKit.Text("Vai trò:"), _cboRole, refresh));
        Controls.Add(BuildWeightsPanel());
        Controls.Add(_podium);
        Controls.Add(hint);
        Controls.Add(gridCard);
        PageKit.FinishLayout(this);
    }

    private Control BuildWeightsPanel()
    {
        var card = new CardPanel { Dock = DockStyle.Right, Width = 280 };
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Card };
        flow.Controls.Add(PageKit.Text("Trọng số tiêu chí", Title, Primary));
        flow.Controls.Add(PageKit.Text("Tự chuẩn hóa để tổng luôn bằng 100%.", Caption, TextMuted));
        for (int i = 0; i < 5; i++)
        {
            var row = new Panel { Width = 240, Height = 52, BackColor = Card, Margin = new Padding(0, 6, 0, 0) };
            row.Controls.Add(new Label { Text = CriteriaNames[i], Font = SmallBd, ForeColor = TextPrimary, AutoSize = true, Location = new Point(0, 0) });
            _sliderPct[i] = new Label { Font = SmallBd, ForeColor = Info, AutoSize = false, Width = 60, TextAlign = ContentAlignment.TopRight, Location = new Point(180, 0) };
            _sliders[i] = new TrackBar { Minimum = 0, Maximum = 100, Value = 20, TickStyle = TickStyle.None, Width = 240, Location = new Point(0, 18), BackColor = Card };
            _sliders[i].ValueChanged += (_, __) => Recompute();
            row.Controls.Add(_sliderPct[i]);
            row.Controls.Add(_sliders[i]);
            flow.Controls.Add(row);
        }
        flow.Controls.Add(_lblSum);
        var reset = PageKit.Button("Khôi phục 20% mỗi tiêu chí", width: 240);
        reset.Margin = new Padding(0, 10, 0, 0);
        reset.Clicked += (_, __) => { foreach (var s in _sliders) s.Value = 20; };
        flow.Controls.Add(reset);
        card.Controls.Add(flow);

        var wrap = new EpuPanel { Dock = DockStyle.Right, Width = 296, Padding = new Padding(16, 0, 0, 0) };
        wrap.Controls.Add(card);
        return wrap;
    }

    /// <summary>Trọng số đã chuẩn hóa (tổng = 1). Tất cả bằng 0 → chia đều.</summary>
    public decimal[] Weights
    {
        get
        {
            decimal sum = _sliders.Sum(s => s.Value);
            return _sliders.Select(s => sum == 0 ? 0.2m : s.Value / sum).ToArray();
        }
    }

    public static decimal Score(RankingRowDto r, decimal[] w) =>
        Math.Round(w[0] * r.ScoreQuantity + w[1] * r.ScoreQuality + w[2] * r.ScoreCitation + w[3] * r.ScoreRole + w[4] * r.ScoreRecency, 2);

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
        for (int i = 0; i < 5; i++) _sliderPct[i].Text = $"{w[i]:P0}";
        _lblSum.Text = $"Tổng trọng số: {w.Sum():P0}";

        string? dept = _cboDept.SelectedIndex > 0 ? _cboDept.SelectedItem as string : null;
        UserRole? role = _cboRole.SelectedIndex switch { 1 => UserRole.Lecturer, 2 => UserRole.Student, _ => null };

        _view = _source
            .Where(r => dept is null || r.DepartmentName == dept)
            .Where(r => role is null || r.Role == role)
            .Select(r => (r, Score(r, w)))
            .OrderByDescending(x => x.Item2)
            .ToList();

        _grid.SuspendLayout();
        _grid.Rows.Clear();
        for (int i = 0; i < _view.Count; i++)
        {
            var (r, s) = _view[i];
            _grid.Rows.Add(i + 1, r.FullName, r.DepartmentName ?? "—", DemoPagesData.RoleName(r.Role), s.ToString("0.00"),
                r.ScoreQuantity.ToString("0.0"), r.ScoreQuality.ToString("0.0"), r.ScoreCitation.ToString("0.0"),
                r.ScoreRole.ToString("0.0"), r.ScoreRecency.ToString("0.0"));
        }
        _grid.ResumeLayout();
        _podium.SetTop(_view.Take(3).Select(x => (x.Row.FullName, x.Row.DepartmentName ?? "", x.Score)).ToList());
    }

    private async void ShowDetail(int index)
    {
        if (index >= _view.Count) return;
        var row = _view[index].Row;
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

    public void OnNavigatedFrom() { }

    public void OnNavigatedTo(object? parameter = null)
    {
        if (!_loaded) _ = LoadAsync();
    }

    /// <summary>Podium Top 3: Vàng ở giữa, Bạc trái, Đồng phải.</summary>
    private sealed class PodiumPanel : EpuPanel
    {
        private List<(string Name, string Dept, decimal Score)> _top = new();
        private static readonly Color[] Medal = { FromHex("#F59E0B"), FromHex("#94A3B8"), FromHex("#C2410C") };

        public PodiumPanel() { Dock = DockStyle.Top; Height = 128; Padding = new Padding(0, 0, 0, 12); }

        public void SetTop(List<(string, string, decimal)> top) { _top = top; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            int w = (Width - 2 * Gap) / 3;
            int[] order = { 1, 0, 2 };          // vị trí: Bạc | Vàng | Đồng
            for (int slot = 0; slot < 3; slot++)
            {
                int rank = order[slot];
                if (rank >= _top.Count) continue;
                int lift = rank == 0 ? 0 : 14;
                var r = new Rectangle(slot * (w + Gap), lift, w - 1, Height - 13 - lift);
                Gfx.FillRR(g, r, RadiusCard, Card);
                Gfx.DrawRR(g, r, RadiusCard, Medal[rank], 2f);
                var badge = new Rectangle(r.X + 14, r.Y + 14, 34, 34);
                using (var b = new SolidBrush(Medal[rank])) g.FillEllipse(b, badge);
                Gfx.String(g, (rank + 1).ToString(), Title, Color.White, badge, StringAlignment.Center);
                var (name, dept, score) = _top[rank];
                Gfx.String(g, name, BodyBd, TextPrimary, new Rectangle(r.X + 58, r.Y + 12, r.Width - 66, 20));
                Gfx.String(g, dept, Caption, TextMuted, new Rectangle(r.X + 58, r.Y + 32, r.Width - 66, 16));
                Gfx.String(g, score.ToString("0.00"), StatNum, Primary, new Rectangle(r.X + 14, r.Bottom - 44, r.Width - 28, 36));
                Gfx.String(g, "điểm MCDA", Caption, TextMuted, new Rectangle(r.X + 14, r.Bottom - 44, r.Width - 28, 36), StringAlignment.Far);
            }
        }
    }
}

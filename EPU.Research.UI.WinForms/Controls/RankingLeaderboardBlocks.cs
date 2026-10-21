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

// ============================================================================
//  CÁC KHỐI GIAO DIỆN MÀN HÌNH 6 — Bảng xếp hạng MCDA (screen_06 leaderboard)
//  Gồm: RankingHeaderBlock, RankingFilterBar, SensitivitySandboxCard (+WeightSlider),
//  PodiumBlock (+BreakdownBar). Khối bảng chi tiết đặt riêng ở RankingTableBlock.
// ============================================================================

/// <summary>Đặc tả một tiêu chí MCDA hiển thị trên thanh trượt Sandbox.</summary>
public sealed record CriterionSpec(McdaKey Key, string Title, string LeftNote, string RightNote);

/// <summary>Bộ 5 tiêu chí với nhãn mô tả nguyên xi từ thiết kế.</summary>
public static class McdaCriteria
{
    public static readonly CriterionSpec[] All =
    {
        new(McdaKey.Quant, "α • SỐ LƯỢNG (S_QUANT)",      "Min: 0%",         "Max: 60%"),
        new(McdaKey.Qual,  "β • CHẤT LƯỢNG (S_QUAL)",     "Scopus Q1-Q4",    "IF Factor"),
        new(McdaKey.Cit,   "γ • TRÍCH DẪN (S_CIT)",       "H-index / WoS",   "Ảnh hưởng"),
        new(McdaKey.Role,  "δ • VAI TRÒ TÁC GIẢ (S_ROLE)","First / Corresp.","Chủ trì"),
        new(McdaKey.Rec,   "ε • MỚI & GẦN ĐÂY (S_REC)",   "2024 - 2026",     "Độ trễ = 0")
    };

    /// <summary>Màu đại diện tiêu chí — dùng cho thanh phân rã podium &amp; modal.</summary>
    public static Color ColorOf(McdaKey k) => k switch
    {
        McdaKey.Quant => Info,
        McdaKey.Qual => Secondary,
        McdaKey.Cit => Success,
        McdaKey.Role => Purple,
        _ => Gold
    };
}

/// <summary>
/// Thanh trượt trọng số vẽ tay: rãnh tròn, đoạn lấp crimson, núm trắng viền đỏ,
/// bước nhảy 5%, miền giá trị 0%..60%. Kéo chuột hoặc lăn wheel để đổi giá trị.
/// </summary>
public sealed class WeightSlider : Control
{
    public CriterionSpec Spec { get; }
    private double _value;
    public event Action<double>? ValueChanged;
    public event Action<string>? Hint;

    private bool _drag;
    public double Value
    {
        get => _value;
        set
        {
            var v = McdaWeights.Snap(value);
            if (Math.Abs(v - _value) < 1e-9) return;
            _value = v;
            Invalidate();
            ValueChanged?.Invoke(v);
        }
    }

    public WeightSlider(CriterionSpec spec, double initial)
    {
        Spec = spec;
        _value = initial;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
               | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        Height = 104;
    }

    private Rectangle TrackRect
    {
        get
        {
            int pad = 2;
            return new Rectangle(pad, 36, Width - pad * 2, 6);
        }
    }

    private double ValueFromX(int x)
    {
        var t = TrackRect;
        double ratio = (x - t.X) / (double)Math.Max(1, t.Width);
        return Math.Clamp(ratio, 0, 1) * 0.60;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left) { _drag = true; Value = ValueFromX(e.X); }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_drag) Value = ValueFromX(e.X);
    }

    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _drag = false; }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        Value += Math.Sign(e.Delta) * 0.05;
        Hint?.Invoke($"{Spec.Title}: trọng số = {Value:0.00} ({Value * 100:0}%)");
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        // Dòng tiêu đề: tên tiêu chí trái — phần trăm phải
        Gfx.String(g, Spec.Title, MicroBold, WithAlpha(Color.White, 235), new Rectangle(0, 4, Width - 40, 16), StringAlignment.Near);
        Gfx.String(g, $"{Value * 100:0}%", SmallBd, Color.White, new Rectangle(Width - 40, 2, 40, 18), StringAlignment.Far);

        // Rãnh trượt
        var t = TrackRect;
        using (var bg = new SolidBrush(WithAlpha(Color.White, 46)))
            g.FillPath(bg, Gfx.RoundRect(t, t.Height / 2));

        // Đoạn lấp theo giá trị
        int fillW = (int)(t.Width * (Value / 0.60));
        if (fillW > 0)
        {
            var fill = new Rectangle(t.X, t.Y, Math.Max(fillW, t.Height), t.Height);
            using var fb = new SolidBrush(Secondary);
            g.FillPath(fb, Gfx.RoundRect(fill, t.Height / 2));
        }

        // Núm trượt
        int cx = t.X + fillW;
        var thumb = new Rectangle(cx - 8, t.Y + t.Height / 2 - 8, 16, 16);
        using (var tb = new SolidBrush(Color.White)) g.FillEllipse(tb, thumb);
        using (var tp = new Pen(Secondary, 2.4f)) g.DrawEllipse(tp, thumb);

        // Dòng ghi chú dưới: LeftNote — "Trọng số: 0.20" — RightNote
        int ny = t.Bottom + 12;
        Gfx.String(g, Spec.LeftNote, Micro, WithAlpha(Color.White, 165), new Rectangle(0, ny, Width / 2 - 8, 14), StringAlignment.Near);
        Gfx.String(g, $"Trọng số: {Value:0.00}", MicroBold, WithAlpha(Color.White, 225), new Rectangle(0, ny, Width, 14), StringAlignment.Center);
        Gfx.String(g, Spec.RightNote, Micro, WithAlpha(Color.White, 165), new Rectangle(Width / 2, ny, Width / 2, 14), StringAlignment.Far);
    }

    public int NeededHeight => 104;
}

/// <summary>
/// Header màn hình 6: breadcrumb, tiêu đề lớn + chip chu kỳ đánh giá, cụm 3 nút
/// bên phải (bật/tắt Sandbox, công thức chuẩn, xuất báo cáo).
/// </summary>
public sealed class RankingHeaderBlock : EpuPanel
{
    private readonly FlatButton _sandboxBtn;
    private readonly FlatButton _formulaBtn = new()
    {
        Text = "Công thức & Trọng số chuẩn", Icon = IconId.Tune, TextFont = SmallBd,
        Fill = Card, BorderColor = Border, TextColor = TextSecond, Size = new Size(232, 34), Radius = 8
    };
    private readonly FlatButton _exportBtn = new()
    {
        Text = "Xuất Báo cáo (Excel/PDF)", Icon = IconId.Download, TextFont = SmallBd,
        Fill = Card, BorderColor = Border, TextColor = TextSecond, Size = new Size(226, 34), Radius = 8
    };

    private bool _sandboxOn = true;

    public event Action<bool>? SandboxToggled;
    public event Action? FormulaClicked;
    public event Action? ExportClicked;
    public event Action<string>? Hint;

    public bool SandboxOn => _sandboxOn;

    public RankingHeaderBlock()
    {
        BackColor = Surface;
        _sandboxBtn = new FlatButton
        {
            Text = "Mô phỏng độ nhạy MCDA", Icon = IconId.Bolt, TextFont = SmallBd,
            Fill = Secondary, TextColor = Color.White, Size = new Size(240, 34), Radius = 8,
            RightBadge = "BẬT"
        };
        _sandboxBtn.Clicked += (_, _) =>
        {
            _sandboxOn = !_sandboxOn;
            _sandboxBtn.RightBadge = _sandboxOn ? "BẬT" : "TẮT";
            _sandboxBtn.Invalidate();
            SandboxToggled?.Invoke(_sandboxOn);
            Hint?.Invoke(_sandboxOn
                ? "Đã BẬT Live Sensitivity Sandbox — kéo thanh trượt để khảo sát biến động thứ bậc thời gian thực"
                : "Đã TẮT Sandbox — bảng xếp hạng hiển thị trọng số Hội đồng QĐ 412");
        };
        _formulaBtn.Clicked += (_, _) => { FormulaClicked?.Invoke(); Hint?.Invoke("Công thức QĐ 412: Score = α·S_quant + β·S_qual + γ·S_cit + δ·S_role + ε·S_rec (Σw = 1.00)"); };
        _exportBtn.Clicked += (_, _) => { ExportClicked?.Invoke(); Hint?.Invoke("Xuất Báo cáo BXH (Excel/PDF) — FR-REPORT-02: tổng hợp theo đơn vị & chu kỳ"); };
        Controls.AddRange(new Control[] { _sandboxBtn, _formulaBtn, _exportBtn });
        Height = NeededHeight(1480);
    }

    public int NeededHeight(int width) => width < 1120 ? 148 : 118;

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        int right = Width - 2;
        int y = Width < 1120 ? 84 : 20;
        _sandboxBtn.Location = new Point(right - _sandboxBtn.Width, y); right -= _sandboxBtn.Width + 10;
        _formulaBtn.Location = new Point(right - _formulaBtn.Width, y); right -= _formulaBtn.Width + 10;
        _exportBtn.Location = new Point(right - _exportBtn.Width, y);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        // Breadcrumb
        Gfx.String(g, "EPU Hub  ›  Đánh giá học thuật  ›  Bảng xếp hạng đóng góp học thuật (MCDA)",
            Micro, TextMuted, new Rectangle(0, 4, Width, 16), StringAlignment.Near);

        // Tiêu đề + chip chu kỳ
        var titleFont = H2;
        var tw = Gfx.Measure(g, "Bảng Xếp Hạng Năng Lực Nghiên Cứu & Đóng Góp Học Thuật (MCDA)", titleFont);
        Gfx.String(g, "Bảng Xếp Hạng Năng Lực Nghiên Cứu & Đóng Góp Học Thuật (MCDA)",
            titleFont, Primary, new Rectangle(0, 26, (int)tw.Width + 8, 30), StringAlignment.Near);

        var chip = new Rectangle((int)tw.Width + 14, 30, 196, 22);
        Gfx.FillRR(g, chip, 11, SuccessTint);
        Gfx.String(g, DemoRankingData.CycleLabel, MicroBold, Success, chip, StringAlignment.Center);

        Gfx.String(g, "Chu kỳ đánh giá 2025 - 2026 • Quy trình thẩm định đa tiêu chí chuẩn hóa theo QĐ 412/QĐ-ĐHĐL",
            Small, TextSecond, new Rectangle(0, 62, Width, 18), StringAlignment.Near);
    }
}

/// <summary>
/// Thanh bộ lọc: 4 chip thả (Năm học / Đơn vị / Đối tượng / Lĩnh vực — bấm để
/// xoay vòng giá trị) + meta tổng số nhà khoa học &amp; mốc đồng bộ dữ liệu.
/// </summary>
public sealed class RankingFilterBar : EpuPanel
{
    private sealed class FilterChip : Control
    {
        public string Label = "";
        public string[] Options = Array.Empty<string>();
        public int Selected;
        public IconId Icon;
        private bool _hover;
        public event Action? Changed;

        public string Value => Options[Selected];

        public FilterChip(string label, IconId icon, string[] options)
        {
            Label = label; Icon = icon; Options = options;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                   | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Card;
            Cursor = Cursors.Hand;
            Height = 38;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            Selected = (Selected + 1) % Options.Length;
            Invalidate();
            Changed?.Invoke();
        }

        public int NeededWidth(Graphics g)
        {
            float w = 26 + Gfx.Measure(g, Label + " ", Small).Width
                        + Gfx.Measure(g, Value, SmallBd).Width + 24;
            return (int)w + 20;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            Gfx.FillRR(g, r, 8, _hover ? SurfaceAlt : Card);
            Gfx.DrawRR(g, r, 8, Border);

            Icons.Draw(g, Icon, 12, Height / 2 - 8, 16, TextMuted);
            int x = 34;
            Gfx.String(g, Label + " ", Small, TextMuted, new Rectangle(x, 0, Width - x - 24, Height), StringAlignment.Near, StringAlignment.Center);
            x += (int)Gfx.Measure(g, Label + " ", Small).Width;
            Gfx.String(g, Value, SmallBd, TextPrimary, new Rectangle(x, 0, Width - x - 24, Height), StringAlignment.Near, StringAlignment.Center);
            Icons.Draw(g, IconId.ChevronDown, Width - 22, Height / 2 - 7, 14, TextMuted);
        }
    }

    private readonly FilterChip _year, _unit, _subject, _field;

    /// <summary>Bắn ra mỗi khi một chip bộ lọc đổi giá trị.</summary>
    public event Action? FiltersChanged;
    public event Action<string>? Hint;

    public string SelectedYear => _year.Value;
    public string SelectedUnit => _unit.Value;
    public string SelectedSubject => _subject.Value;
    public string SelectedField => _field.Value;

    public RankingFilterBar()
    {
        BackColor = Card;
        Height = 62;
        _year = new FilterChip("Năm học:", IconId.Clock, DemoRankingData.Years) { Selected = 0 };
        _unit = new FilterChip("Đơn vị:", IconId.Grid, DemoRankingData.Units) { Selected = 0 };
        _subject = new FilterChip("Đối tượng:", IconId.Group, DemoRankingData.Subjects) { Selected = 0 };
        _field = new FilterChip("Lĩnh vực:", IconId.Flask, DemoRankingData.Fields) { Selected = 0 };

        foreach (var c in new[] { _year, _unit, _subject, _field })
        {
            c.Changed += () =>
            {
                FiltersChanged?.Invoke();
                Hint?.Invoke($"Bộ lọc [{c.Label.TrimEnd(':')}] = {c.Value} — BXH lọc theo chu kỳ & phạm vi QĐ 412");
            };
            Controls.Add(c);
        }
    }

    public void Reflow(int width)
    {
        using var g = CreateGraphics();
        int x = 16;
        foreach (var c in new[] { _year, _unit, _subject, _field })
        {
            int w = Math.Min(c.NeededWidth(g), Math.Max(180, width / 4 - 40));
            c.SetBounds(x, (Height - 38) / 2, w, 38);
            x += w + 12;
        }
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        string meta = $"{DemoRankingData.TotalScientists} Nhà khoa học   |   Cập nhật: {DemoRankingData.UpdatedAt}";
        using var f = new Font("Consolas", 10.5f, FontStyle.Regular, GraphicsUnit.Pixel);
        var mw = Gfx.Measure(g, meta, f);
        int mx = Width - (int)mw.Width - 18;
        Icons.Draw(g, IconId.Sync, mx - 22, Height / 2 - 7, 14, Success);
        Gfx.String(g, meta, f, TextSecond, new Rectangle(mx, 0, (int)mw.Width + 4, Height), StringAlignment.Near, StringAlignment.Center);
    }
}

/// <summary>
/// Live Sensitivity Sandbox — thẻ navy gradient chứa 5 thanh trượt trọng số
/// MCDA, chip kiểm tra tổng trọng số, dòng dự báo biến động và cụm nút tác vụ.
/// Kéo slider bắn WeightsChanged để màn hình tái tính toán thời gian thực.
/// </summary>
public sealed class SensitivitySandboxCard : EpuPanel
{
    private readonly WeightSlider[] _sliders;
    private readonly Label _forecast = new()
    {
        AutoSize = false, Height = 34, TextAlign = ContentAlignment.MiddleLeft,
        Font = Small, ForeColor = WithAlpha(Color.White, 215), BackColor = Color.Transparent
    };
    private readonly FlatButton _reset = new()
    {
        Text = "Mặc định Hội đồng", Icon = IconId.Sync, TextFont = SmallBd,
        Fill = WithAlpha(Color.White, 26), TextColor = Color.White, Size = new Size(186, 32), Radius = 8
    };
    private readonly FlatButton _recompute = new()
    {
        Text = "Tái tính toán BXH", Icon = IconId.Bolt, TextFont = SmallBd,
        Fill = Secondary, TextColor = Color.White, Size = new Size(178, 32), Radius = 8
    };
    private readonly FlatButton _save = new()
    {
        Text = "Lưu kịch bản", Icon = IconId.Plus, TextFont = SmallBd,
        Fill = WithAlpha(Color.White, 26), TextColor = Color.White, Size = new Size(150, 32), Radius = 8
    };

    private bool _valid = true;
    private double _sum = 1.0;

    public event Action<McdaWeights>? WeightsChanged;
    public event Action? SaveScenarioClicked;
    public event Action<string>? Hint;

    public McdaWeights Current { get; private set; } = McdaWeights.Council;

    public SensitivitySandboxCard()
    {
        BackColor = Primary;
        DoubleBuffered = true;

        _sliders = McdaCriteria.All.Select((s, i) =>
        {
            var sl = new WeightSlider(s, McdaWeights.Council.Item(s.Key));
            sl.ValueChanged += _ => OnSliderChanged();
            sl.Hint += h => Hint?.Invoke(h);
            return sl;
        }).ToArray();
        Controls.AddRange(_sliders);

        _reset.Clicked += (_, _) =>
        {
            foreach (var sl in _sliders) sl.Value = McdaWeights.Council.Item(sl.Spec.Key);
            OnSliderChanged();
            Hint?.Invoke("Đã khôi phục trọng số Hội đồng chuẩn (α 20% • β 35% • γ 15% • δ 20% • ε 10%)");
        };
        _recompute.Clicked += (_, _) => { OnSliderChanged(); Hint?.Invoke("Đã tái tính toán BXH theo trọng số hiện hành — thứ bậc & điểm cập nhật thời gian thực"); };
        _save.Clicked += (_, _) => { SaveScenarioClicked?.Invoke(); Hint?.Invoke($"Đã lưu kịch bản mô phỏng: α {_sliders[0].Value:0.00} • β {_sliders[1].Value:0.00} • γ {_sliders[2].Value:0.00} • δ {_sliders[3].Value:0.00} • ε {_sliders[4].Value:0.00}"); };

        Controls.Add(_forecast);
        Controls.AddRange(new Control[] { _reset, _recompute, _save });
    }

    private void OnSliderChanged()
    {
        Current = new McdaWeights(_sliders[0].Value, _sliders[1].Value, _sliders[2].Value, _sliders[3].Value, _sliders[4].Value);
        _sum = Current.Sum;
        _valid = Current.IsValid;
        Invalidate();
        WeightsChanged?.Invoke(Current);
    }

    public void Reflow(int width)
    {
        int pad = 20;
        int inner = width - pad * 2;
        int gap = 12;
        int sw = (inner - gap * 4) / 5;
        for (int i = 0; i < _sliders.Length; i++)
            _sliders[i].SetBounds(pad + i * (sw + gap), 78, sw, _sliders[i].NeededHeight);

        _forecast.SetBounds(pad, Height - 48, inner - _reset.Width - _recompute.Width - _save.Width - 40, 34);
        int bx = width - 20 - _save.Width; _save.Location = new Point(bx, Height - 46);
        bx -= _recompute.Width + 10; _recompute.Location = new Point(bx, Height - 46);
        bx -= _reset.Width + 10; _reset.Location = new Point(bx, Height - 46);
        Invalidate();
    }

    public int NeededHeight(int width) => width < 1080 ? 306 : 236;

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        // Nền gradient navy như hero
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var lg = new LinearGradientBrush(ClientRectangle, PrimaryDeep, PrimaryCont, 12f))
            g.FillPath(lg, Gfx.RoundRect(rect, RadiusCard));

        // Header: bolt + tiêu đề + chip công thức
        Icons.Draw(g, IconId.Bolt, 20, 20, 20, Gold);
        Gfx.String(g, "Live Sensitivity Sandbox: Điều Chỉnh Trọng Số Đa Tiêu Chí MCDA", SmallBd,
            Color.White, new Rectangle(48, 18, 460, 20), StringAlignment.Near);

        var fChip = new Rectangle(20, 44, 172, 20);
        Gfx.FillRR(g, fChip, 4, WithAlpha(Color.White, 22));
        Gfx.String(g, "Formula: ∑ (wᵢ · Sᵢ)", MicroBold, WithAlpha(Color.White, 225), fChip, StringAlignment.Center);

        // Hai chip trạng thái phải
        int rx = Width - 20;
        string t2 = "Mô phỏng: Hiệu lực";
        var w2 = Gfx.Measure(g, t2, MicroBold);
        var c2 = new Rectangle(rx - (int)w2.Width - 24, 18, (int)w2.Width + 24, 22);
        Gfx.FillRR(g, c2, 11, WithAlpha(Info, 235));
        Icons.Draw(g, IconId.CheckCircle, c2.X + 8, c2.Y + 5, 12, Color.White);
        Gfx.String(g, t2, MicroBold, Color.White, new Rectangle(c2.X + 22, c2.Y, c2.Width - 24, c2.Height), StringAlignment.Center);
        rx = c2.X - 10;

        string t1 = _valid
            ? $"Tổng trọng số: {Math.Round(_sum * 100)}% ({_sum:0.00} - Hợp lệ ✓)"
            : $"Tổng trọng số: {Math.Round(_sum * 100)}% ({_sum:0.00} - Chưa hợp lệ)";
        var w1 = Gfx.Measure(g, t1, MicroBold);
        var c1 = new Rectangle(rx - (int)w1.Width - 28, 18, (int)w1.Width + 28, 22);
        Gfx.FillRR(g, c1, 11, _valid ? WithAlpha(Success, 235) : WithAlpha(Warning, 240));
        if (_valid) Icons.Draw(g, IconId.CheckCircle, c1.X + 8, c1.Y + 5, 12, Color.White);
        Gfx.String(g, t1, MicroBold, Color.White, new Rectangle(c1.X + (_valid ? 22 : 8), c1.Y, c1.Width - 30, c1.Height), StringAlignment.Center);

        // Caption mô tả
        Gfx.String(g, "Kéo thanh trượt để khảo sát biến động thứ bậc xếp hạng thời gian thực theo mô hình TOPSIS - AHP chuẩn hóa.",
            Micro, WithAlpha(Color.White, 170), new Rectangle(20, 68, Width - 40, 14), StringAlignment.Near);
    }
}

/// <summary>Thanh phân rã 5 đoạn màu theo tỉ lệ điểm quy đổi từng tiêu chí.</summary>
public sealed class BreakdownBar : Control
{
    private (double Value, Color Color)[] _items = Array.Empty<(double, Color)>();

    public BreakdownBar()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
               | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Height = 10;
    }

    public void SetData(McdaBreakdown weighted)
    {
        _items = new[]
        {
            (weighted.Quant, McdaCriteria.ColorOf(McdaKey.Quant)),
            (weighted.Qual,  McdaCriteria.ColorOf(McdaKey.Qual)),
            (weighted.Cit,   McdaCriteria.ColorOf(McdaKey.Cit)),
            (weighted.Role,  McdaCriteria.ColorOf(McdaKey.Role)),
            (weighted.Rec,   McdaCriteria.ColorOf(McdaKey.Rec))
        };
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        double total = _items.Sum(i => i.Value);
        if (total <= 0) return;

        // Vẽ các đoạn màu phẳng, bo tròn hai đầu bằng clip theo đường tròn
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using var mask = Gfx.RoundRect(r, Height / 2);
        var prevClip = g.Clip;
        g.SetClip(mask);
        int x = 0;
        foreach (var (v, c) in _items)
        {
            int w = (int)(Width * v / total);
            if (w <= 0) continue;
            using var b = new SolidBrush(c);
            g.FillRectangle(b, x, 0, w, Height);
            x += w;
        }
        g.Clip = prevClip;
    }
}

/// <summary>
/// Cụm 3 thẻ Podium Top 3 (Á Quân — Quán quân — Quý Quân), thẻ giữa to hơn,
/// viền vàng; mỗi thẻ: huy hiệu, chip biến động hạng Sandbox, điểm MCDA lớn,
/// hồ sơ nhà khoa học, 3 chỉ số nổi bật và thanh phân rã 5 tiêu chí.
/// </summary>
public sealed class PodiumBlock : EpuPanel
{
    public event Action<string>? Hint;
    public event Action<RankingEntry>? BreakdownRequested;

    private RankingEntry? _second, _first, _third;

    public PodiumBlock()
    {
        BackColor = Surface;
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
    }

    /// <summary>Nạp dữ liệu top 3 theo thứ hạng Sandbox hiện hành.</summary>
    public void SetData(RankingEntry first, RankingEntry second, RankingEntry third)
    {
        _first = first; _second = second; _third = third;
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        var entry = EntryAt(e.Location);
        if (entry is null) return;
        BreakdownRequested?.Invoke(entry);
        Hint?.Invoke($"Mở Bảng giải trình điểm MCDA — {entry.Name} (Hạng {entry.SandboxRank})");
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Cursor = EntryAt(e.Location) is null ? Cursors.Default : Cursors.Hand;
    }

    private RankingEntry? EntryAt(Point p)
    {
        var cards = CardRects();
        if (cards.first.Contains(p)) return _first;
        if (cards.second.Contains(p)) return _second;
        if (cards.third.Contains(p)) return _third;
        return null;
    }

    private (Rectangle first, Rectangle second, Rectangle third) CardRects()
    {
        int h = Height;
        int gap = 16;
        int wFirst = Math.Min(470, (int)((Width - gap * 2) * 0.38));
        int wSide = (Width - gap * 2 - wFirst) / 2;
        var rFirst = new Rectangle((Width - wFirst) / 2, 0, wFirst, h);
        var rSecond = new Rectangle(rFirst.Left - gap - wSide, 6, wSide, h - 12);
        var rThird = new Rectangle(rFirst.Right + gap, 6, wSide, h - 12);
        return (rFirst, rSecond, rThird);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (_first is null || _second is null || _third is null) return;

        var (rFirst, rSecond, rThird) = CardRects();
        DrawPodiumCard(g, rFirst, _first, podium: 1, big: true);
        DrawPodiumCard(g, rSecond, _second, podium: 2, big: false);
        DrawPodiumCard(g, rThird, _third, podium: 3, big: false);
    }

    private void DrawPodiumCard(Graphics g, Rectangle r, RankingEntry e, int podium, bool big)
    {
        bool isFirst = podium == 1;
        var back = isFirst ? Color.FromArgb(0xFF, 0xFD, 0xF2) : Card;
        var line = isFirst ? Gold : Border;

        Gfx.FillRR(g, r, RadiusCard, back);
        Gfx.DrawRR(g, r, RadiusCard, line, isFirst ? 2f : 1f);

        int pad = 18;
        int y = r.Y + 12;

        // Hàng 1: huy hiệu + danh hiệu trái — điểm số phải
        string title = podium switch { 1 => "Quán quân • Hạng 1", 2 => "Hạng 2 • Á Quân", _ => "Hạng 3 • Quý Quân" };
        Color medal = podium switch { 1 => Gold, 2 => FromHex("#9CA3AF"), _ => FromHex("#C47F3E") };
        DrawMedal(g, r.X + pad, y + 4, 26, medal, podium);
        Gfx.String(g, title, SmallBd, TextPrimary, new Rectangle(r.X + pad + 34, y, r.Width - pad * 2 - 150, 18), StringAlignment.Near);

        // Chip biến động hạng so với BXH chính thức
        int delta = McdaEngine.RankDelta(e);
        string dTxt = delta == 0 ? "— Giữ hạng" : delta < 0 ? $"▲ {Math.Abs(delta)} bậc (Sandbox)" : $"▼ {delta} bậc (Sandbox)";
        Color dBack = delta == 0 ? SurfaceAlt : delta < 0 ? SuccessTint : ErrorCont;
        Color dFore = delta == 0 ? TextSecond : delta < 0 ? Success : OnErrorCont;
        var dw = Gfx.Measure(g, dTxt, MicroBold);
        var dChip = new Rectangle(r.X + pad + 34, y + 20, (int)dw.Width + 18, 18);
        Gfx.FillRR(g, dChip, 9, dBack);
        Gfx.String(g, dTxt, MicroBold, dFore, dChip, StringAlignment.Center);

        var scoreFont = big ? new Font("Segoe UI", 30f, FontStyle.Bold, GraphicsUnit.Pixel) : new Font("Segoe UI", 22f, FontStyle.Bold, GraphicsUnit.Pixel);
        Gfx.String(g, e.SandboxScore.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
            scoreFont, Primary, new Rectangle(r.Right - 170, y - 2, 152, big ? 40 : 32), StringAlignment.Far);
        Gfx.String(g, "Điểm MCDA", Micro, TextMuted, new Rectangle(r.Right - 170, y + (big ? 38 : 30), 152, 14), StringAlignment.Far);

        // Hàng 2: avatar + tên + đơn vị + ORCID
        y = r.Y + 62;
        int avSize = big ? 46 : 38;
        var av = new Rectangle(r.X + pad, y, avSize, avSize);
        using (var ab = new SolidBrush(Blend(PrimaryCont, Primary, 0.4f)))
            g.FillEllipse(ab, av);
        Gfx.String(g, e.Initials, big ? Title : SmallBd, Color.White, av, StringAlignment.Center, StringAlignment.Center);

        int tx = r.X + pad + avSize + 12;
        Gfx.String(g, e.Name, big ? Title : BodyBd, TextPrimary, new Rectangle(tx, y - 2, r.Right - tx - pad, 20), StringAlignment.Near);
        Gfx.String(g, e.Department, Micro, TextSecond, new Rectangle(tx, y + (big ? 20 : 17), r.Right - tx - pad, 14), StringAlignment.Near);
        Icons.Draw(g, IconId.Badge, tx, y + (big ? 36 : 32), 12, TextMuted);
        Gfx.String(g, $"ORCID: {e.Orcid}", Micro, TextMuted, new Rectangle(tx + 16, y + (big ? 34 : 30), r.Right - tx - pad - 16, 14), StringAlignment.Near);

        // Hàng 3: 3 chỉ số nổi bật
        y = r.Y + (big ? 128 : 116);
        int colW = (r.Width - pad * 2) / 3;
        DrawStat(g, r.X + pad, y, colW, "Scopus", $"{e.ScopusCount} bài");
        DrawStat(g, r.X + pad + colW, y, colW, "Q1 Scopus", $"{e.Q1Count} bài");
        DrawStat(g, r.X + pad + colW * 2, y, colW, "H-Index", e.HIndex?.ToString() ?? "—");

        // Hàng 4: thanh phân rã 5 tiêu chí + tổng
        y = r.Y + (big ? 172 : 158);
        Gfx.String(g, "Phân rã tiêu chí: Quant / Qual / Cit / Role / Rec", Micro, TextMuted,
            new Rectangle(r.X + pad, y, r.Width - pad * 2 - 70, 14), StringAlignment.Near);
        Gfx.String(g, $"{e.SandboxScore:0.0} / 100", MicroBold, Primary,
            new Rectangle(r.Right - pad - 70, y, 70, 14), StringAlignment.Far);

        var bar = new Rectangle(r.X + pad, y + 18, r.Width - pad * 2, 8);
        var items = e.WeightedItems(McdaWeights.Council);
        DrawSegments(g, bar, items);
    }

    private static void DrawStat(Graphics g, int x, int y, int w, string label, string value)
    {
        Gfx.String(g, label, Micro, TextMuted, new Rectangle(x, y, w, 14), StringAlignment.Near);
        Gfx.String(g, value, SmallBd, TextPrimary, new Rectangle(x, y + 14, w, 18), StringAlignment.Near);
    }

    private static void DrawSegments(Graphics g, Rectangle bar, McdaBreakdown weighted)
    {
        var items = new[]
        {
            (weighted.Quant, McdaCriteria.ColorOf(McdaKey.Quant)),
            (weighted.Qual,  McdaCriteria.ColorOf(McdaKey.Qual)),
            (weighted.Cit,   McdaCriteria.ColorOf(McdaKey.Cit)),
            (weighted.Role,  McdaCriteria.ColorOf(McdaKey.Role)),
            (weighted.Rec,   McdaCriteria.ColorOf(McdaKey.Rec))
        };
        double total = items.Sum(i => i.Item1);
        if (total <= 0) return;

        var rr = Gfx.RoundRect(bar, bar.Height / 2);
        var prevClip = g.Clip;
        g.SetClip(rr);
        int x = bar.X;
        foreach (var (v, c) in items)
        {
            int w = (int)(bar.Width * v / total);
            if (w <= 0) continue;
            using var b = new SolidBrush(c);
            g.FillRectangle(b, x, bar.Y, w, bar.Height);
            x += w;
        }
        g.Clip = prevClip;
        rr.Dispose();
    }

    internal static void DrawMedal(Graphics g, int x, int y, int size, Color color, int number)
    {
        using var b = new SolidBrush(color);
        g.FillEllipse(b, x, y, size, size);
        using var p = new Pen(WithAlpha(Color.White, 120), 1.6f);
        g.DrawEllipse(p, x + 1, y + 1, size - 2, size - 2);
        Gfx.String(g, number.ToString(), SmallBd, Color.White, new Rectangle(x, y - 1, size, size), StringAlignment.Center, StringAlignment.Center);
    }
}

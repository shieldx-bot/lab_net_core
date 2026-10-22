using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Data;
using EPU.Research.UI.WinForms.Services;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// MÀN HÌNH 6 — Bảng Xếp Hạng Năng Lực Nghiên Cứu &amp; Đóng Góp Học Thuật (MCDA)
/// (screen_06_mcda_ranking_leaderboard). Ghép 5 khối custom-paint theo thiết kế
/// HTML mẫu: header tác vụ, thanh bộ lọc 4 chiều, Live Sensitivity Sandbox với
/// 5 thanh trượt trọng số (tái tính toán thời gian thực), Podium Top 3 và bảng
/// xếp hạng chi tiết đa tiêu chí có lọc/sắp xếp/phân trang.
/// Nghiệp vụ tham chiếu: FR-RANK-01..05, QĐ 412/QĐ-ĐHĐL, FR-REPORT-02 (xuất BXH).
/// Modal phân rã điểm (screen_06b) mở từ nút query_stats của từng dòng hoặc
/// click trực tiếp lên thẻ Podium.
/// </summary>
public class RankingControl : UserControl, INavigatable
{
    private readonly EpuPanel _scroll = new() { AutoScroll = true, BackColor = Surface };
    private readonly RankingHeaderBlock _header = new();
    private readonly RankingFilterBar _filters = new();
    private readonly SensitivitySandboxCard _sandbox = new();
    private readonly PodiumBlock _podium = new();
    private readonly RankingTableBlock _table = new();

    private readonly List<RankingEntry> _entries;
    private McdaWeights _weights = McdaWeights.Council;

    /// <summary>Gợi ý trạng thái cho StatusBar của HomeForm.</summary>
    public event EventHandler<string>? StatusHint;

    /// <summary>Yêu cầu mở hồ sơ nhà khoa học (Màn hình 7) từ Podium/bảng xếp hạng.</summary>
    public event Action<RankingEntry>? ProfileRequested;

    public RankingControl()
    {
        Dock = DockStyle.Fill;
        BackColor = Surface;
        DoubleBuffered = true;
        Font = Body;

        _entries = DemoRankingData.BuildEntries();
        McdaEngine.Recompute(_entries, _weights);

        BuildLayout();
        WireEvents();
        RefreshData();
    }

    private void BuildLayout()
    {
        _scroll.Dock = DockStyle.Fill;
        _scroll.Controls.Add(_table);
        _scroll.Controls.Add(_podium);
        _scroll.Controls.Add(_sandbox);
        _scroll.Controls.Add(_filters);
        _scroll.Controls.Add(_header);
        Controls.Add(_scroll);
    }

    private void WireEvents()
    {
        // ----- Header -----
        _header.Hint += h => StatusHint?.Invoke(this, h);
        _header.SandboxToggled += on =>
        {
            _sandbox.Visible = on;
            Reflow();
        };
        _header.FormulaClicked += () => StatusHint?.Invoke(this,
            "Công thức QĐ 412: Score_MCDA = α·S_quant + β·S_qual + γ·S_cit + δ·S_role + ε·S_rec với Σw = 1.00");
        _header.ExportClicked += () => StatusHint?.Invoke(this,
            "Xuất Báo cáo BXH (Excel/PDF) — FR-REPORT-02: tổng hợp theo đơn vị & chu kỳ đánh giá");

        // ----- Bộ lọc -----
        _filters.Hint += h => StatusHint?.Invoke(this, h);
        _filters.FiltersChanged += () => { RefreshData(); Reflow(); };

        // ----- Sandbox -----
        _sandbox.Hint += h => StatusHint?.Invoke(this, h);
        _sandbox.WeightsChanged += w =>
        {
            _weights = w;
            RefreshData();
        };
        _sandbox.SaveScenarioClicked += () => StatusHint?.Invoke(this,
            "Kịch bản mô phỏng đã lưu vào Local Cache — có thể khôi phục bằng \"Mặc định Hội đồng\" để so sánh");

        // ----- Podium -----
        _podium.Hint += h => StatusHint?.Invoke(this, h);
        _podium.BreakdownRequested += OpenBreakdown;

        // ----- Bảng chi tiết -----
        _table.Hint += h => StatusHint?.Invoke(this, h);
        _table.BreakdownRequested += OpenBreakdown;
        _table.ProfileRequested += e => StatusHint?.Invoke(this,
            $"Hồ sơ nhà khoa học: {e.Name} • {e.EmployeeId} • ORCID {e.Orcid} — FR-USER-03");
        _table.ProfileRequested += e => ProfileRequested?.Invoke(e);
        _table.ExportRowRequested += ExportScoreSheetPdf;
        _table.LayoutInvalidated += Reflow;

        _scroll.Resize += (_, _) => Reflow();
        Resize += (_, _) => Reflow();
    }

    /// <summary>
    /// Áp dụng bộ lọc (đơn vị / đối tượng / lĩnh vực) lên danh sách gốc,
    /// tái tính điểm theo trọng số hiện hành và nạp vào Podium + Bảng.
    /// </summary>
    private void RefreshData()
    {
        McdaEngine.Recompute(_entries, _weights);

        var unit = _filters.SelectedUnit;
        var subject = _filters.SelectedSubject;
        var field = _filters.SelectedField;

        IEnumerable<RankingEntry> q = _entries;
        if (unit != DemoRankingData.Units[0])
            q = q.Where(e => MatchUnit(e.Department, unit));
        if (subject == DemoRankingData.Subjects[1]) q = q.Where(e => !e.IsStudent);
        else if (subject == DemoRankingData.Subjects[2]) q = q.Where(e => e.IsStudent);
        if (field != DemoRankingData.Fields[0])
            q = q.Where(e => string.Equals(e.Field, field, StringComparison.Ordinal));

        var view = q.ToList();

        var top3 = view.OrderByDescending(e => e.SandboxScore)
                       .ThenBy(e => e.Name, McdaEngine.VietnameseName)
                       .Take(3).ToList();
        if (top3.Count > 0)
        {
            _podium.SetData(
                top3[0],
                top3.Count > 1 ? top3[1] : top3[0],
                top3.Count > 2 ? top3[2] : top3[0]);
        }

        _table.SetData(view, _weights);
    }

    /// <summary>Đối chiếu tên đơn vị lọc với tên khoa của hồ sơ (CNTT ↔ Công nghệ Thông tin).</summary>
    private static bool MatchUnit(string department, string unit)
    {
        if (string.Equals(department, unit, StringComparison.OrdinalIgnoreCase)) return true;
        if (department.Contains(unit, StringComparison.OrdinalIgnoreCase)) return true;
        if (unit.Contains(department, StringComparison.OrdinalIgnoreCase)) return true;

        bool unitIsIT = unit.Contains("Công nghệ Thông tin", StringComparison.OrdinalIgnoreCase);
        bool deptIsIT = department.Contains("Công nghệ Thông tin", StringComparison.OrdinalIgnoreCase)
                     || department.Contains("CNTT", StringComparison.OrdinalIgnoreCase);
        return unitIsIT && deptIsIT;
    }

    /// <summary>Mở modal Bảng giải trình điểm MCDA (screen_06b) cho một hồ sơ.</summary>
    private void OpenBreakdown(RankingEntry entry)
    {
        var model = new ScoreBreakdownModel
        {
            Entry = entry,
            Weights = _weights,
            Evidence = DemoRankingData.BuildEvidence(entry)
        };
        using var dlg = new ScoreBreakdownDialog(model);
        dlg.Hint += h => StatusHint?.Invoke(this, h);
        dlg.ShowDialog(FindForm());
    }

    /// <summary>
    /// Xuất Phiếu điểm MCDA PDF & ký số SHA-256 (FR-REPORT-02) — EpuPdfExporter:
    /// định danh, 5 tiêu chí chuẩn hóa × trọng số hiện hành, bảng công trình đối soát.
    /// </summary>
    private void ExportScoreSheetPdf(RankingEntry entry)
    {
        using var dlg = new SaveFileDialog
        {
            Filter = "Tài liệu PDF (*.pdf)|*.pdf",
            FileName = $"EPU_ScoreSheet_{entry.EmployeeId}.pdf",
            Title = "Xuất Phiếu điểm MCDA (ký số SHA-256)"
        };
        if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;

        try
        {
            var w = _weights.Normalized;
            var sections = new List<PdfSection>
            {
                new()
                {
                    Heading = "1. Định danh",
                    Fields = new[]
                    {
                        ("Họ và tên:", entry.Name),
                        ("Đơn vị:", entry.Department),
                        ("Mã nhân sự:", entry.EmployeeId),
                        ("ORCID:", string.IsNullOrEmpty(entry.Orcid) ? "—" : entry.Orcid),
                        ("Hạng chính thức QĐ 412:", $"#{entry.OfficialRank}"),
                        ("Hạng Sandbox (trọng số hiện hành):", $"#{entry.SandboxRank}"),
                        ("Điểm MCDA:", entry.SandboxScore.ToString("0.00"))
                    }
                },
                new()
                {
                    Heading = "2. Phân rã 5 tiêu chí (S i × trọng số)",
                    Fields = new[]
                    {
                        ("α • Số lượng (S_quant):", $"{entry.Norm.Quant:0.00} × {w.Quant:0.00} = {w.Quant * entry.Norm.Quant:0.00} pt"),
                        ("β • Chất lượng (S_qual):", $"{entry.Norm.Qual:0.00} × {w.Qual:0.00} = {w.Qual * entry.Norm.Qual:0.00} pt"),
                        ("γ • Trích dẫn (S_cit):", $"{entry.Norm.Cit:0.00} × {w.Cit:0.00} = {w.Cit * entry.Norm.Cit:0.00} pt"),
                        ("δ • Vai trò tác giả (S_role):", $"{entry.Norm.Role:0.00} × {w.Role:0.00} = {w.Role * entry.Norm.Role:0.00} pt"),
                        ("ε • Tính mới (S_rec):", $"{entry.Norm.Rec:0.00} × {w.Rec:0.00} = {w.Rec * entry.Norm.Rec:0.00} pt"),
                        ("Hệ số kiểm toán:", entry.AuditFactor.ToString("0.00000"))
                    }
                },
                new()
                {
                    Heading = "3. Bảng công trình đối soát minh chứng",
                    Fields = DemoRankingData.BuildEvidence(entry).Select(ev =>
                        ($"[{ev.Code}] {Cut(ev.Title, 66)}:",
                         $"{ev.Source} {ev.Year} • {ev.QuartileDetail} • {ev.Role} • {ev.CreditPercent}% • {ev.Points:0.00} pt"))
                        .ToArray()
                }
            };

            var result = EpuPdfExporter.Export(dlg.FileName,
                "EPU Research Hub — Phiếu điểm MCDA", entry.Name,
                $"Phiếu điểm {entry.Name} ({entry.EmployeeId}) — trọng số α{w.Quant:0.00} β{w.Qual:0.00} γ{w.Cit:0.00} δ{w.Role:0.00} ε{w.Rec:0.00}",
                sections, footerNote: "Phiếu điểm xuất theo QĐ 412/QĐ-ĐHĐL — FR-RANK-04/05, đối soát bằng chuỗi ký số SHA-256.");

            StatusHint?.Invoke(this,
                $"Đã xuất Phiếu điểm: {result.FilePath} ({result.Pages} trang) — chuỗi ký số {result.Sha256[..16]}…");
        }
        catch (Exception ex)
        {
            StatusHint?.Invoke(this, $"Lỗi xuất Phiếu điểm PDF: {ex.Message}");
        }
    }

    private static string Cut(string s, int max) => s.Length <= max ? s : s[..max] + "…";

    // ------------------------------------------------------------------
    // Bố cục responsive (giống PublicationEditorControl)
    // ------------------------------------------------------------------
    private void Reflow()
    {
        if (!_scroll.Visible || _scroll.ClientSize.Width <= 0) return;

        int w = _scroll.ClientSize.Width;
        int cw = Math.Max(1180, Math.Min(1480, w - 2 * ContentPad));
        int x = ContentPad + Math.Max(0, (w - 2 * ContentPad - cw) / 2);
        int y = 12;
        int gap = 16;

        _header.Location = new Point(x, y);
        _header.Size = new Size(cw, _header.NeededHeight(cw));
        y += _header.Height + gap;

        _filters.Location = new Point(x, y);
        _filters.Size = new Size(cw, 62);
        _filters.Reflow(cw);
        y += _filters.Height + gap;

        if (_sandbox.Visible)
        {
            _sandbox.Location = new Point(x, y);
            _sandbox.Size = new Size(cw, _sandbox.NeededHeight(cw));
            _sandbox.Reflow(cw);
            y += _sandbox.Height + gap;
        }

        _podium.Location = new Point(x, y);
        _podium.Size = new Size(cw, 236);
        y += _podium.Height + gap;

        _table.Location = new Point(x, y);
        _table.Size = new Size(cw, _table.NeededHeight(cw));
        _table.Reflow(cw);
        y += _table.Height + 24;
    }

    // ------------------------------------------------------------------
    // INavigatable
    // ------------------------------------------------------------------
    public void OnNavigatedTo(object? parameter = null)
    {
        Reflow();
        switch (parameter)
        {
            case string s when !string.IsNullOrWhiteSpace(s):
                StatusHint?.Invoke(this, $"Bảng xếp hạng MCDA — ngữ cảnh điều hướng: \"{Truncate(s, 60)}\" (FR-RANK-01)");
                break;
            case Guid g:
                StatusHint?.Invoke(this, $"Bảng xếp hạng MCDA — tham chiếu hồ sơ {g:N} (FR-RANK-01)");
                break;
            default:
                StatusHint?.Invoke(this,
                    "Bảng xếp hạng MCDA toàn trường — kéo trượt Sandbox để khảo sát độ nhạy, bấm query_stats để xem giải trình điểm (FR-RANK-01..05)");
                break;
        }
    }

    public void OnNavigatedFrom()
    {
        // Rời màn: giữ nguyên kịch bản Sandbox để quay lại tiếp tục khảo sát
    }

    private static string Truncate(string s, int max)
        => s.Length <= max ? s : s[..max] + "…";
}

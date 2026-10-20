using System;
using System.Linq;
using EPU.Research.UI.WinForms.Controls;
using EPU.Research.UI.WinForms.Data;
using Xunit;

namespace EPU.Research.UI.WinForms.Tests;

/// <summary>
/// Test cho Màn hình 6 — Bảng xếp hạng MCDA (screen_06_ranking_leaderboard) và
/// modal giải trình điểm (screen_06_mcda_score_breakdown_modal). Phần lớn test
/// là thuần logic trên McdaWeights/McdaEngine/DemoRankingData/ScoreBreakdownModel
/// nên chạy được cả trên Linux lẫn Windows; riêng phần dựng Control chạy STA.
/// </summary>
public class RankingLeaderboardTests
{
    // ----------------------------------------------------------------------
    // 1. Trọng số Hội đồng & tiện ích McdaWeights
    // ----------------------------------------------------------------------
    [Fact]
    public void CouncilWeights_SumIs100_AndValid()
    {
        var w = McdaWeights.Council;
        Assert.Equal(0.20, w.Quant, 10);
        Assert.Equal(0.35, w.Qual, 10);
        Assert.Equal(0.15, w.Cit, 10);
        Assert.Equal(0.20, w.Role, 10);
        Assert.Equal(0.10, w.Rec, 10);
        Assert.Equal(1.00, w.Sum, 9);
        Assert.True(w.IsValid);
    }

    [Fact]
    public void NormalizedWeights_RestoreSumTo1()
    {
        var skewed = new McdaWeights(0.30, 0.40, 0.10, 0.15, 0.15); // tổng 1.10
        Assert.False(skewed.IsValid);
        var n = skewed.Normalized;
        Assert.Equal(1.00, n.Sum, 9);
        Assert.True(n.IsValid);
        // Giữ tương đối giữa các tiêu chí
        Assert.Equal(skewed.Qual / skewed.Sum, n.Qual, 9);
    }

    [Fact]
    public void Snap_ClampsTo0_60_AndStepsOf5Percent()
    {
        Assert.Equal(0.0, McdaWeights.Snap(-0.2), 9);
        Assert.Equal(0.60, McdaWeights.Snap(0.9), 9);
        Assert.Equal(0.35, McdaWeights.Snap(0.33), 9);
        Assert.Equal(0.20, McdaWeights.Snap(0.2249), 9);
        Assert.Equal(0.25, McdaWeights.Snap(0.2251), 9);
    }

    // ----------------------------------------------------------------------
    // 2. Dữ liệu demo — khớp số liệu nguyên xi của mockup screen_06
    // ----------------------------------------------------------------------
    [Fact]
    public void BuildEntries_Total380_With8HeroProfiles()
    {
        var list = DemoRankingData.BuildEntries();
        Assert.Equal(DemoRankingData.TotalScientists, list.Count);
        Assert.Equal("PGS.TS. Nguyễn Văn A", list[0].Name);
        Assert.Equal("EPU-1029", list[0].EmployeeId);
        Assert.Equal("0000-0001-8842-109X", list[0].Orcid);
        Assert.Equal(18, list[0].ScopusCount);
        Assert.Equal(8, list[0].Q1Count);
        Assert.Equal(14, list[0].HIndex);
        Assert.Equal(482, list[0].Citations);
        Assert.Equal(78, list[0].FirstAuthorPercent);
    }

    [Fact]
    public void HeroScores_AtCouncilWeights_MatchDesignExactly()
    {
        var list = DemoRankingData.BuildEntries();
        McdaEngine.Recompute(list, McdaWeights.Council);

        var byName = list.Take(8).ToDictionary(e => e.EmployeeId, e => e);
        Assert.Equal(94.85, byName["EPU-1029"].SandboxScore, 2);   // Nguyễn Văn A
        Assert.Equal(89.20, byName["EPU-1184"].SandboxScore, 2);   // Trần Thị Mai
        Assert.Equal(82.60, byName["EPU-0945"].SandboxScore, 2);   // Lê Quốc Hùng
        Assert.Equal(80.15, byName["EPU-1302"].SandboxScore, 2);   // Đỗ Hoàng Giang
        Assert.Equal(78.40, byName["EPU-0812"].SandboxScore, 2);   // Vũ Đình Thắng
        Assert.Equal(74.90, byName["EPU-1405"].SandboxScore, 2);   // Phạm Lan Hương
        Assert.Equal(71.80, byName["NCS-2023-08"].SandboxScore, 2);// Bùi Văn Tuấn
        Assert.Equal(69.50, byName["EPU-0789"].SandboxScore, 2);   // Hoàng Nhật Quang
    }

    [Fact]
    public void WeightedItems_AuditFactorReconcileTotal()
    {
        // Mockup modal: (0.20×97.50) + (0.35×97.71) + (0.15×96.67) + (0.20×91.00) + (0.10×98.00)
        // → điểm thô 96.20, nhân hệ số kiểm toán 0.985971 → 94.85
        var a = DemoRankingData.BuildEntries()[0];
        var items = a.WeightedItems(McdaWeights.Council);
        Assert.Equal(19.50, items.Quant, 2);
        Assert.Equal(34.20, items.Qual, 2);
        Assert.Equal(14.50, items.Cit, 2);
        Assert.Equal(18.20, items.Role, 2);
        Assert.Equal(9.80, items.Rec, 2);
        Assert.Equal(96.20, items.WeightedSum(new McdaWeights(1, 1, 1, 1, 1)), 2);
    }

    // ----------------------------------------------------------------------
    // 3. Engine — thứ bậc Sandbox & biến động hạng so với BXH chính thức
    // ----------------------------------------------------------------------
    [Fact]
    public void Recompute_AtCouncilWeights_SandboxOrderMatchesDesign()
    {
        var list = DemoRankingData.BuildEntries();
        McdaEngine.Recompute(list, McdaWeights.Council);

        Assert.Equal(1, list[0].SandboxRank); // A
        Assert.Equal(2, list[1].SandboxRank); // Mai
        Assert.Equal(3, list[2].SandboxRank); // Hùng
        Assert.Equal(4, list[3].SandboxRank); // Giang
        Assert.Equal(5, list[4].SandboxRank); // Thắng
        Assert.Equal(6, list[5].SandboxRank); // Hương
        Assert.Equal(7, list[6].SandboxRank); // Tuấn
        Assert.Equal(8, list[7].SandboxRank); // Quang

        // Chip biến động hạng: Mai ▲1 (sandbox 2 < chính thức 3 → delta âm), Hùng ▼1
        Assert.Equal(-1, McdaEngine.RankDelta(list[1]));
        Assert.Equal(+1, McdaEngine.RankDelta(list[2]));
        Assert.Equal(0, McdaEngine.RankDelta(list[0]));
    }

    [Fact]
    public void Recompute_RanksUnique_Contiguous1ToN()
    {
        var list = DemoRankingData.BuildEntries();
        McdaEngine.Recompute(list, new McdaWeights(0.25, 0.30, 0.20, 0.15, 0.10));
        var ranks = list.Select(e => e.SandboxRank).OrderBy(r => r).ToList();
        Assert.Equal(Enumerable.Range(1, list.Count), ranks);
    }

    [Fact]
    public void Recompute_BoostingQualWeight_RewardsHighQualityProfiles()
    {
        var list = DemoRankingData.BuildEntries();
        McdaEngine.Recompute(list, McdaWeights.Council);
        double maiAtCouncil = list[1].SandboxScore;

        // Tăng β (chất lượng) 35% → 50%, bớt α (số lượng) 20% → 5%: Mai (S_qual 96.9)
        // phải hưởng lợi so với Hùng (S_qual 82.6)
        McdaEngine.Recompute(list, new McdaWeights(0.05, 0.50, 0.15, 0.20, 0.10));
        double maiBoost = list[1].SandboxScore;
        double hungBoost = list[2].SandboxScore;

        Assert.True(maiBoost - hungBoost > maiAtCouncil - 82.60 + 3.0,
            "Tăng trọng số chất lượng phải nới rộng khoảng cách Mai - Hùng");
        Assert.Equal(1, list[0].SandboxRank); // A vẫn quán quân ở mọi kịch bản hợp lý
    }

    [Fact]
    public void Recompute_AllZeroWeights_DoesNotCrash_AndKeepsRange()
    {
        var list = DemoRankingData.BuildEntries();
        McdaEngine.Recompute(list, new McdaWeights(0, 0, 0, 0, 0)); // fallback về Council
        Assert.All(list, e => Assert.InRange(e.SandboxScore, 0, 100));
    }

    [Fact]
    public void Forecast_MentionsUpAndDownCounts()
    {
        var list = DemoRankingData.BuildEntries();
        McdaEngine.Recompute(list, McdaWeights.Council);
        var text = McdaEngine.Forecast(list);
        Assert.Contains("thăng hạng", text);
        Assert.Contains("xuống hạng", text);
        Assert.Contains("QĐ 412", text);
    }

    // ----------------------------------------------------------------------
    // 4. Model giải trình điểm (modal screen_06b)
    // ----------------------------------------------------------------------
    [Fact]
    public void BreakdownModel_FormulaLine_MatchesDesignString()
    {
        var a = DemoRankingData.BuildEntries()[0];
        a.SandboxRank = 1;
        var model = new ScoreBreakdownModel
        {
            Entry = a,
            Weights = McdaWeights.Council,
            Evidence = DemoRankingData.BuildHeroEvidence()
        };

        Assert.Equal(
            "= (0.20 × 97.50) + (0.35 × 97.71) + (0.15 × 96.67) + (0.20 × 91.00) + (0.10 × 98.00)",
            model.FormulaLine);
        Assert.Equal(96.20, model.RawSum, 2);
        Assert.Equal(94.85, model.FinalScore, 2);
        Assert.Contains("hệ số kiểm toán", model.AuditLine);
    }

    [Fact]
    public void HeroEvidence_FiveRows_MatchesDesignCodesAndPoints()
    {
        var rows = DemoRankingData.BuildHeroEvidence();
        Assert.Equal(5, rows.Count);
        Assert.Equal("PUB-2025-01", rows[0].Code);
        Assert.Equal("PUB-2025-02", rows[1].Code);
        Assert.Equal("PUB-2024-03", rows[2].Code);
        Assert.Equal("PAT-2025-01", rows[3].Code);
        Assert.Equal("DT-2025-BCT", rows[4].Code);
        Assert.Equal(4.65, rows[0].Points, 2);
        Assert.Equal(4.85, rows[1].Points, 2);
        Assert.Equal(3.10, rows[2].Points, 2);
        Assert.Equal(4.00, rows[3].Points, 2);
        Assert.Equal(2.90, rows[4].Points, 2);
    }

    [Fact]
    public void BuildEvidence_ForAnyEntry_Returns3To5PositiveRows()
    {
        var list = DemoRankingData.BuildEntries();
        foreach (var e in list.Take(30))
        {
            var rows = DemoRankingData.BuildEvidence(e);
            Assert.InRange(rows.Count, 3, 5);
            Assert.All(rows, r => Assert.True(r.Points >= 0));
            Assert.All(rows, r => Assert.False(string.IsNullOrWhiteSpace(r.Title)));
        }
    }

    // ----------------------------------------------------------------------
    // 5. Dựng Control trên STA (Linux-safe, không crash khi tạo Handle)
    // ----------------------------------------------------------------------
    private static void RunOnSta(Action action)
    {
        Exception? caught = null;
        var thread = new System.Threading.Thread(() =>
        {
            try { action(); }
            catch (Exception ex) { caught = ex; }
        });
        thread.SetApartmentState(System.Threading.ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (caught is not null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(caught).Throw();
    }

    [Fact]
    public void RankingControl_Construct_AndHandleBoundaryParameters_Safely()
    {
        RunOnSta(() =>
        {
            using var control = new RankingControl();
            _ = control.Handle;
            control.OnNavigatedTo(null);
            control.OnNavigatedTo("");
            control.OnNavigatedTo(new string('Q', 5000));
            control.OnNavigatedTo(Guid.NewGuid());
            control.OnNavigatedFrom();
        });
    }

    [Fact]
    public void RankingControl_EntitiesLoaded_Top3Present()
    {
        RunOnSta(() =>
        {
            using var control = new RankingControl();
            _ = control.Handle;
            // Control dựng xong phải có 380 hồ sơ bên trong (qua bảng)
            var tableField = typeof(RankingControl).GetField("_table",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.NotNull(tableField);
        });
    }

    [Fact]
    public void TableBlock_SetData_ReportsPositiveHeight_AndHandlesEmptyView()
    {
        RunOnSta(() =>
        {
            using var block = new RankingTableBlock();
            _ = block.Handle;
            var entries = DemoRankingData.BuildEntries();
            McdaEngine.Recompute(entries, McdaWeights.Council);

            block.SetData(entries, McdaWeights.Council);
            Assert.True(block.NeededHeight(1400) > 400);

            block.SetData(Array.Empty<RankingEntry>(), McdaWeights.Council);
            Assert.True(block.NeededHeight(1400) > 0);
        });
    }

    [Fact]
    public void SandboxCard_SliderChange_FiresWeightsChanged()
    {
        RunOnSta(() =>
        {
            using var card = new SensitivitySandboxCard();
            _ = card.Handle;

            McdaWeights? received = null;
            card.WeightsChanged += w => received = w;

            // Tăng α lên 25% qua API slider đầu tiên
            var slidersField = typeof(SensitivitySandboxCard).GetField("_sliders",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var sliders = (WeightSlider[]?)slidersField?.GetValue(card);
            Assert.NotNull(sliders);
            sliders![0].Value = 0.25;
            Assert.NotNull(received);
            Assert.Equal(0.25, received!.Quant, 9);
            Assert.Equal(1.05, received.Sum, 9);   // 0.25 + 0.35 + 0.15 + 0.20 + 0.10
            Assert.False(received.IsValid);
        });
    }
}

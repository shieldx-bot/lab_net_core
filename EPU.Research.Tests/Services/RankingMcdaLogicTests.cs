using System;
using System.Linq;
using EPU.Research.UI.WinForms.Data;
using Xunit;

namespace EPU.Research.Tests.Services;

/// <summary>
/// Test logic thuần cho Màn hình 6 — Bảng xếp hạng MCDA (screen_06). File nguồn
/// RankingData.cs được link trực tiếp từ project WinForms (chỉ dùng System +
/// System.Drawing.Color) nên bộ test này chạy được cả trên Linux lẫn Windows.
/// Các test dựng Control (STA) đặt tại EPU.Research.UI.WinForms.Tests.
/// </summary>
public class RankingMcdaLogicTests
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
    public void Item_ByKey_ReturnsMatchingComponent()
    {
        var w = McdaWeights.Council;
        Assert.Equal(w.Quant, w.Item(McdaKey.Quant), 10);
        Assert.Equal(w.Qual, w.Item(McdaKey.Qual), 10);
        Assert.Equal(w.Cit, w.Item(McdaKey.Cit), 10);
        Assert.Equal(w.Role, w.Item(McdaKey.Role), 10);
        Assert.Equal(w.Rec, w.Item(McdaKey.Rec), 10);
    }

    [Fact]
    public void NormalizedWeights_RestoreSumTo1()
    {
        var skewed = new McdaWeights(0.30, 0.40, 0.10, 0.15, 0.15); // tổng 1.10
        Assert.False(skewed.IsValid);
        var n = skewed.Normalized;
        Assert.Equal(1.00, n.Sum, 9);
        Assert.True(n.IsValid);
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
    public void QChips_AreConsistentWithScopusCount_ForAllEntries()
    {
        var list = DemoRankingData.BuildEntries();
        Assert.All(list, e =>
            Assert.Equal(e.ScopusCount, e.Q1Count + e.Q2Count + e.Q3Count + e.Q4Count));
    }

    [Fact]
    public void HeroScores_AtCouncilWeights_MatchDesignExactly()
    {
        var list = DemoRankingData.BuildEntries();
        McdaEngine.Recompute(list, McdaWeights.Council);

        var byId = list.Take(8).ToDictionary(e => e.EmployeeId, e => e);
        Assert.Equal(94.85, byId["EPU-1029"].SandboxScore, 2);    // PGS.TS. Nguyễn Văn A
        Assert.Equal(89.20, byId["EPU-1184"].SandboxScore, 2);    // TS. Trần Thị Mai
        Assert.Equal(82.60, byId["EPU-0945"].SandboxScore, 2);    // PGS.TS. Lê Quốc Hùng
        Assert.Equal(80.15, byId["EPU-1302"].SandboxScore, 2);    // TS. Đỗ Hoàng Giang
        Assert.Equal(78.40, byId["EPU-0812"].SandboxScore, 2);    // PGS.TS. Vũ Đình Thắng
        Assert.Equal(74.90, byId["EPU-1405"].SandboxScore, 2);    // TS. Phạm Lan Hương
        Assert.Equal(71.80, byId["NCS-2023-08"].SandboxScore, 2); // ThS. Bùi Văn Tuấn (NCS)
        Assert.Equal(69.50, byId["EPU-0789"].SandboxScore, 2);    // PGS.TS. Hoàng Nhật Quang
    }

    [Fact]
    public void WeightedItems_AuditFactorReconcileTotal()
    {
        // Mockup modal: (0.20×97.50)+(0.35×97.71)+(0.15×96.67)+(0.20×91.00)+(0.10×98.00)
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

        // Chip biến động: Mai sandbox 2 < chính thức 3 → delta âm (thăng hạng ▲)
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
    public void Recompute_FillersNeverOvertakeHeroQuang_AtCouncilWeights()
    {
        // Bảo đảm bộ sinh 372 hồ sơ không lấn vùng 8 hồ sơ nòng cốt
        var list = DemoRankingData.BuildEntries();
        McdaEngine.Recompute(list, McdaWeights.Council);
        Assert.Equal(8, list[7].SandboxRank);
        Assert.All(list.Skip(8), e => Assert.True(e.SandboxScore < 69.50,
            $"Hồ sơ mô phỏng {e.Name} ({e.SandboxScore:0.00}) vượt hồ sơ hạng 8 của thiết kế"));
    }

    [Fact]
    public void Recompute_BoostingQualWeight_RewardsHighQualityProfiles()
    {
        var list = DemoRankingData.BuildEntries();
        McdaEngine.Recompute(list, McdaWeights.Council);
        double maiAtCouncil = list[1].SandboxScore;

        // β 35%→50% (lấy từ γ 15%→5% và δ 20%→15%): Mai (S_qual 96.9, hơn Hùng 14.3 điểm)
        // hưởng lợi khi trọng số chất lượng tăng; Hùng chỉ hơn Mai ở S_cit (+4.7)
        McdaEngine.Recompute(list, new McdaWeights(0.20, 0.50, 0.05, 0.15, 0.10));
        double maiBoost = list[1].SandboxScore;
        double hungBoost = list[2].SandboxScore;

        Assert.True(maiBoost - hungBoost > maiAtCouncil - 82.60 + 1.5,
            "Tăng trọng số chất lượng phải nới rộng khoảng cách Mai - Hùng");
        Assert.Equal(1, list[0].SandboxRank); // A vẫn quán quân
    }

    [Fact]
    public void Recompute_AllZeroWeights_DoesNotCrash_AndKeepsRange()
    {
        var list = DemoRankingData.BuildEntries();
        McdaEngine.Recompute(list, new McdaWeights(0, 0, 0, 0, 0)); // fallback Normalized → Council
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
    public void BreakdownModel_NonAuditedEntry_SumMatchesFinal()
    {
        var mai = DemoRankingData.BuildEntries()[1];
        mai.SandboxRank = 2;
        var model = new ScoreBreakdownModel
        {
            Entry = mai,
            Weights = McdaWeights.Council,
            Evidence = DemoRankingData.BuildEvidence(mai)
        };
        Assert.Equal(1.0, mai.AuditFactor, 9);
        Assert.Equal(model.RawSum, model.FinalScore, 2);
        Assert.Contains("không phát sinh hiệu chỉnh", model.AuditLine);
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
        Assert.All(rows, r => Assert.False(string.IsNullOrWhiteSpace(r.Status)));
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
}

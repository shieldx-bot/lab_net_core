using System;
using System.Collections.Generic;
using System.Linq;

namespace EPU.Research.UI.WinForms.Data;

// ============================================================================
//  MÔ HÌNH MCDA — Màn hình 6 (screen_06_mcda_ranking_leaderboard)
//  Công thức QĐ 412/QĐ-ĐHĐL:  Score = (α·S_quant + β·S_qual + γ·S_cit +
//                                   δ·S_role + ε·S_rec) × hệ số kiểm toán
//  Trọng số Hội đồng:         α=20%  β=35%  γ=15%  δ=20%  ε=10%  (Σ=1.00)
// ============================================================================

/// <summary>Bộ trọng số 5 tiêu chí MCDA (kiểu record, sửa-an-toàn khi mô phỏng).</summary>
public record McdaWeights(double Quant, double Qual, double Cit, double Role, double Rec)
{
    /// <summary>Trọng số chuẩn Hội đồng ban hành theo QĐ 412/QĐ-ĐHĐL.</summary>
    public static readonly McdaWeights Council = new(0.20, 0.35, 0.15, 0.20, 0.10);

    public double Sum => Quant + Qual + Cit + Role + Rec;

    /// <summary>Lấy trọng số theo khóa tiêu chí (dùng khi dựng slider Sandbox).</summary>
    public double Item(McdaKey k) => k switch
    {
        McdaKey.Quant => Quant,
        McdaKey.Qual => Qual,
        McdaKey.Cit => Cit,
        McdaKey.Role => Role,
        _ => Rec
    };

    /// <summary>Hợp lệ khi tổng trọng số đúng 100% (sai số 1e-9).</summary>
    public bool IsValid => Math.Abs(Sum - 1.0) < 1e-9;

    /// <summary>Chuẩn hóa để tổng bằng 1.00 (dùng khi tổng ≠ 1 vẫn xếp hạng được).</summary>
    public McdaWeights Normalized
    {
        get
        {
            double s = Sum;
            return s <= 0 ? Council : new McdaWeights(Quant / s, Qual / s, Cit / s, Role / s, Rec / s);
        }
    }

    /// <summary>Làm tròn về bội 0.05 (bước trượt 5% của Sandbox).</summary>
    public static double Snap(double w) => Math.Clamp(Math.Round(w / 0.05) * 0.05, 0, 0.60);
}

/// <summary>Kết quả tính điểm 5 tiêu chí thành phần của một nhà khoa học.</summary>
public record McdaBreakdown(double Quant, double Qual, double Cit, double Role, double Rec)
{
    /// <summary>Tổng điểm thô Σ(wᵢ·Sᵢ) theo trọng số w (chưa nhân hệ số kiểm toán).</summary>
    public double WeightedSum(McdaWeights w) => w.Quant * Quant + w.Qual * Qual + w.Cit * Cit + w.Role * Role + w.Rec * Rec;

    public double Item(McdaKey k) => k switch
    {
        McdaKey.Quant => Quant,
        McdaKey.Qual => Qual,
        McdaKey.Cit => Cit,
        McdaKey.Role => Role,
        _ => Rec
    };
}

public enum McdaKey { Quant, Qual, Cit, Role, Rec }

/// <summary>
/// Hồ sơ xếp hạng một nhà khoa học. Các điểm chuẩn hóa Sᵢ (0..100) là thuộc tính
/// cố định của hồ sơ; Sandbox chỉ thay đổi trọng số → điểm tổng và thứ bậc.
/// </summary>
public record RankingEntry
{
    public required string Name { get; init; }
    public required string Department { get; init; }
    public required string EmployeeId { get; init; }
    public string Orcid { get; init; } = "";
    public string Initials { get; init; } = "";
    public bool IsStudent { get; init; }          // NCS & Sinh viên (vd: ThS. Bùi Văn Tuấn (NCS))
    public string? Field { get; init; }           // Lĩnh vực chuyên ngành (bộ lọc)

    // ----- Chỉ số thô hiển thị trong bảng & podium -----
    public int ScopusCount { get; init; }
    public int Q1Count { get; init; }
    public int Q2Count { get; init; }
    public int Q3Count { get; init; }
    public int Q4Count { get; init; }
    public int? HIndex { get; init; }
    public int Citations { get; init; }
    public int FirstAuthorPercent { get; init; }  // % Tác giả 1 / Corresp.
    public int RecentCount { get; init; }          // số bài 2025-26
    public double ScoreTrend { get; init; }        // biến động điểm so với kỳ trước (+1.20)
    public double AuditFactor { get; init; } = 1.0; // hệ số kiểm toán tự động (94.85 = 96.20 × 0.98597)

    // ----- Điểm chuẩn hóa 5 tiêu chí (0..100) -----
    public required McdaBreakdown Norm { get; init; }

    /// <summary>Hạng chính thức công bố theo QĐ 412 (baseline so sánh Sandbox).</summary>
    public required int OfficialRank { get; init; }

    // ----- Trạng thái mô phỏng (do McdaEngine cập nhật) -----
    public int SandboxRank { get; set; }
    public double SandboxScore { get; set; }

    public McdaBreakdown WeightedItems(McdaWeights w) => new(
        w.Quant * Norm.Quant, w.Qual * Norm.Qual, w.Cit * Norm.Cit, w.Role * Norm.Role, w.Rec * Norm.Rec);
}

/// <summary>
/// Engine MCDA: tính điểm tổng theo trọng số, sắp lại thứ bậc và đối chiếu
/// hạng chính thức QĐ 412 → chênh lệch (delta) phục vụ chip ▲/▼ trong UI.
/// </summary>
public static class McdaEngine
{
    /// <summary>So sánh tên theo bảng thứ tự tiếng Việt (Đ đi sau D...).</summary>
    public static readonly StringComparer VietnameseName =
        StringComparer.Create(new System.Globalization.CultureInfo("vi-VN"), ignoreCase: false);

    /// <summary>Tính lại điểm + thứ hạng của toàn bộ danh sách theo trọng số cho trước.</summary>
    public static void Recompute(List<RankingEntry> entries, McdaWeights weights)
    {
        var w = weights.Normalized; // tổng ≠ 1 vẫn xếp được, giữ thang 0..100
        foreach (var e in entries)
            e.SandboxScore = Math.Round(e.AuditFactor * e.Norm.WeightedSum(w), 2, MidpointRounding.AwayFromZero);

        var ordered = entries.OrderByDescending(e => e.SandboxScore)
                             .ThenBy(e => e.Name, VietnameseName)
                             .ToList();
        for (int i = 0; i < ordered.Count; i++)
            ordered[i].SandboxRank = i + 1;
    }

    /// <summary>Chênh lệch hạng Sandbox so với hạng chính thức: âm = thăng hạng (▲).</summary>
    public static int RankDelta(RankingEntry e) => e.SandboxRank - e.OfficialRank;

    /// <summary>Văn bản dự báo biến động mô phỏng (dòng dưới Sandbox).</summary>
    public static string Forecast(List<RankingEntry> entries)
    {
        int up = entries.Count(e => RankDelta(e) < 0);
        int down = entries.Count(e => RankDelta(e) > 0);
        return $"Dự báo biến động mô phỏng: {up} lượt thăng hạng, {down} lượt xuống hạng — " +
               $"{up + down} vị trí đổi thứ tự so với BXH chính thức QĐ 412/QĐ-ĐHĐL.";
    }
}

/// <summary>Dòng dữ liệu đối soát công trình tiêu biểu trong modal phân rã điểm (screen_06b).</summary>
public record EvidenceRow(
    string Code, string Title, string Source, int Year, string Quartile,
    string QuartileDetail, string IfOrFund, string Role, int CreditPercent,
    double Points, string Status)
{
    /// <summary>Màu chip phân vị: Q1 đỏ đô, Q2 navy, sáng chế vàng, đề tài xanh lục.</summary>
    public (System.Drawing.Color Back, System.Drawing.Color Fore) ChipColors => Quartile switch
    {
        "Q1" => (System.Drawing.Color.FromArgb(0xFD, 0xE8, 0xE8), System.Drawing.Color.FromArgb(0x82, 0x1A, 0x1A)),
        "Q2" => (System.Drawing.Color.FromArgb(0xE8, 0xF0, 0xFB), System.Drawing.Color.FromArgb(0x1E, 0x4E, 0x8C)),
        "SÁNG CHẾ" => (System.Drawing.Color.FromArgb(0xFD, 0xF3, 0xD7), System.Drawing.Color.FromArgb(0x8A, 0x62, 0x00)),
        _ => (System.Drawing.Color.FromArgb(0xE7, 0xF6, 0xEC), System.Drawing.Color.FromArgb(0x1C, 0x69, 0x44))
    };
}

/// <summary>Ngữ cảnh giải trình điểm cho modal (screen_06_mcda_score_breakdown_modal).</summary>
public record ScoreBreakdownModel
{
    public required RankingEntry Entry { get; init; }
    public required McdaWeights Weights { get; init; }
    public required IReadOnlyList<EvidenceRow> Evidence { get; init; }
    public string Cycle => "2025 - 2026";

    public McdaBreakdown RawItems => Entry.WeightedItems(Weights);
    public double RawSum => RawItems.WeightedSum(new McdaWeights(1, 1, 1, 1, 1));
    public double FinalScore => Math.Round(Entry.AuditFactor * RawSum, 2, MidpointRounding.AwayFromZero);

    /// <summary>Dòng công thức khớp mockup: (0.20 × 97.50) + (0.35 × 97.71) + ...</summary>
    public string FormulaLine
    {
        get
        {
            static string F(double v) => v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            var w = Weights.Normalized;
            return $"= ({F(w.Quant)} × {F(Entry.Norm.Quant)}) + ({F(w.Qual)} × {F(Entry.Norm.Qual)}) + " +
                   $"({F(w.Cit)} × {F(Entry.Norm.Cit)}) + ({F(w.Role)} × {F(Entry.Norm.Role)}) + ({F(w.Rec)} × {F(Entry.Norm.Rec)})";
        }
    }

    public string AuditLine => Entry.AuditFactor < 1.0
        ? $"Điểm thô {RawSum:0.00} × hệ số kiểm toán tự động {Entry.AuditFactor:0.000} = {FinalScore:0.00}"
        : $"Điểm thô trùng khớp điểm tổng kết ({FinalScore:0.00}) — không phát sinh hiệu chỉnh kiểm toán";
}

// ============================================================================
//  DỮ LIỆU DEMO — 8 hồ sơ nòng cốt khớp nguyên xi mockup + 372 hồ sơ mô phỏng
//  (tổng 380 nhà khoa học, 38 trang × 10 dòng)
// ============================================================================
public static class DemoRankingData
{
    public const int TotalScientists = 380;
    public const string UpdatedAt = "14/08/2026 21:00";
    public const string CycleLabel = "Chu kỳ đánh giá 2025 - 2026";

    public static readonly string[] Years = { "2025 - 2026 (Hiện tại)", "2024 - 2025", "2023 - 2024" };
    public static readonly string[] Units =
    {
        "Toàn trường (Tất cả Khoa/Viện)", "Khoa Hệ thống Điện & Ô tô điện", "Khoa Công nghệ Thông tin",
        "Khoa Tự động hóa", "Khoa Năng lượng Tái tạo", "Khoa Quản lý Năng lượng"
    };
    public static readonly string[] Subjects = { "Tất cả", "Giảng viên", "NCS & Sinh viên" };
    public static readonly string[] Fields =
    {
        "Tất cả chuyên ngành", "Smart Grid & Điều độ tối ưu", "Trí tuệ nhân tạo & Thị giác máy",
        "Năng lượng gió & Mặt trời", "IoT công nghiệp & SCADA"
    };

    /// <summary>8 hồ sơ nòng cốt — số liệu nguyên xi từ thiết kế screen_06.</summary>
    public static List<RankingEntry> BuildEntries()
    {
        var list = new List<RankingEntry>
        {
            new()
            {
                Name = "PGS.TS. Nguyễn Văn A", Department = "Khoa Hệ thống Điện & Ô tô điện",
                EmployeeId = "EPU-1029", Orcid = "0000-0001-8842-109X", Initials = "NA",
                Field = "Smart Grid & Điều độ tối ưu",
                ScopusCount = 18, Q1Count = 8, Q2Count = 6, Q3Count = 3, Q4Count = 1, HIndex = 14,
                Citations = 482, FirstAuthorPercent = 78, RecentCount = 7,
                ScoreTrend = 1.20, AuditFactor = 0.985971,
                Norm = new McdaBreakdown(97.50, 97.714, 96.667, 91.00, 98.00),
                OfficialRank = 1
            },
            new()
            {
                Name = "TS. Trần Thị Mai", Department = "Khoa Công nghệ Thông tin",
                EmployeeId = "EPU-1184", Orcid = "0000-0002-7193-4410", Initials = "TM",
                Field = "Trí tuệ nhân tạo & Thị giác máy",
                ScopusCount = 14, Q1Count = 6, Q2Count = 5, Q3Count = 3, Q4Count = 0, HIndex = 11,
                Citations = 320, FirstAuthorPercent = 65, RecentCount = 5,
                ScoreTrend = 2.15,
                Norm = new McdaBreakdown(89.00, 96.857, 83.333, 80.00, 90.00),
                OfficialRank = 3
            },
            new()
            {
                Name = "PGS.TS. Lê Quốc Hùng", Department = "Khoa Tự động hóa",
                EmployeeId = "EPU-0945", Orcid = "0000-0003-1250-9921", Initials = "LH",
                Field = "IoT công nghiệp & SCADA",
                ScopusCount = 11, Q1Count = 5, Q2Count = 3, Q3Count = 2, Q4Count = 1, HIndex = 12,
                Citations = 295, FirstAuthorPercent = 70, RecentCount = 6,
                ScoreTrend = -0.85,
                Norm = new McdaBreakdown(74.00, 82.571, 88.00, 78.50, 100.00),
                OfficialRank = 2
            },
            new()
            {
                Name = "TS. Đỗ Hoàng Giang", Department = "Khoa Năng lượng Tái tạo",
                EmployeeId = "EPU-1302", Orcid = "0000-0002-4415-3307", Initials = "ĐH",
                Field = "Năng lượng gió & Mặt trời",
                ScopusCount = 12, Q1Count = 5, Q2Count = 4, Q3Count = 2, Q4Count = 1, HIndex = 9,
                Citations = 210, FirstAuthorPercent = 75, RecentCount = 4,
                ScoreTrend = 1.80,
                Norm = new McdaBreakdown(80.00, 79.286, 76.00, 82.50, 85.00),
                OfficialRank = 5
            },
            new()
            {
                Name = "PGS.TS. Vũ Đình Thắng", Department = "Khoa Hệ thống Điện",
                EmployeeId = "EPU-0812", Orcid = "0000-0001-7720-8864", Initials = "VD",
                Field = "Smart Grid & Điều độ tối ưu",
                ScopusCount = 10, Q1Count = 4, Q2Count = 3, Q3Count = 2, Q4Count = 1, HIndex = 10,
                Citations = 240, FirstAuthorPercent = 60, RecentCount = 3,
                ScoreTrend = -0.50,
                Norm = new McdaBreakdown(76.00, 83.714, 78.667, 70.50, 80.00),
                OfficialRank = 4
            },
            new()
            {
                Name = "TS. Phạm Lan Hương", Department = "Khoa Quản lý Năng lượng",
                EmployeeId = "EPU-1405", Orcid = "0000-0003-6621-1148", Initials = "PL",
                Field = "Trí tuệ nhân tạo & Thị giác máy",
                ScopusCount = 9, Q1Count = 3, Q2Count = 4, Q3Count = 2, Q4Count = 0, HIndex = 7,
                Citations = 188, FirstAuthorPercent = 67, RecentCount = 4,
                ScoreTrend = 0.00,
                Norm = new McdaBreakdown(67.50, 80.00, 68.00, 75.00, 82.00),
                OfficialRank = 6
            },
            new()
            {
                Name = "ThS. Bùi Văn Tuấn (NCS)", Department = "Khoa CNTT",
                EmployeeId = "NCS-2023-08", Orcid = "0000-0002-9018-5532", Initials = "BV",
                IsStudent = true, Field = "Trí tuệ nhân tạo & Thị giác máy",
                ScopusCount = 7, Q1Count = 4, Q2Count = 2, Q3Count = 0, Q4Count = 1, HIndex = 5,
                Citations = 98, FirstAuthorPercent = 85, RecentCount = 5,
                ScoreTrend = 1.10,
                Norm = new McdaBreakdown(60.00, 70.00, 58.667, 85.00, 95.00),
                OfficialRank = 8
            },
            new()
            {
                Name = "PGS.TS. Hoàng Nhật Quang", Department = "Khoa Tự động hóa",
                EmployeeId = "EPU-0789", Orcid = "0000-0001-3347-9902", Initials = "HN",
                Field = "IoT công nghiệp & SCADA",
                ScopusCount = 8, Q1Count = 2, Q2Count = 4, Q3Count = 2, Q4Count = 0, HIndex = 8,
                Citations = 162, FirstAuthorPercent = 55, RecentCount = 2,
                ScoreTrend = -1.30,
                Norm = new McdaBreakdown(62.50, 78.571, 62.667, 66.00, 69.00),
                OfficialRank = 7
            }
        };

        list.AddRange(GenerateFiller(list.Count));
        return list;
    }

    /// <summary>
    /// Sinh 372 hồ sơ mô phỏng còn lại (tổng 380) — điểm giảm dần từ 69 → 34,
    /// chỉ số phân bố hợp lý, tái lập được (Random seed cố định) để test ổn định.
    /// </summary>
    private static IEnumerable<RankingEntry> GenerateFiller(int heroCount)
    {
        var rnd = new Random(412); // QĐ 412 :)
        var fams = new[] { "Nguyễn", "Trần", "Lê", "Phạm", "Hoàng", "Vũ", "Đặng", "Bùi", "Đỗ", "Ngô" };
        var mids = new[] { "Văn", "Thị", "Hữu", "Đức", "Minh", "Thanh", "Quang", "Thu", "Hoài", "Gia" };
        var given = new[] { "An", "Bình", "Cường", "Dũng", "Giang", "Hà", "Hải", "Hùng", "Khánh", "Lâm",
                            "Mai", "Nam", "Phong", "Quý", "Sơn", "Thảo", "Trung", "Uyên", "Vỹ", "Yến" };
        var titles = new[] { "TS. ", "ThS. ", "PGS.TS. ", "GS.TS. ", "" };
        var depts = new[]
        {
            "Khoa Hệ thống Điện", "Khoa Công nghệ Thông tin", "Khoa Tự động hóa",
            "Khoa Năng lượng Tái tạo", "Khoa Quản lý Năng lượng", "Khoa Điện tử - Viễn thông",
            "Khoa Kỹ thuật cơ khí", "Khoa Kinh tế & Quản lý"
        };
        var fields = DemoRankingData.Fields.Skip(1).ToArray();

        double score = 68.2;
        for (int i = 0; i < TotalScientists - heroCount; i++)
        {
            string name = titles[rnd.Next(titles.Length)] + fams[rnd.Next(fams.Length)] + " " +
                          mids[rnd.Next(mids.Length)] + " " + given[rnd.Next(given.Length)];
            int scopus = Math.Max(1, (int)(score / 12 + rnd.Next(-1, 2)));
            int q1 = Math.Max(0, scopus * (30 + rnd.Next(0, 25)) / 100);
            int q2 = Math.Max(0, scopus * (25 + rnd.Next(0, 20)) / 100);
            int q3 = Math.Max(0, scopus * (20 + rnd.Next(0, 15)) / 100);
            int q4 = Math.Max(0, scopus - q1 - q2 - q3);
            score = Math.Max(30.0, score - 0.09 - rnd.NextDouble() * 0.03);

            // Điểm chuẩn hóa 5 tiêu chí: đuổi theo điểm mục tiêu (score + offset)
            // với độ lệch (a, b, c) thỏa 0.4a + 0.45b + 0.15c = 0 → điểm MCDA theo
            // trọng số Hội đồng đúng bằng mục tiêu, giữ các hồ sơ filler dưới 69.50
            // (Quang) trong MỌI trường hợp, bất kể jitter.
            double offset = ((i % 9) - 4) * 0.25;      // -1.0 .. +1.0
            double a = (i % 5) - 2;                    // -2 .. +2
            double b = ((i / 5) % 5) - 2;              // -2 .. +2
            double c = -(0.4 * a + 0.45 * b) / 0.15;
            static double N(double target, double dev) => Math.Clamp(target + dev, 5, 99.5);
            var norm = new McdaBreakdown(
                N(score + offset, a),
                N(score + offset, b),
                N(score + offset, c),
                N(score + offset, a),
                N(score + offset, b));

            yield return new RankingEntry
            {
                Name = name.Trim(),
                Department = depts[i % depts.Length],
                EmployeeId = $"EPU-{2100 + i:0000}",
                Orcid = $"0000-000{(i % 5)}-{1000 + i * 7:0000}-{2000 + i * 3:0000}",
                Initials = InitialsOf(name),
                IsStudent = i % 17 == 0,
                Field = fields[i % fields.Length],
                ScopusCount = scopus, Q1Count = q1, Q2Count = q2, Q3Count = q3, Q4Count = q4,
                HIndex = Math.Max(1, scopus / 2),
                Citations = 40 + scopus * 11 + rnd.Next(0, 60),
                FirstAuthorPercent = 40 + rnd.Next(0, 50),
                RecentCount = Math.Max(0, scopus / 3 + rnd.Next(-1, 2)),
                ScoreTrend = Math.Round(rnd.NextDouble() * 3.0 - 1.5, 2),
                Norm = norm,
                // Hạng chính thức = hạng theo trọng số Hội đồng (baseline nhất quán)
                OfficialRank = heroCount + i + 1
            };
        }
    }

    private static string InitialsOf(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 2
            ? string.Concat(parts[^2][0].ToString(), parts[^1][0].ToString()).ToUpperInvariant()
            : name.ToUpperInvariant();
    }

    // ------------------------------------------------------------------
    // 5 hồ sơ nòng cốt của PGS.TS. Nguyễn Văn A — nguyên xi mockup screen_06b
    // ------------------------------------------------------------------
    public static IReadOnlyList<EvidenceRow> BuildHeroEvidence() => new[]
    {
        new EvidenceRow("PUB-2025-01",
            "Deep Learning Framework for Power Grid Fault Diagnosis Under High RES Penetration",
            "IEEE Transactions on Smart Grid • DOI: 10.1109/TSG.2025.04821", 2025, "Q1", "Scopus Q1 (Top 5%)",
            "IF: 4.8", "First & Corresponding", 60, 4.65, "Đã duyệt Cấp 2"),
        new EvidenceRow("PUB-2025-02",
            "Physics-Informed Neural Networks for Real-Time State Estimation in Power Networks",
            "Applied Energy (Elsevier) • DOI: 10.1016/j.apenergy.2025.12284", 2025, "Q1", "Scopus Q1 (Top 2%)",
            "IF: 11.2", "Co-lead Author", 50, 4.85, "Đã duyệt Cấp 2"),
        new EvidenceRow("PUB-2024-03",
            "Optimal Sizing and Siting of Battery Energy Storage in Smart Distribution Feeders",
            "IET Generation, Transmission & Distribution • DOI: 10.1049/iet-gtd.2024.089", 2024, "Q2", "Scopus Q2",
            "IF: 3.8", "Tác giả chính", 70, 3.10, "Đã duyệt Cấp 2"),
        new EvidenceRow("PAT-2025-01",
            "Hệ thống bảo vệ thích nghi và điều khiển phối hợp nguồn phân tán (Bằng Sáng chế VN)",
            "Số cấp bằng: VN-2025-0914-BCT • Cơ quan cấp: Cục Sở hữu Trí tuệ", 2025, "SÁNG CHẾ",
            "Độc quyền Sáng chế", "Cục SHTT", "Tác giả 1", 60, 4.00, "Đã cấp bằng"),
        new EvidenceRow("DT-2025-BCT",
            "Nghiên cứu giải pháp bảo vệ rơle số cho lưới điện phân phối có thâm nhập cao nguồn năng lượng tái tạo",
            "Mã đề tài: BCT-2025-EPU-08 • Kinh phí được duyệt: 850 Triệu VNĐ", 2025, "ĐỀ TÀI",
            "Cấp Bộ Công Thương", "850 Tr", "Chủ nhiệm đề tài", 100, 2.90, "Đang triển khai")
    };

    /// <summary>Sinh 5 hồ sơ nòng cốt cho mọi nhà khoa học (dữ liệu mô phỏng nhất quán).</summary>
    public static IReadOnlyList<EvidenceRow> BuildEvidence(RankingEntry e)
    {
        if (e.Name == "PGS.TS. Nguyễn Văn A") return BuildHeroEvidence();

        var rnd = new Random(e.EmployeeId.GetHashCode(StringComparison.Ordinal));
        var journals = new[]
        {
            ("IEEE Transactions on Power Delivery", "Q1"), ("Applied Energy (Elsevier)", "Q1"),
            ("IET Generation, Transmission & Distribution", "Q2"), ("Energies (MDPI)", "Q2"),
            ("Sustainable Energy Technologies", "Q3"), ("Tạp chí Khoa học & Công nghệ EPU", "ĐỀ TÀI")
        };
        var roles = new[] { "First & Corresponding", "Tác giả chính", "Co-lead Author", "Đồng tác giả" };
        var rows = new List<EvidenceRow>();
        int q1Left = e.Q1Count, q2Left = e.Q2Count, take = Math.Min(4, e.ScopusCount);

        for (int i = 0; i < Math.Max(3, Math.Min(5, take + 1)); i++)
        {
            string quart = q1Left > 0 ? "Q1" : q2Left > 0 ? "Q2" : "Q3";
            if (quart == "Q1") q1Left--; else if (quart == "Q2") q2Left--;
            var (journal, _) = journals[rnd.Next(journals.Length)];
            int year = 2026 - rnd.Next(0, 3);
            double pts = Math.Round(e.SandboxScore / 22 + rnd.NextDouble(), 2);
            rows.Add(new EvidenceRow(
                $"PUB-{year}-{i + 1:00}",
                $"{TitleFor(e, i)} — {journal}",
                $"{journal} • DOI: 10.{1000 + rnd.Next(0, 9000)}/{journal.Length}{year}.{100 + i * 37}",
                year, quart, quart == "Q1" ? "Scopus Q1" : quart == "Q2" ? "Scopus Q2" : "Scopus Q3",
                $"IF: {(1.8 + rnd.NextDouble() * 9).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}",
                roles[rnd.Next(roles.Length)], 40 + rnd.Next(0, 55), pts, "Đã duyệt Cấp 2"));
        }

        // Dòng đề tài/sáng chế cuối
        bool patent = e.Q1Count >= 4;
        rows.Add(new EvidenceRow(
            patent ? $"PAT-{2025}-0{rnd.Next(1, 9)}" : $"DT-2025-{e.EmployeeId[..^3]}",
            patent
                ? $"Hệ thống {TopicFor(e)} (Bằng Sáng chế VN)"
                : $"Nghiên cứu {TopicFor(e).ToLowerInvariant()}",
            patent ? "Số cấp bằng: VN-2025-0{rnd}-BCT • Cục Sở hữu Trí tuệ".Replace("{rnd}", rnd.Next(1000, 9999).ToString())
                   : $"Mã đề tài: BCT-2025-EPU-{rnd.Next(10, 99):00} • Kinh phí được duyệt: {50 + rnd.Next(0, 9) * 100} Triệu VNĐ",
            2025, patent ? "SÁNG CHẾ" : "ĐỀ TÀI",
            patent ? "Độc quyền Sáng chế" : "Cấp Bộ / Cấp Trường",
            patent ? "Cục SHTT" : $"{50 + rnd.Next(0, 9) * 100} Tr",
            patent ? "Tác giả 1" : "Chủ nhiệm đề tài", 60 + rnd.Next(0, 41),
            Math.Round(e.SandboxScore / 30, 2), patent ? "Đã cấp bằng" : "Đang triển khai"));

        return rows.OrderByDescending(r => r.Points).Take(5).ToList();
    }

    private static string TitleFor(RankingEntry e, int i) => e.Field switch
    {
        "Trí tuệ nhân tạo & Thị giác máy" => "Deep Learning Approach for " + new[] { "Load Forecasting", "Fault Diagnosis", "Energy Theft Detection" }[i % 3],
        "Smart Grid & Điều độ tối ưu" => "Optimal Dispatch of " + new[] { "Microgrid Clusters", "Virtual Power Plants", "Demand Response Aggregators" }[i % 3],
        "Năng lượng gió & Mặt trời" => "Probabilistic Modeling of " + new[] { "Wind Farm Output", "PV Ramp Events", "Hybrid RES Parks" }[i % 3],
        "IoT công nghiệp & SCADA" => "Secure SCADA Gateway for " + new[] { "Substation Automation", "PMU Data Streams", "Edge Telemetry" }[i % 3],
        _ => "Integrated Assessment of " + new[] { "Energy Markets", "Tariff Policies", "Grid Investments" }[i % 3]
    };

    private static string TopicFor(RankingEntry e) => e.Field switch
    {
        "Trí tuệ nhân tạo & Thị giác máy" => "hệ thống chẩn đoán sự cố lưới điện bằng học sâu",
        "Smart Grid & Điều độ tối ưu" => "điều độ tối ưu lưới điện phân phối thông minh",
        "Năng lượng gió & Mặt trời" => "dự báo công suất nguồn tái tạo phân tán",
        "IoT công nghiệp & SCADA" => "cổng kết nối SCADA an toàn cho trạm biến áp",
        _ => "mô hình định giá năng lượng dài hạn"
    };
}

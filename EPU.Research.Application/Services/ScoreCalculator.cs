using EPU.Research.Application.DTOs;
using EPU.Research.Domain.Entities;
using EPU.Research.Domain.Enums;

namespace EPU.Research.Application.Services;

/// <summary>Kết quả tính điểm của một cá nhân kèm breakdown từng ấn phẩm (FR-RANK-04 minh bạch).</summary>
public sealed class ScoreBreakdown
{
    public required Guid UserId { get; init; }
    public decimal TotalScore { get; init; }
    public decimal ScoreQuantity { get; init; }
    public decimal ScoreQuality { get; init; }
    public decimal ScoreCitation { get; init; }
    public decimal ScoreRole { get; init; }
    public decimal ScoreRecency { get; init; }
    public int ApprovedPublicationCount { get; init; }
    public IReadOnlyList<ContributionRow> Contributions { get; init; } = Array.Empty<ContributionRow>();
}

/// <summary>Đóng góp thô (chưa nhân trọng số) của một ấn phẩm vào điểm cá nhân.</summary>
public sealed record ContributionRow(
    Guid PubId, string Title, int PublicationYear, VenueQuartile? VenueQuartile,
    int CitationCount, int AuthorOrder, bool IsCorresponding,
    decimal QualityPoint, decimal RolePoint, decimal RecencyPoint);

/// <summary>
/// BỘ TÍNH ĐIỂM MCDA (Multiple-Criteria Decision Analysis) — Mục 5 SRS.
/// </summary>
/// <remarks>
/// CÔNG THỨC TỔNG (mọi thành phần chuẩn hóa thang 0..100):
///     Total = α·Quantity + β·Quality + γ·Citation + δ·Role + ε·Recency
/// với α β γ δ ε là trọng số cấu hình được (FR-RANK-01), TỔNG TRỌNG SỐ = 1.0.
///
/// 5 tiêu chí thành phần (giá trị mặc định — nhóm lựa chọn trọng số đều 0.2):
///   1. Quantity (α): min(100, QuantityScorePerPublication × N)          — điểm mỗi ấn phẩm, trần 100.
///   2. Quality  (β): trung bình hệ số chất lượng của các ấn phẩm
///                    (Q1=100, Q2=75, Q3=50, Q4=25, NA=10; thiếu quartile → bảng hệ số theo loại).
///   3. Citation (γ): min(100, CitationScorePerCitation × tổng trích dẫn) — trần 100.
///   4. Role     (δ): trung bình điểm vai trò từng bản ghi authorship:
///                    tác giả thứ 1 = 100; thứ 2 = 70; còn lại = 50; corresponding +10 (trần 100).
///   5. Recency  (ε): trung bình điểm gần đây của các ấn phẩm:
///                    điểm = 100 × (1 − tuổi/W), tuổi = năm hiện tại − năm XB; tuổi ≥ W → 0.
/// </remarks>
public static class ScoreCalculator
{
    /// <summary>
    /// Tính điểm cho MỘT người dùng từ dữ liệu đã nạp sẵn trong bộ nhớ
    /// (thiết kế pure function: không I/O → cực nhanh, dễ test — phục vụ ngân sách 50 ms).
    /// </summary>
    /// <param name="params">Tham số thuật toán (đã validate tổng trọng số = 1.0).</param>
    /// <param name="user">Người dùng đang tính.</param>
    /// <param name="approvedAuthorships">Bản ghi authorship của người dùng trên ấn phẩm ĐÃ CÔNG BỐ.</param>
    /// <param name="publicationsById">Tra cứu nhanh ấn phẩm theo id (tránh vòng lặp lồng O(n²)).</param>
    /// <param name="currentYear">Năm hiện tại (bơm từ TimeProvider để test được).</param>
    public static ScoreBreakdown CalculateForUser(
        AlgorithmParamsDto @params,
        User user,
        IReadOnlyList<Authorship> approvedAuthorships,
        IReadOnlyDictionary<Guid, Publication> publicationsById,
        int currentYear)
    {
        var contributions = new List<ContributionRow>(approvedAuthorships.Count);

        decimal qualitySum = 0m, roleSum = 0m, recencySum = 0m;
        int totalCitations = 0;

        // ===== Duyệt từng bản ghi tác giả — mỗi lần lặp O(1) nhờ tra cứu theo từ điển =====
        foreach (var authorship in approvedAuthorships)
        {
            var publication = publicationsById.GetValueOrDefault(authorship.PubId);
            if (publication is null)
            {
                continue; // dữ liệu thiếu — bỏ qua an toàn (không làm vỡ luồng tính điểm)
            }

            // Tiêu chí β: hệ số chất lượng của ấn phẩm
            var qualityPoint = QualityPointOf(@params, publication);

            // Tiêu chí δ: điểm vai trò của bản ghi authorship này
            var rolePoint = RolePointOf(@params, authorship);

            // Tiêu chí ε: điểm gần đây của ấn phẩm
            var recencyPoint = RecencyPointOf(@params, publication.PublicationYear, currentYear);

            qualitySum += qualityPoint;
            roleSum += rolePoint;
            recencySum += recencyPoint;
            totalCitations += publication.CitationCount;

            contributions.Add(new ContributionRow(
                publication.PubId, publication.Title, publication.PublicationYear,
                publication.VenueQuartile, publication.CitationCount,
                authorship.AuthorOrder, authorship.IsCorresponding,
                qualityPoint, rolePoint, recencyPoint));
        }

        var approvedCount = contributions.Count;

        // ===== Chuẩn hóa 5 tiêu chí về thang 0..100 =====
        var quantityScore = Math.Min(100m, @params.QuantityScorePerPublication * approvedCount);

        var qualityScore = approvedCount == 0 ? 0m : Math.Round(qualitySum / approvedCount, 2, MidpointRounding.AwayFromZero);

        var citationScore = Math.Min(100m, @params.CitationScorePerCitation * totalCitations);

        var roleScore = approvedCount == 0 ? 0m : Math.Round(roleSum / approvedCount, 2, MidpointRounding.AwayFromZero);

        var recencyScore = approvedCount == 0 ? 0m : Math.Round(recencySum / approvedCount, 2, MidpointRounding.AwayFromZero);

        // ===== Tổng điểm = Σ trọng số × thành phần (tổng trọng số = 1.0 → tổng điểm ∈ [0, 100]) =====
        var w = @params.Weights;
        var totalScore = Math.Round(
            w.Alpha * quantityScore + w.Beta * qualityScore + w.Gamma * citationScore +
            w.Delta * roleScore + w.Epsilon * recencyScore,
            2, MidpointRounding.AwayFromZero);

        return new ScoreBreakdown
        {
            UserId = user.UserId,
            TotalScore = totalScore,
            ScoreQuantity = Math.Round(quantityScore, 2, MidpointRounding.AwayFromZero),
            ScoreQuality = qualityScore,
            ScoreCitation = Math.Round(citationScore, 2, MidpointRounding.AwayFromZero),
            ScoreRole = roleScore,
            ScoreRecency = recencyScore,
            ApprovedPublicationCount = approvedCount,
            Contributions = contributions
        };
    }

    /// <summary>Điểm chất lượng của một ấn phẩm: ưu tiên quartile, thiếu thì tra bảng theo loại ấn phẩm.</summary>
    public static decimal QualityPointOf(AlgorithmParamsDto @params, Publication publication)
    {
        // Quartile là chỉ số trực tiếp về chất lượng tạp chí (Mục 10 SRS: Q1..Q4)
        if (publication.VenueQuartile.HasValue)
        {
            return @params.QualityMapQuartile.ValueOf(publication.VenueQuartile.Value);
        }

        // Ấn phẩm không có quartile (sách, luận văn...) → tra bảng hệ số theo loại (FR-RANK-01)
        var pubTypeDb = pubTypeKey(publication.PubType);
        return @params.QualityMapPubType.GetValueOrDefault(pubTypeDb, 10m);
    }

    /// <summary>Điểm vai trò của một bản ghi authorship: thứ tự tác giả + bonus corresponding (giới hạn 100).</summary>
    public static decimal RolePointOf(AlgorithmParamsDto @params, Authorship authorship)
    {
        var basePoint = authorship.AuthorOrder switch
        {
            1 => @params.RoleScoreFirstAuthor,
            2 => @params.RoleScoreSecondAuthor,
            _ => @params.RoleScoreOtherAuthor
        };

        if (authorship.IsCorresponding)
        {
            basePoint += @params.RoleScoreCorrespondingBonus;
        }

        return Math.Min(100m, basePoint);
    }

    /// <summary>
    /// Điểm gần đây theo cửa sổ thời gian W năm (FR-RANK-01): tuyến tính giảm từ 100 → 0.
    /// </summary>
    public static decimal RecencyPointOf(AlgorithmParamsDto @params, int publicationYear, int currentYear)
    {
        var age = currentYear - publicationYear;
        if (age <= 0)
        {
            return 100m; // ấn phẩm năm nay hoặc tương lai (≤ hiện tại + 1 theo Mục 6.2) → điểm đầy đủ
        }

        var window = @params.RecencyWindowYears;
        if (age >= window)
        {
            return 0m;
        }

        return Math.Round(100m * (1m - (decimal)age / window), 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>Chuyển enum loại ấn phẩm về khóa JSON trong bảng hệ số (đặt private — chi tiết nội bộ).</summary>
    private static string pubTypeKey(PublicationType type) => type switch
    {
        PublicationType.JournalArticle => "journal_article",
        PublicationType.ConferencePaper => "conference_paper",
        PublicationType.Book => "book",
        PublicationType.BookChapter => "book_chapter",
        PublicationType.Thesis => "thesis",
        _ => "technical_report"
    };
}

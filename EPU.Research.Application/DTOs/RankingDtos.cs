using EPU.Research.Domain.Enums;

namespace EPU.Research.Application.DTOs;

/// <summary>Bộ lọc bảng xếp hạng — FR-RANK-03 (theo đơn vị/khoa, vai trò, lĩnh vực).</summary>
public sealed record RankingFilterDto(
    Guid? DepartmentId = null,
    UserRole? Role = null,
    string? FieldKeyword = null,
    int Top = 0);

/// <summary>
/// Một dòng trong bảng xếp hạng — FR-RANK-03: thứ hạng, tên, đơn vị, tổng điểm,
/// các điểm thành phần (số lượng, chất lượng, trích dẫn, vai trò, gần đây).
/// </summary>
public sealed record RankingRowDto(
    int Rank,
    Guid UserId,
    string FullName,
    string? DepartmentName,
    UserRole Role,
    decimal TotalScore,
    decimal ScoreQuantity,
    decimal ScoreQuality,
    decimal ScoreCitation,
    decimal ScoreRole,
    decimal ScoreRecency,
    DateTime CalculatedAt);

/// <summary>Đóng góp của một ấn phẩm vào điểm của cá nhân — FR-RANK-04 (minh bạch cách tính).</summary>
public sealed record PublicationContributionDto(
    Guid PubId,
    string Title,
    int PublicationYear,
    VenueQuartile? VenueQuartile,
    int CitationCount,
    int AuthorOrder,
    bool IsCorresponding,
    decimal QualityPoint,
    decimal RolePoint,
    decimal RecencyPoint);

/// <summary>
/// Điểm chi tiết cá nhân — FR-RANK-04: tổng điểm + thành phần + danh sách ấn phẩm đóng góp.
/// </summary>
public sealed record ScoreDetailDto(
    Guid UserId,
    string FullName,
    DateTime CalculatedAt,
    decimal TotalScore,
    decimal ScoreQuantity,
    decimal ScoreQuality,
    decimal ScoreCitation,
    decimal ScoreRole,
    decimal ScoreRecency,
    int ApprovedPublicationCount,
    IReadOnlyList<PublicationContributionDto> Contributions);

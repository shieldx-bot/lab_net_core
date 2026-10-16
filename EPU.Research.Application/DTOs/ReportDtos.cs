namespace EPU.Research.Application.DTOs;

/// <summary>Báo cáo tổng quan — FR-REPORT-01.</summary>
public sealed record ReportOverviewDto(
    int TotalPublishedPublications,
    int TotalAuthors,
    IReadOnlyList<CountByYearDto> PublicationsByYear,
    IReadOnlyList<CountByTypeDto> PublicationsByType,
    IReadOnlyList<CountByDepartmentDto> PublicationsByDepartment,
    IReadOnlyList<TopAuthorDto> TopAuthors);

public sealed record CountByYearDto(int Year, int Count);

public sealed record CountByTypeDto(string PubType, int Count);

public sealed record CountByDepartmentDto(Guid? DepartmentId, string DepartmentName, int Count);

public sealed record TopAuthorDto(Guid UserId, string FullName, string? DepartmentName, int PublicationCount, int TotalCitations);

/// <summary>Báo cáo cá nhân — FR-REPORT-02 (danh sách ấn phẩm, H-index, i10-index, điểm, so sánh đơn vị).</summary>
public sealed record PersonalReportDto(
    Guid UserId,
    string FullName,
    int PublicationCount,
    int TotalCitations,
    int HIndex,
    int I10Index,
    decimal TotalScore,
    decimal UnitAverageScore,
    IReadOnlyList<PublicationBriefDto> Publications);

/// <summary>Ấn phẩm rút gọn phục vụ báo cáo/xuất dữ liệu.</summary>
public sealed record PublicationBriefDto(
    Guid PubId,
    string Title,
    string VenueName,
    int PublicationYear,
    VenueQuartileDto? Quartile,
    int CitationCount,
    string AuthorsBrief);

/// <summary>Quartile dạng chuỗi để serialize CSV/JSON/BibTeX dễ đọc.</summary>
public sealed record VenueQuartileDto(string Code);

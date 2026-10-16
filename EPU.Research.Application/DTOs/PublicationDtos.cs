using EPU.Research.Domain.Enums;

namespace EPU.Research.Application.DTOs;

/// <summary>Bản ghi tác giả khi nhập liệu (FR-PUB-01: thứ tự, vai trò CRediT, tác giả liên hệ).</summary>
public sealed record AuthorInputDto(Guid UserId, int AuthorOrder, bool IsCorresponding, string[]? CreditRoles = null);

/// <summary>Tác giả hiển thị ở màn chi tiết (FR-PUB-06: vai trò + thứ tự).</summary>
public sealed record AuthorDisplayDto(Guid UserId, string FullName, int AuthorOrder, bool IsCorresponding, string[]? CreditRoles);

/// <summary>Yêu cầu thêm mới ấn phẩm — FR-PUB-01 (đầu vào bắt buộc + tùy chọn).</summary>
public sealed record PublicationCreateRequest(
    string Title,
    PublicationType PubType,
    string VenueName,
    VenueType VenueType,
    int PublicationYear,
    IReadOnlyList<AuthorInputDto> Authors,
    string? TitleEn = null,
    string? Abstract = null,
    string[]? Keywords = null,
    VenueQuartile? VenueQuartile = null,
    decimal? ImpactFactor = null,
    string? Volume = null,
    string? Issue = null,
    string? Pages = null,
    string? Doi = null,
    string? Issn = null,
    string? Isbn = null,
    string? Url = null);

/// <summary>Yêu cầu chỉnh sửa ấn phẩm — FR-PUB-03 (trường giống Create).</summary>
public sealed record PublicationUpdateRequest(
    string Title,
    PublicationType PubType,
    string VenueName,
    VenueType VenueType,
    int PublicationYear,
    IReadOnlyList<AuthorInputDto> Authors,
    string? TitleEn = null,
    string? Abstract = null,
    string[]? Keywords = null,
    VenueQuartile? VenueQuartile = null,
    decimal? ImpactFactor = null,
    string? Volume = null,
    string? Issue = null,
    string? Pages = null,
    string? Doi = null,
    string? Issn = null,
    string? Isbn = null,
    string? Url = null);

/// <summary>Yêu cầu phê duyệt — FR-PUB-02 (chấp nhận/từ chối + lý do nếu từ chối).</summary>
public sealed record ApprovePublicationRequest(bool Accept, string? ReasonIfRejected = null);

/// <summary>Bộ lọc tìm kiếm ấn phẩm — FR-PUB-05 (từ khóa, loại, năm, lĩnh vực, tạp chí, tác giả).</summary>
public sealed record PublicationSearchFilter(
    string? Keyword = null,
    string? AuthorName = null,
    string? VenueNameKeyword = null,
    string? FieldKeyword = null,
    PublicationType? PubType = null,
    VenueType? VenueType = null,
    VenueQuartile? VenueQuartile = null,
    int? YearFrom = null,
    int? YearTo = null,
    bool IncludeUnpublished = false,
    PublicationSortBy SortBy = PublicationSortBy.Relevance,
    int Page = 1,
    int PageSize = 20);

/// <summary>Dòng tóm tắt kết quả tìm kiếm (Mục 7.1: tiêu đề, tác giả, tạp chí, năm, loại, trích dẫn).</summary>
public sealed record PublicationSummaryDto(
    Guid PubId,
    string Title,
    PublicationType PubType,
    string VenueName,
    VenueQuartile? VenueQuartile,
    int PublicationYear,
    int CitationCount,
    PublicationStatus Status,
    string AuthorsBrief);

/// <summary>Chi tiết đầy đủ một ấn phẩm — FR-PUB-06 (metadata + tác giả + trích dẫn + DOI/URL).</summary>
public sealed record PublicationDetailResponse(
    Guid PubId,
    string Title,
    string? TitleEn,
    string? Abstract,
    string[]? Keywords,
    PublicationType PubType,
    string VenueName,
    VenueType VenueType,
    VenueQuartile? VenueQuartile,
    decimal? ImpactFactor,
    int PublicationYear,
    string? Volume,
    string? Issue,
    string? Pages,
    string? Doi,
    string? Issn,
    string? Isbn,
    string? Url,
    int CitationCount,
    DateTime? CitationUpdatedAt,
    PublicationStatus Status,
    string? RejectionReason,
    Guid CreatedBy,
    string CreatorName,
    IReadOnlyList<AuthorDisplayDto> Authors);

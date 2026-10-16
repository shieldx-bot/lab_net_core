namespace EPU.Research.Application.DTOs;

/// <summary>
/// Metadata chuẩn hóa lấy từ dịch vụ ngoài (Crossref — FR-PUB-07/FR-INT-01, OpenAlex — FR-INT-02).
/// Dùng để điền sẵn form nhập ấn phẩm cho người dùng xác nhận.
/// </summary>
public sealed record ExternalMetadataDto(
    string Title,
    string? VenueName,
    int? PublicationYear,
    string? Volume,
    string? Issue,
    string? Pages,
    string? Doi,
    string? Issn,
    IReadOnlyList<string> Authors,
    int? CitationCount = null);

namespace EPU.Research.Application.Exceptions;

/// <summary>Ấn phẩm trùng lặp (DOI) — FR-PUB-01 (Ngoại lệ) + policy.md Mục 7.</summary>
public sealed class DuplicatePublicationException : ResearchSystemException
{
    public DuplicatePublicationException(string doi)
        : base($"Ấn phẩm trùng lặp với DOI: {doi}") { }
}

/// <summary>Không tìm thấy ấn phẩm.</summary>
public sealed class PublicationNotFoundException : ResearchSystemException
{
    public PublicationNotFoundException(Guid pubId)
        : base($"Không tìm thấy ấn phẩm với id: {pubId}") { }
}

/// <summary>Lỗi gọi dịch vụ ngoài (Crossref/OpenAlex) — Mục 8.1/8.2 SRS.</summary>
public sealed class ExternalServiceException : ResearchSystemException
{
    public ExternalServiceException(string message) : base(message) { }

    public ExternalServiceException(string message, Exception innerException) : base(message, innerException) { }

    /// <summary>Thông báo chuẩn theo Mục 8.1: DOI không tồn tại (404).</summary>
    public static ExternalServiceException InvalidDoi() =>
        new("DOI không hợp lệ hoặc không tồn tại trong hệ thống Crossref.");

    /// <summary>Thông báo chuẩn theo Mục 8.1: API timeout 5 giây / không kết nối được.</summary>
    public static ExternalServiceException CrossrefUnreachable(Exception inner) =>
        new("Không thể kết nối đến Crossref. Vui lòng thử lại sau.", inner);
}

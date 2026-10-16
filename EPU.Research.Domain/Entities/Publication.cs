using EPU.Research.Domain.Enums;
using EPU.Research.Domain.Exceptions;

namespace EPU.Research.Domain.Entities;

/// <summary>
/// Ấn phẩm khoa học — Mục 6.1 bảng publications SRS.
/// Chứa hành vi state machine (policy.md Mục 5): mọi chuyển trạng thái
/// phải đi qua các phương thức nghiệp vụ, không set Status trực tiếp.
/// </summary>
public class Publication
{
    /// <summary>PK — định danh ấn phẩm (UUID), sinh phía ứng dụng.</summary>
    public Guid PubId { get; set; } = Guid.NewGuid();

    /// <summary>Tiêu đề (NOT NULL).</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Tiêu đề tiếng Anh.</summary>
    public string? TitleEn { get; set; }

    /// <summary>Tóm tắt.</summary>
    public string? Abstract { get; set; }

    /// <summary>Từ khóa — lưu CSDL dạng mảng JSON (map từ TEXT[] của SRS).</summary>
    public string[]? Keywords { get; set; }

    /// <summary>Loại ấn phẩm (NOT NULL).</summary>
    public PublicationType PubType { get; set; }

    /// <summary>Tên tạp chí/NXB/Hội nghị (NOT NULL).</summary>
    public string VenueName { get; set; } = string.Empty;

    /// <summary>Loại nơi xuất bản (NOT NULL).</summary>
    public VenueType VenueType { get; set; }

    /// <summary>Xếp hạng tạp chí Q1..Q4/NA (NULL nếu không áp dụng).</summary>
    public VenueQuartile? VenueQuartile { get; set; }

    /// <summary>Hệ số ảnh hưởng Impact Factor.</summary>
    public decimal? ImpactFactor { get; set; }

    /// <summary>Năm xuất bản — ràng buộc: ≤ năm hiện tại + 1 (Mục 6.2 SRS).</summary>
    public int PublicationYear { get; set; }

    /// <summary>Tập.</summary>
    public string? Volume { get; set; }

    /// <summary>Số.</summary>
    public string? Issue { get; set; }

    /// <summary>Trang.</summary>
    public string? Pages { get; set; }

    /// <summary>DOI — UNIQUE (chỉ so khớp giữa các bản ghi có DOI), định dạng regex Mục 6.2.</summary>
    public string? Doi { get; set; }

    /// <summary>Mã ISSN.</summary>
    public string? Issn { get; set; }

    /// <summary>Mã ISBN.</summary>
    public string? Isbn { get; set; }

    /// <summary>URL trực tuyến.</summary>
    public string? Url { get; set; }

    /// <summary>Số lần trích dẫn — không được âm (Mục 6.2 SRS).</summary>
    public int CitationCount { get; set; }

    /// <summary>Thời điểm cập nhật trích dẫn gần nhất.</summary>
    public DateTime? CitationUpdatedAt { get; set; }

    /// <summary>
    /// Trạng thái vòng đời. Private set — chỉ đổi qua phương thức nghiệp vụ
    /// (state machine tường minh theo policy.md Mục 5).
    /// </summary>
    public PublicationStatus Status { get; private set; } = PublicationStatus.Pending;

    /// <summary>Lý do từ chối (bắt buộc khi Reject — FR-PUB-02).</summary>
    public string? RejectionReason { get; set; }

    /// <summary>FK users — người nhập ấn phẩm.</summary>
    public Guid CreatedBy { get; set; }

    /// <summary>Thời điểm tạo.</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Thời điểm cập nhật.</summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Phê duyệt công bố (FR-PUB-02): Pending → Published.
    /// </summary>
    public void Approve()
    {
        EnsurePending("phê duyệt");
        Status = PublicationStatus.Published;
        RejectionReason = null;
    }

    /// <summary>
    /// Từ chối công bố (FR-PUB-02): Pending → Rejected, bắt buộc ghi chú lý do.
    /// </summary>
    public void Reject(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Phải ghi rõ lý do khi từ chối ấn phẩm (FR-PUB-02).", nameof(reason));
        }

        EnsurePending("từ chối");
        Status = PublicationStatus.Rejected;
        RejectionReason = reason.Trim();
    }

    /// <summary>
    /// Xóa mềm (FR-PUB-04): chỉ đánh dấu trạng thái Deleted, không DELETE vật lý.
    /// Chỉ cho phép xóa khi ấn phẩm đang chờ phê duyệt (điều kiện FR-PUB-04).
    /// </summary>
    public void MarkDeleted()
    {
        EnsurePending("xóa mềm");
        Status = PublicationStatus.Deleted;
    }

    /// <summary>
    /// Khôi phục dữ liệu metadata từ biểu mẫu chỉnh sửa — KHÔNG đụng vào Status.
    /// Dùng cho FR-PUB-03 (chỉnh sửa nội dung, giữ nguyên vòng đời).
    /// </summary>
    public void UpdateMetadata(Publication source)
    {
        Title = source.Title;
        TitleEn = source.TitleEn;
        Abstract = source.Abstract;
        Keywords = source.Keywords;
        PubType = source.PubType;
        VenueName = source.VenueName;
        VenueType = source.VenueType;
        VenueQuartile = source.VenueQuartile;
        ImpactFactor = source.ImpactFactor;
        PublicationYear = source.PublicationYear;
        Volume = source.Volume;
        Issue = source.Issue;
        Pages = source.Pages;
        Doi = source.Doi;
        Issn = source.Issn;
        Isbn = source.Isbn;
        Url = source.Url;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Cho phép repository tái tạo đối tượng từ dữ liệu CSDL (hydration)
    /// mà không phá vỡ tính đóng gói của state machine với code nghiệp vụ.
    /// </summary>
    public void SetStatusFromPersistence(PublicationStatus status) => Status = status;

    private void EnsurePending(string action)
    {
        if (Status != PublicationStatus.Pending)
        {
            throw new InvalidStateTransitionException(Status.ToString());
        }
    }
}

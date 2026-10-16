using EPU.Research.Domain.Entities;
using EPU.Research.Domain.Enums;

namespace EPU.Research.Infrastructure.Repositories;

/// <summary>
/// Kho dữ liệu ấn phẩm — FR-PUB-01..08. Toàn bộ truy vấn dùng Parameterized Query
/// (Mục 4.2 SRS). Bộ lọc sắp xếp dùng whitelist cố định (không nối chuỗi từ input).
/// </summary>
public interface IPublicationRepository
{
    /// <summary>
    /// Thêm ấn phẩm + danh sách tác giả trong MỘT giao dịch (transaction — Câu 48 ACID):
    /// đảm bảo không có ấn phẩm thiếu tác giả (Mục 6.2: tổng tác giả ≥ 1).
    /// </summary>
    Task<Guid> AddWithAuthorshipsAsync(Publication publication, IReadOnlyList<Authorship> authorships,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Cập nhật metadata + thay mới danh sách tác giả trong MỘT giao dịch (FR-PUB-03).
    /// </summary>
    Task UpdateCoreWithAuthorshipsAsync(Publication publication, IReadOnlyList<Authorship> authorships,
        CancellationToken cancellationToken = default);

    /// <summary>Tìm ấn phẩm theo khóa chính.</summary>
    Task<Publication?> FindByIdAsync(Guid pubId, CancellationToken cancellationToken = default);

    /// <summary>Tìm ấn phẩm theo DOI (kiểm tra trùng lặp — FR-PUB-01).</summary>
    Task<Publication?> FindByDoiAsync(string doi, CancellationToken cancellationToken = default);

    /// <summary>Đổi trạng thái + lý do từ chối (state machine — FR-PUB-02/04). Trả về số dòng ảnh hưởng.</summary>
    Task<int> UpdateStatusAsync(Guid pubId, PublicationStatus status, string? rejectionReason,
        CancellationToken cancellationToken = default);

    /// <summary>Cập nhật số trích dẫn (FR-INT-02).</summary>
    Task UpdateCitationCountAsync(Guid pubId, int citationCount, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tìm kiếm + lọc + phân trang (FR-PUB-05): 20 kết quả/trang, phân trang tại CSDL bằng
    /// OFFSET...FETCH (Câu 49). Chỉ nhận danh sách trạng thái đã được tầng BLL kiểm soát.
    /// </summary>
    Task<(IReadOnlyList<PublicationSearchRow> Items, int TotalCount)> SearchAsync(PublicationSearchCriteria criteria,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Tra cứu ấn phẩm trong kho dữ liệu lớn (FR-PUB-08): top N theo mức liên quan
    /// (Q1 → Q4, rồi số trích dẫn giảm dần).
    /// </summary>
    Task<IReadOnlyList<Publication>> SearchExternalAsync(string keyword, int take,
        CancellationToken cancellationToken = default);

    /// <summary>Toàn bộ ấn phẩm đã công bố (batch tính điểm — FR-RANK-02, quy mô lab ≤ vài nghìn bản ghi).</summary>
    Task<IReadOnlyList<Publication>> GetAllApprovedAsync(CancellationToken cancellationToken = default);
}

/// <summary>Dòng kết quả tìm kiếm kèm chuỗi tên tác giả gộp sẵn (tránh N+1 truy vấn — tối ưu hiệu năng).</summary>
public sealed class PublicationSearchRow
{
    public Publication Publication { get; init; } = new();

    /// <summary>"Nguyen Van A, Tran Thi B" theo thứ tự tác giả (Mục 7.1 SRS).</summary>
    public string AuthorsBrief { get; init; } = string.Empty;
}

/// <summary>
/// Tiêu chí tìm kiếm ấn phẩm (dạng đã chuẩn hóa từ PublicationSearchFilter ở tầng Application).
/// Mọi giá trị chuỗi chỉ được đặt vào SQL qua tham số; ORDER BY chỉ dùng whitelist.
/// </summary>
public sealed class PublicationSearchCriteria
{
    /// <summary>Từ khóa tra cứu trong tiêu đề/tóm tắt (LIKE toàn văn đơn giản).</summary>
    public string? Keyword { get; init; }

    /// <summary>Từ khóa trong tên tác giả.</summary>
    public string? AuthorName { get; init; }

    /// <summary>Từ khóa trong tên tạp chí/NXB/hội nghị.</summary>
    public string? VenueNameKeyword { get; init; }

    /// <summary>Từ khóa trong danh sách từ khóa/lĩnh vực (cột keywords).</summary>
    public string? FieldKeyword { get; init; }

    /// <summary>Loại ấn phẩm.</summary>
    public PublicationType? PubType { get; init; }

    /// <summary>Loại nơi xuất bản.</summary>
    public VenueType? VenueType { get; init; }

    /// <summary>Xếp hạng tạp chí.</summary>
    public VenueQuartile? VenueQuartile { get; init; }

    /// <summary>Năm xuất bản từ.</summary>
    public int? YearFrom { get; init; }

    /// <summary>Năm xuất bản đến.</summary>
    public int? YearTo { get; init; }

    /// <summary>Trạng thái cho phép hiển thị (tầng BLL quyết định theo quyền — FR-USER-04).</summary>
    public IReadOnlyList<PublicationStatus> Statuses { get; init; } = new[] { PublicationStatus.Published };

    /// <summary>Kiểu sắp xếp (whitelist — FR-PUB-05).</summary>
    public PublicationSortBy SortBy { get; init; } = PublicationSortBy.Relevance;

    /// <summary>Trang hiện tại (bắt đầu từ 1).</summary>
    public int Page { get; init; } = 1;

    /// <summary>Số dòng mỗi trang — mặc định 20 theo FR-PUB-05.</summary>
    public int PageSize { get; init; } = 20;
}

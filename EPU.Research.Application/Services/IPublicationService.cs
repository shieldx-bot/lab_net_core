using EPU.Research.Application.DTOs;
using EPU.Research.Domain.Entities;

namespace EPU.Research.Application.Services;

/// <summary>Nghiệp vụ ấn phẩm — FR-PUB-01..08 + FR-PUB-07/FR-INT-01/02 (tích hợp DOI).</summary>
public interface IPublicationService
{
    /// <summary>Thêm mới ấn phẩm (FR-PUB-01): lưu ở trạng thái chờ phê duyệt.</summary>
    Task<PublicationDetailResponse> CreateAsync(Guid actorId, PublicationCreateRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Chỉnh sửa ấn phẩm (FR-PUB-03): theo điều kiện quyền và trạng thái.</summary>
    Task<PublicationDetailResponse> UpdateAsync(Guid actorId, Guid pubId, PublicationUpdateRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Phê duyệt / từ chối (FR-PUB-02): chỉ Admin hoặc Quản lý khoa học.</summary>
    Task<PublicationDetailResponse> ApproveAsync(Guid actorId, Guid pubId, ApprovePublicationRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Xóa mềm (FR-PUB-04): đánh dấu trạng thái Deleted, không xóa vật lý.</summary>
    Task SoftDeleteAsync(Guid actorId, Guid pubId, CancellationToken cancellationToken = default);

    /// <summary>Chi tiết ấn phẩm (FR-PUB-06): toàn bộ metadata + danh sách tác giả.</summary>
    Task<PublicationDetailResponse> GetByIdAsync(Guid pubId, CancellationToken cancellationToken = default);

    /// <summary>Tìm kiếm + lọc + phân trang (FR-PUB-05): 20 kết quả/trang.</summary>
    Task<PagedResult<PublicationSummaryDto>> SearchAsync(Guid? actorId, PublicationSearchFilter filter,
        CancellationToken cancellationToken = default);

    /// <summary>Tra cứu kho dữ liệu lớn (FR-PUB-08): trả tối đa 10 kết quả liên quan nhất xếp theo Q1→Q4.</summary>
    Task<IReadOnlyList<PublicationSummaryDto>> SearchExternalAsync(string keyword,
        CancellationToken cancellationToken = default);

    /// <summary>Nhập nhanh metadata từ DOI qua Crossref (FR-PUB-07 / Mục 8.1).</summary>
    Task<ExternalMetadataDto> FetchMetadataFromDoiAsync(string doi, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cập nhật số trích dẫn từ OpenAlex (FR-INT-02 / Mục 8.2): API lỗi → giữ dữ liệu cũ,
    /// ghi log Warning, không làm vỡ luồng tính điểm.
    /// </summary>
    Task<int> UpdateCitationsFromOpenAlexAsync(CancellationToken cancellationToken = default);
}

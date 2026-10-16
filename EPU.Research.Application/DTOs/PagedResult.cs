namespace EPU.Research.Application.DTOs;

/// <summary>
/// Kết quả phân trang chuẩn (FR-PUB-05: 20 kết quả/trang). Dùng chung cho mọi danh sách.
/// </summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    /// <summary>Tổng số trang (làm tròn lên).</summary>
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    /// <summary>Có trang tiếp theo không.</summary>
    public bool HasNext => Page < TotalPages;

    /// <summary>Có trang trước không.</summary>
    public bool HasPrevious => Page > 1;
}

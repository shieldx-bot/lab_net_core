using EPU.Research.Domain.Entities;
using EPU.Research.Domain.Enums;

namespace EPU.Research.Infrastructure.Repositories;

/// <summary>
/// Kho dữ liệu người dùng — FR-USER-01..04. Mọi thao tác đều là Parameterized Query
/// (chống SQL Injection — Mục 4.2 SRS, Câu 45).
/// </summary>
public interface IUserRepository
{
    /// <summary>Tìm người dùng theo email (so sánh không phân biệt hoa thường).</summary>
    Task<User?> FindByEmailAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>Tìm người dùng theo mã số CB/SV.</summary>
    Task<User?> FindByEmployeeIdAsync(string employeeId, CancellationToken cancellationToken = default);

    /// <summary>Tìm người dùng theo khóa chính.</summary>
    Task<User?> FindByIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Thêm người dùng mới (FR-USER-01). Trả về khóa chính đã sinh.</summary>
    Task<Guid> AddAsync(User user, CancellationToken cancellationToken = default);

    /// <summary>Cập nhật hồ sơ cá nhân (FR-USER-03): họ tên, học vị, lĩnh vực, email, đơn vị...</summary>
    Task UpdateProfileAsync(User user, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cập nhật trạng thái bảo mật đăng nhập (FR-USER-02): bộ đếm sai + thời điểm mở khoá.
    /// Lưu tại CSDL chứ không lưu client (policy.md Mục 9).
    /// </summary>
    Task UpdateLoginSecurityAsync(Guid userId, int failedLoginAttempts, DateTime? lockedUntil, CancellationToken cancellationToken = default);

    /// <summary>Bật/tắt hoạt động tài khoản: kích hoạt (FR-USER-01) hoặc khoá/mở khoá bởi Admin.</summary>
    Task SetActiveAsync(Guid userId, bool isActive, CancellationToken cancellationToken = default);

    /// <summary>Danh sách người dùng có phân trang + lọc (trang quản trị — Mục 7.1 SRS).</summary>
    Task<(IReadOnlyList<User> Items, int TotalCount)> SearchAsync(
        string? keyword, UserRole? role, Guid? departmentId, int page, int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>Toàn bộ người dùng (chỉ dùng cho batch tính điểm — FR-RANK-02, quy mô lab ≤ vài nghìn).</summary>
    Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken = default);
}

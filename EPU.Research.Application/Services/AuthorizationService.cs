using EPU.Research.Domain.Entities;
using EPU.Research.Domain.Enums;
using EPU.Research.Infrastructure.Repositories;

namespace EPU.Research.Application.Services;

/// <summary>
/// Kiểm soát truy cập dựa trên vai trò (RBAC) — FR-USER-04.
/// Kiểm tra tại TẦNG SERVICE, không chỉ ẩn/hiện control trên UI (policy.md Mục 9).
/// </summary>
public interface IAuthorizationService
{
    /// <summary>Phê duyệt ấn phẩm: Quản trị viên hoặc Quản lý khoa học (FR-PUB-02).</summary>
    Task<bool> CanApproveAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Quản lý người dùng/kích hoạt tài khoản: chỉ Quản trị viên.</summary>
    Task<bool> CanManageUsersAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Chỉnh sửa ấn phẩm (FR-PUB-03): Admin luôn được; người nhập được sửa khi còn chờ phê duyệt.</summary>
    Task<bool> CanEditPublicationAsync(Guid userId, Publication publication, CancellationToken cancellationToken = default);

    /// <summary>Xóa mềm ấn phẩm (FR-PUB-04): Admin luôn được; người nhập được xóa khi còn chờ phê duyệt.</summary>
    Task<bool> CanDeletePublicationAsync(Guid userId, Publication publication, CancellationToken cancellationToken = default);

    /// <summary>Xem điểm của người khác (FR-RANK-04): Quản trị viên hoặc Quản lý khoa học.</summary>
    Task<bool> CanViewAllScoresAsync(Guid userId, CancellationToken cancellationToken = default);
}

/// <summary>Hiện thực RBAC bằng cách tra vai trò người dùng trong CSDL mỗi lần kiểm tra.</summary>
public sealed class AuthorizationService : IAuthorizationService
{
    private readonly IUserRepository _userRepository;

    public AuthorizationService(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    /// <inheritdoc />
    public async Task<bool> CanApproveAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await GetRoleOrNullAsync(userId, cancellationToken) is UserRole.Admin or UserRole.Manager;

    /// <inheritdoc />
    public async Task<bool> CanManageUsersAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await GetRoleOrNullAsync(userId, cancellationToken) == UserRole.Admin;

    /// <inheritdoc />
    public Task<bool> CanEditPublicationAsync(Guid userId, Publication publication, CancellationToken cancellationToken = default) =>
        CanWritePublicationAsync(userId, publication, cancellationToken);

    /// <inheritdoc />
    public Task<bool> CanDeletePublicationAsync(Guid userId, Publication publication, CancellationToken cancellationToken = default) =>
        CanWritePublicationAsync(userId, publication, cancellationToken);

    /// <inheritdoc />
    public async Task<bool> CanViewAllScoresAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await GetRoleOrNullAsync(userId, cancellationToken) is UserRole.Admin or UserRole.Manager;

    /// <summary>
    /// Quy tắc chung cho sửa/xóa (FR-PUB-03/04):
    /// Admin → luôn được; người khác → chỉ khi là người nhập ấn phẩm VÀ ấn phẩm còn chờ phê duyệt.
    /// </summary>
    private Task<bool> CanWritePublicationAsync(Guid userId, Publication publication, CancellationToken cancellationToken)
    {
        // Early return theo thứ tự chi phí tăng dần: so sánh id trong bộ nhớ trước, tra CSDL sau
        if (publication.CreatedBy == userId && publication.Status == PublicationStatus.Pending)
        {
            return Task.FromResult(true);
        }

        return GetRoleOrNullAsync(userId, cancellationToken)
            .ContinueWith(t => t.Result == UserRole.Admin, cancellationToken);
    }

    private async Task<UserRole?> GetRoleOrNullAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _userRepository.FindByIdAsync(userId, cancellationToken);
        return user?.Role;
    }
}

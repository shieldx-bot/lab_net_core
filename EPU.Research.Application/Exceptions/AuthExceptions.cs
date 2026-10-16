namespace EPU.Research.Application.Exceptions;

/// <summary>Dữ liệu đầu vào không hợp lệ (validation失败 từ Validator) — FR-PUB-01, Mục 6.2 SRS.</summary>
public sealed class ValidationException : ResearchSystemException
{
    /// <summary>Danh sách lỗi chi tiết từng trường để UI hiển thị.</summary>
    public IReadOnlyList<string> Errors { get; }

    public ValidationException(IEnumerable<string> errors)
        : base("Dữ liệu không hợp lệ: " + string.Join("; ", errors))
    {
        Errors = errors.ToList();
    }
}

/// <summary>Email/mã số đã tồn tại — FR-USER-01 (Ngoại lệ).</summary>
public sealed class DuplicateUserException : ResearchSystemException
{
    public DuplicateUserException(string detail) : base(detail) { }
}

/// <summary>Không tìm thấy người dùng.</summary>
public sealed class UserNotFoundException : ResearchSystemException
{
    public UserNotFoundException(Guid userId)
        : base($"Không tìm thấy người dùng với id: {userId}") { }
}

/// <summary>Thông tin đăng nhập sai (email hoặc mật khẩu) — FR-USER-02.</summary>
public sealed class InvalidCredentialsException : ResearchSystemException
{
    public InvalidCredentialsException(string message) : base(message) { }
}

/// <summary>Tài khoản đang bị khoá tạm thời — FR-USER-02 (sai quá 5 lần → khoá 15 phút).</summary>
public sealed class AccountLockedException : ResearchSystemException
{
    /// <summary>Thời điểm tài khoản được mở khoá.</summary>
    public DateTime LockedUntilUtc { get; }

    public AccountLockedException(DateTime lockedUntilUtc)
        : base($"Tài khoản đã bị khoá tạm thời do đăng nhập sai quá nhiều lần. Vui lòng thử lại sau {lockedUntilUtc:HH:mm} (UTC).")
    {
        LockedUntilUtc = lockedUntilUtc;
    }
}

/// <summary>Hành động vượt quá quyền của vai trò hiện tại — RBAC (FR-USER-04, kiểm tra tại tầng Service).</summary>
public sealed class PermissionDeniedException : ResearchSystemException
{
    public PermissionDeniedException(string action) : base($"Bạn không có quyền thực hiện hành động: {action}") { }
}

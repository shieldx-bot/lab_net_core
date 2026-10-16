using EPU.Research.Domain.Enums;

namespace EPU.Research.Application.DTOs;

/// <summary>Yêu cầu đăng ký tài khoản — FR-USER-01. Vai trò chỉ cho phép giảng viên/sinh viên.</summary>
public sealed record UserRegisterRequest(
    string FullName,
    string Email,
    string Password,
    UserRole Role,
    Guid? DepartmentId,
    string? EmployeeId,
    string? AcademicTitle,
    string[]? ResearchFields,
    string? OrcidId);

/// <summary>Yêu cầu đăng nhập — FR-USER-02.</summary>
public sealed record LoginRequest(string Email, string Password);

/// <summary>
/// Kết quả đăng nhập thành công — FR-USER-02: phiên làm việc thời hạn 24 giờ
/// (token GUID; ứng dụng desktop giữ trong bộ nhớ phiên).
/// </summary>
public sealed record LoginResultDto(Guid SessionToken, DateTime ExpiresAtUtc, UserDto User);

/// <summary>
/// Hồ sơ người dùng trả ra UI. KHÔNG chứa PasswordHash (entity không binding thẳng ra UI — policy.md Mục 2).
/// </summary>
public sealed record UserDto(
    Guid UserId,
    string FullName,
    string Email,
    UserRole Role,
    Guid? DepartmentId,
    string? DepartmentName,
    string? EmployeeId,
    string? AcademicTitle,
    string[]? ResearchFields,
    string? OrcidId,
    bool IsActive,
    DateTime CreatedAt);

/// <summary>Yêu cầu cập nhật hồ sơ — FR-USER-03 (mã số + vai trò bất biến trừ khi Admin).</summary>
public sealed record UpdateProfileRequest(
    string FullName,
    string Email,
    Guid? DepartmentId,
    string? AcademicTitle,
    string[]? ResearchFields,
    string? OrcidId,
    UserRole? RoleOverrideByAdmin = null);

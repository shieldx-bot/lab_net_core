using EPU.Research.Application.DTOs;
using EPU.Research.Application.Exceptions;
using EPU.Research.Application.Validators;
using EPU.Research.Domain.Entities;
using EPU.Research.Domain.Enums;
using EPU.Research.Infrastructure.Repositories;
using Microsoft.Extensions.Logging;

namespace EPU.Research.Application.Services;

/// <summary>Quản lý người dùng — FR-USER-01 (đăng ký), FR-USER-03 (hồ sơ), FR-USER-04 (RBAC/kích hoạt).</summary>
public interface IUserService
{
    /// <summary>Đăng ký tài khoản mới (FR-USER-01): tạo ở trạng thái "Chờ xác nhận".</summary>
    Task<Guid> RegisterAsync(UserRegisterRequest request, CancellationToken cancellationToken = default);

    /// <summary>Kích hoạt tài khoản (FR-USER-01) — chỉ Quản trị viên.</summary>
    Task ActivateUserAsync(Guid actorId, Guid targetUserId, CancellationToken cancellationToken = default);

    /// <summary>Khoá/mở khoá tài khoản (trang quản trị — Mục 7.1) — chỉ Quản trị viên.</summary>
    Task SetUserActiveAsync(Guid actorId, Guid targetUserId, bool isActive, CancellationToken cancellationToken = default);

    /// <summary>Xem hồ sơ cá nhân (FR-USER-03).</summary>
    Task<UserDto> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Cập nhật hồ sơ (FR-USER-03): mã số + vai trò bất biến trừ khi Admin thực hiện.</summary>
    Task UpdateProfileAsync(Guid actorId, UpdateProfileRequest request, CancellationToken cancellationToken = default);

    /// <summary>Tra cứu danh sách người dùng (trang quản trị) — Admin/Manager.</summary>
    Task<PagedResult<UserDto>> SearchUsersAsync(Guid actorId, string? keyword, UserRole? role, Guid? departmentId,
        int page, int pageSize, CancellationToken cancellationToken = default);
}

/// <summary>Hiện thực nghiệp vụ người dùng. Ghi log mọi thay đổi dữ liệu (Mục 4.2 SRS: Logging).</summary>
public sealed class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IAuthorizationService _authorization;
    private readonly ILogger<UserService> _logger;

    /// <summary>Self-registration chỉ cho phép 2 vai trò này (FR-USER-01: vai trò giảng viên/sinh viên).</summary>
    private static readonly UserRole[] SelfRegistrationRoles = { UserRole.Lecturer, UserRole.Student };

    public UserService(IUserRepository userRepository, IDepartmentRepository departmentRepository,
        IPasswordHasher passwordHasher, IAuthorizationService authorization, ILogger<UserService> logger)
    {
        _userRepository = userRepository;
        _departmentRepository = departmentRepository;
        _passwordHasher = passwordHasher;
        _authorization = authorization;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Guid> RegisterAsync(UserRegisterRequest request, CancellationToken cancellationToken = default)
    {
        // ----- B1: Validate dữ liệu đầu vào (FR-USER-01) — gộp tất cả lỗi trong 1 lần trả -----
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(request.FullName))
        {
            errors.Add("Họ tên là trường bắt buộc.");
        }
        if (!BasicValidators.IsValidEmail(request.Email))
        {
            errors.Add("Email không hợp lệ.");
        }
        if (!BasicValidators.IsValidPassword(request.Password))
        {
            errors.Add("Mật khẩu phải có ít nhất 8 ký tự, bao gồm chữ và số.");
        }
        if (request.DepartmentId.HasValue)
        {
            var department = await _departmentRepository.FindByIdAsync(request.DepartmentId.Value, cancellationToken);
            if (department is null)
            {
                errors.Add("Đơn vị công tác không tồn tại.");
            }
        }
        if (!string.IsNullOrWhiteSpace(request.EmployeeId) && !BasicValidators.IsValidEmployeeId(request.EmployeeId))
        {
            errors.Add("Mã số CB/SV không đúng định dạng (4–20 ký tự chữ/số).");
        }
        if (!SelfRegistrationRoles.Contains(request.Role))
        {
            errors.Add("Đăng ký tự do chỉ dành cho vai trò Giảng viên hoặc Sinh viên (FR-USER-01).");
        }
        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }

        // ----- B2: kiểm tra trùng email / mã số (Ngoại lệ FR-USER-01) -----
        var email = request.Email.Trim().ToLowerInvariant();
        if (await _userRepository.FindByEmailAsync(email, cancellationToken) is not null)
        {
            throw new DuplicateUserException($"Email đã tồn tại trong hệ thống: {email}");
        }
        if (!string.IsNullOrWhiteSpace(request.EmployeeId) &&
            await _userRepository.FindByEmployeeIdAsync(request.EmployeeId, cancellationToken) is not null)
        {
            throw new DuplicateUserException($"Mã số đã tồn tại trong hệ thống: {request.EmployeeId}");
        }

        // ----- B3: tạo người dùng ở trạng thái "Chờ xác nhận" (is_active = false) -----
        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            // Mật khẩu băm BCrypt cost 12 — không bao giờ lưu bản gốc (Mục 9.1 SRS)
            PasswordHash = _passwordHasher.Hash(request.Password),
            Role = request.Role,
            DepartmentId = request.DepartmentId,
            EmployeeId = string.IsNullOrWhiteSpace(request.EmployeeId) ? null : request.EmployeeId.Trim(),
            AcademicTitle = request.AcademicTitle,
            ResearchFields = request.ResearchFields,
            OrcidId = request.OrcidId,
            IsActive = false
        };

        await _userRepository.AddAsync(user, cancellationToken);

        // Ghi log thay đổi dữ liệu (Mục 4.2 SRS). Gửi email xác nhận thuộc phạm vi tích hợp — xem giả định tài liệu thiết kế.
        _logger.LogInformation("Đăng ký tài khoản mới: {UserId} ({Email}) — chờ quản trị viên kích hoạt (FR-USER-01).",
            user.UserId, user.Email);
        return user.UserId;
    }

    /// <inheritdoc />
    public async Task ActivateUserAsync(Guid actorId, Guid targetUserId, CancellationToken cancellationToken = default)
    {
        // RBAC kiểm tra tại tầng Service (FR-USER-04)
        if (!await _authorization.CanManageUsersAsync(actorId, cancellationToken))
        {
            throw new PermissionDeniedException("kích hoạt tài khoản");
        }

        _ = await RequireUserAsync(targetUserId, cancellationToken);
        await _userRepository.SetActiveAsync(targetUserId, true, cancellationToken);
        _logger.LogInformation("Quản trị {ActorId} đã kích hoạt tài khoản {TargetUserId}.", actorId, targetUserId);
    }

    /// <inheritdoc />
    public async Task SetUserActiveAsync(Guid actorId, Guid targetUserId, bool isActive, CancellationToken cancellationToken = default)
    {
        if (!await _authorization.CanManageUsersAsync(actorId, cancellationToken))
        {
            throw new PermissionDeniedException(isActive ? "mở khoá tài khoản" : "khoá tài khoản");
        }

        _ = await RequireUserAsync(targetUserId, cancellationToken);
        await _userRepository.SetActiveAsync(targetUserId, isActive, cancellationToken);
        _logger.LogInformation("Quản trị {ActorId} đã {Action} tài khoản {TargetUserId}.",
            actorId, isActive ? "mở khoá" : "khoá", targetUserId);
    }

    /// <inheritdoc />
    public async Task<UserDto> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await RequireUserAsync(userId, cancellationToken);
        string? departmentName = null;
        if (user.DepartmentId.HasValue)
        {
            departmentName = (await _departmentRepository.FindByIdAsync(user.DepartmentId.Value, cancellationToken))?.DepartmentName;
        }

        return UserMapping.ToDto(user, departmentName);
    }

    /// <inheritdoc />
    public async Task UpdateProfileAsync(Guid actorId, UpdateProfileRequest request, CancellationToken cancellationToken = default)
    {
        // ----- B1: nạp người dùng cần sửa -----
        var user = await RequireUserAsync(actorId, cancellationToken);

        // ----- B2: kiểm tra quyền đổi vai trò (FR-USER-03: mã số + vai trò bất biến trừ khi Admin) -----
        var isActorAdmin = await _authorization.CanManageUsersAsync(actorId, cancellationToken);
        if (request.RoleOverrideByAdmin.HasValue && !isActorAdmin)
        {
            throw new PermissionDeniedException("thay đổi vai trò (chỉ quản trị viên)");
        }

        // ----- B3: validate phần dữ liệu được phép sửa -----
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(request.FullName))
        {
            errors.Add("Họ tên là trường bắt buộc.");
        }
        if (!BasicValidators.IsValidEmail(request.Email))
        {
            errors.Add("Email không hợp lệ.");
        }
        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }

        // ----- B4: cập nhật (mã số EmployeeId và PasswordHash không nằm trong luồng này) -----
        user.FullName = request.FullName.Trim();
        user.Email = request.Email.Trim().ToLowerInvariant();
        user.DepartmentId = request.DepartmentId;
        user.AcademicTitle = request.AcademicTitle;
        user.ResearchFields = request.ResearchFields;
        user.OrcidId = request.OrcidId;
        if (request.RoleOverrideByAdmin.HasValue)
        {
            user.Role = request.RoleOverrideByAdmin.Value; // chỉ Admin đi tới được đây
        }

        await _userRepository.UpdateProfileAsync(user, cancellationToken);
        _logger.LogInformation("Hồ sơ {UserId} đã được cập nhật bởi {ActorId} (FR-USER-03).", user.UserId, actorId);
    }

    /// <inheritdoc />
    public async Task<PagedResult<UserDto>> SearchUsersAsync(Guid actorId, string? keyword, UserRole? role,
        Guid? departmentId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        if (!await _authorization.CanManageUsersAsync(actorId, cancellationToken) &&
            !await _authorization.CanViewAllScoresAsync(actorId, cancellationToken))
        {
            throw new PermissionDeniedException("tra cứu danh sách người dùng");
        }

        var (items, total) = await _userRepository.SearchAsync(keyword, role, departmentId,
            Math.Max(page, 1), Math.Clamp(pageSize, 1, 100), cancellationToken);

        var departments = await _departmentRepository.GetAllAsync(cancellationToken);
        var departmentNames = departments.ToDictionary(d => d.DepartmentId, d => d.DepartmentName);

        return new PagedResult<UserDto>(
            items.Select(u => UserMapping.ToDto(u,
                u.DepartmentId.HasValue ? departmentNames.GetValueOrDefault(u.DepartmentId.Value) : null)).ToList(),
            page, pageSize, total);
    }

    /// <summary>Nạp người dùng hoặc ném UserNotFoundException.</summary>
    private async Task<User> RequireUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await _userRepository.FindByIdAsync(userId, cancellationToken)
               ?? throw new UserNotFoundException(userId);
    }
}

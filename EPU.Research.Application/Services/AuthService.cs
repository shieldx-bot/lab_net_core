using EPU.Research.Application.DTOs;
using EPU.Research.Domain.Entities;
using EPU.Research.Infrastructure.Repositories;
using Microsoft.Extensions.Logging;

namespace EPU.Research.Application.Services;

/// <summary>Xác thực và phiên làm việc — FR-USER-02.</summary>
public interface IAuthService
{
    /// <summary>
    /// Đăng nhập: xác thực email + mật khẩu, trả về phiên làm việc thời hạn 24 giờ.
    /// Sai quá 5 lần → khoá tài khoản 15 phút (lưu tại CSDL).
    /// </summary>
    Task<LoginResultDto> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
}

/// <summary>
/// Dịch vụ xác thực — FR-USER-02.
/// </summary>
/// <remarks>
/// Workflow đăng nhập (comment theo từng bước — trình bày rõ ràng):
///   B1. Kiểm tra dữ liệu đầu vào (email hợp lệ, mật khẩu không rỗng).
///   B2. Tra người dùng theo email — không tồn tại → lỗi chung chung (tránh dò tài khoản).
///   B3. Đang bị khoá (locked_until > hiện tại) → AccountLockedException kèm thời điểm mở khoá.
///   B4. Tài khoản chưa kích hoạt (is_active = false) → từ chối với thông báo rõ ràng (FR-USER-01).
///   B5. So khớp mật khẩu BCrypt:
///         - Sai  → tăng bộ đếm; đủ 5 lần → đặt locked_until = hiện tại + 15 phút rồi reset bộ đếm; ném lỗi.
///         - Đúng → reset bộ đếm + mở khoá, sinh phiên 24 giờ, ghi log Information (Mục 4.2 SRS).
/// </remarks>
public sealed class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly TimeProvider _clock;
    private readonly ILogger<AuthService> _logger;

    /// <summary>Số lần sai tối đa trước khi khoá — FR-USER-02.</summary>
    public const int MaxFailedAttempts = 5;

    /// <summary>Thời gian khoá tài khoản — FR-USER-02 (15 phút).</summary>
    public static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(15);

    /// <summary>Thời hạn phiên làm việc — FR-USER-02 (24 giờ).</summary>
    public static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(24);

    public AuthService(IUserRepository userRepository, IPasswordHasher passwordHasher, TimeProvider clock,
        ILogger<AuthService> logger)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _clock = clock;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<LoginResultDto> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        // ----- B1: kiểm tra đầu vào -----
        var email = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        if (email.Length == 0 || string.IsNullOrEmpty(request.Password))
        {
            throw new Exceptions.InvalidCredentialsException("Email và mật khẩu là bắt buộc.");
        }

        // ----- B2: tra người dùng -----
        var user = await _userRepository.FindByEmailAsync(email, cancellationToken);
        if (user is null)
        {
            // Thông báo chung chung để tránh dò email tồn tại (hardening theo Mục 4.2 SRS)
            throw new Exceptions.InvalidCredentialsException("Email hoặc mật khẩu không đúng.");
        }

        var nowUtc = _clock.GetUtcNow().UtcDateTime;

        // ----- B3: đang bị khoá tạm thời? -----
        if (user.LockedUntil.HasValue && user.LockedUntil.Value > nowUtc)
        {
            _logger.LogWarning("Đăng nhập từ chối — tài khoản {Email} đang bị khoá đến {LockedUntil}.", email, user.LockedUntil);
            throw new Exceptions.AccountLockedException(user.LockedUntil.Value);
        }

        // ----- B4: tài khoản phải đã được kích hoạt (FR-USER-01) -----
        if (!user.IsActive)
        {
            throw new Exceptions.InvalidCredentialsException("Tài khoản chưa được kích hoạt. Vui lòng liên hệ quản trị viên.");
        }

        // ----- B5: so khớp mật khẩu -----
        if (!_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            await HandleFailedAttemptAsync(user, cancellationToken);
            throw new Exceptions.InvalidCredentialsException("Email hoặc mật khẩu không đúng.");
        }

        // ----- B6: thành công — reset bộ đếm + mở khoá, sinh phiên 24 giờ -----
        if (user.FailedLoginAttempts != 0 || user.LockedUntil.HasValue)
        {
            await _userRepository.UpdateLoginSecurityAsync(user.UserId, 0, null, cancellationToken);
        }

        _logger.LogInformation("Người dùng {Email} ({UserId}) đăng nhập thành công.", email, user.UserId);

        return new LoginResultDto(
            SessionToken: Guid.NewGuid(),
            ExpiresAtUtc: nowUtc.Add(SessionLifetime),
            User: UserMapping.ToDto(user));
    }

    /// <summary>
    /// Xử lý một lần nhập sai mật khẩu: tăng bộ đếm, đủ ngưỡng thì khoá 15 phút
    /// và RESET bộ đếm về 0 (sau khi mở khoá người dùng có trọn 5 lần thử mới).
    /// </summary>
    private async Task HandleFailedAttemptAsync(User user, CancellationToken cancellationToken)
    {
        var newAttempts = user.FailedLoginAttempts + 1;

        if (newAttempts >= MaxFailedAttempts)
        {
            var lockedUntil = _clock.GetUtcNow().UtcDateTime.Add(LockDuration);
            await _userRepository.UpdateLoginSecurityAsync(user.UserId, 0, lockedUntil, cancellationToken);
            _logger.LogWarning("Tài khoản {Email} sai mật khẩu {Attempts} lần liên tiếp — khoá đến {LockedUntil} (FR-USER-02).",
                user.Email, newAttempts, lockedUntil);
            return;
        }

        await _userRepository.UpdateLoginSecurityAsync(user.UserId, newAttempts, null, cancellationToken);
        _logger.LogInformation("Tài khoản {Email} nhập sai mật khẩu lần {Attempts}/{Max}.", user.Email, newAttempts, MaxFailedAttempts);
    }
}

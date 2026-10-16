using EPU.Research.Application.DTOs;
using EPU.Research.Application.Exceptions;
using EPU.Research.Application.Services;
using EPU.Research.Domain.Entities;
using EPU.Research.Domain.Enums;
using EPU.Research.Infrastructure.Repositories;
using EPU.Research.Tests.Helpers;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EPU.Research.Tests.Services;

/// <summary>
/// Test AuthService — FR-USER-02: xác thực, phiên 24 giờ, khoá 15 phút sau 5 lần sai.
/// </summary>
public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _userRepository = new(MockBehavior.Strict);
    private readonly FixedTimeProvider _clock = FixedTimeProvider.Default;

    private AuthService CreateService() =>
        new(_userRepository.Object, new TestPasswordHasher(), _clock, NullLogger<AuthService>.Instance);

    [Fact]
    public async Task Login_ValidCredentials_ReturnsSessionWith24hExpiry()
    {
        // Arrange
        var user = TestData.NewUser();
        _userRepository.Setup(r => r.FindByEmailAsync(user.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _userRepository.Setup(r => r.UpdateLoginSecurityAsync(user.UserId, 0, null, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var service = CreateService();

        // Act
        var result = await service.LoginAsync(new LoginRequest(user.Email, "Passw0rd!"));

        // Assert — phiên làm việc thời hạn 24 giờ (FR-USER-02)
        Assert.Equal(user.UserId, result.User.UserId);
        Assert.Equal(_clock.GetUtcNow().UtcDateTime.AddHours(24), result.ExpiresAtUtc);
        Assert.NotEqual(Guid.Empty, result.SessionToken);
    }

    [Fact]
    public async Task Login_UnknownEmail_ThrowsInvalidCredentials()
    {
        _userRepository.Setup(r => r.FindByEmailAsync("ghost@epu.edu.vn", It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        var service = CreateService();

        await Assert.ThrowsAsync<InvalidCredentialsException>(
            () => service.LoginAsync(new LoginRequest("ghost@epu.edu.vn", "Passw0rd!")));
    }

    [Fact]
    public async Task Login_WrongPassword_IncrementsFailedAttempts()
    {
        var user = TestData.NewUser();
        user.FailedLoginAttempts = 2;
        _userRepository.Setup(r => r.FindByEmailAsync(user.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _userRepository.Setup(r => r.UpdateLoginSecurityAsync(user.UserId, 3, null, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var service = CreateService();

        await Assert.ThrowsAsync<InvalidCredentialsException>(
            () => service.LoginAsync(new LoginRequest(user.Email, "WrongPass1")));
    }

    [Fact]
    public async Task Login_FiveFailedAttempts_LocksAccountFor15Minutes()
    {
        // Arrange — đã sai 4 lần, lần này là lần thứ 5 (FR-USER-02)
        var user = TestData.NewUser();
        user.FailedLoginAttempts = 4;
        _userRepository.Setup(r => r.FindByEmailAsync(user.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        DateTime? capturedLock = null;
        _userRepository.Setup(r => r.UpdateLoginSecurityAsync(user.UserId, 0,
                It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()))
            .Callback<Guid, int, DateTime?, CancellationToken>((_, _, lockedUntil, _) => capturedLock = lockedUntil)
            .Returns(Task.CompletedTask);

        var service = CreateService();

        // Act
        await Assert.ThrowsAsync<InvalidCredentialsException>(
            () => service.LoginAsync(new LoginRequest(user.Email, "WrongPass1")));

        // Assert — khoá đúng 15 phút kể từ thời điểm hiện tại
        Assert.NotNull(capturedLock);
        Assert.Equal(_clock.GetUtcNow().UtcDateTime.AddMinutes(15), capturedLock);
    }

    [Fact]
    public async Task Login_WhileLocked_ThrowsAccountLockedWithRemainingTime()
    {
        var user = TestData.NewUser();
        user.LockedUntil = _clock.GetUtcNow().UtcDateTime.AddMinutes(10);
        _userRepository.Setup(r => r.FindByEmailAsync(user.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var service = CreateService();

        var exception = await Assert.ThrowsAsync<AccountLockedException>(
            () => service.LoginAsync(new LoginRequest(user.Email, "Passw0rd!")));
        Assert.Equal(user.LockedUntil, exception.LockedUntilUtc);
    }

    [Fact]
    public async Task Login_LockExpired_AllowsLoginAgain()
    {
        // Khoá đã hết hạn (locked_until trong quá khứ) — đăng nhập đúng mật khẩu phải thành công
        var user = TestData.NewUser();
        user.LockedUntil = _clock.GetUtcNow().UtcDateTime.AddMinutes(-1);
        user.FailedLoginAttempts = 5;
        _userRepository.Setup(r => r.FindByEmailAsync(user.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _userRepository.Setup(r => r.UpdateLoginSecurityAsync(user.UserId, 0, null, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var service = CreateService();

        var result = await service.LoginAsync(new LoginRequest(user.Email, "Passw0rd!"));
        Assert.Equal(user.UserId, result.User.UserId);
    }

    [Fact]
    public async Task Login_SuccessAfterPreviousFailures_ResetsCounter()
    {
        var user = TestData.NewUser();
        user.FailedLoginAttempts = 3;
        _userRepository.Setup(r => r.FindByEmailAsync(user.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _userRepository.Setup(r => r.UpdateLoginSecurityAsync(user.UserId, 0, null, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var service = CreateService();

        var result = await service.LoginAsync(new LoginRequest(user.Email, "Passw0rd!"));

        // Đăng nhập thành công → bộ đếm về 0 (verify qua Setup với tham số 0 ở trên)
        Assert.Equal(user.UserId, result.User.UserId);
        _userRepository.VerifyAll();
    }

    [Fact]
    public async Task Login_InactiveAccount_ThrowsWithActivationMessage()
    {
        // FR-USER-01: tài khoản "Chờ xác nhận" chưa được đăng nhập
        var user = TestData.NewUser(isActive: false);
        _userRepository.Setup(r => r.FindByEmailAsync(user.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var service = CreateService();

        var exception = await Assert.ThrowsAsync<InvalidCredentialsException>(
            () => service.LoginAsync(new LoginRequest(user.Email, "Passw0rd!")));
        Assert.Contains("kích hoạt", exception.Message);
    }
}

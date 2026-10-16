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

/// <summary>Test UserService — FR-USER-01 (đăng ký), FR-USER-03 (hồ sơ), FR-USER-04 (kích hoạt).</summary>
public class UserServiceTests
{
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IDepartmentRepository> _departmentRepository = new();
    private readonly Mock<IAuthorizationService> _authorization = new();

    private UserService CreateService() => new(
        _userRepository.Object, _departmentRepository.Object,
        new TestPasswordHasher(), _authorization.Object, NullLogger<UserService>.Instance);

    [Fact]
    public async Task Register_ValidRequest_CreatesInactiveUserWithHashedPassword()
    {
        _userRepository.Setup(r => r.FindByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);
        _userRepository.Setup(r => r.FindByEmployeeIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);
        _userRepository.Setup(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Guid.NewGuid());

        var service = CreateService();

        var userId = await service.RegisterAsync(new UserRegisterRequest(
            "Nguyen Van B", "vanb@epu.edu.vn", "Passw0rd!", UserRole.Student, null, "SV2024002", null, null, null));

        // FR-USER-01: tạo ở trạng thái chờ xác nhận + mật khẩu đã băm (không lưu bản gốc)
        Assert.NotEqual(Guid.Empty, userId);
        _userRepository.Verify(r => r.AddAsync(
            It.Is<User>(u => u.IsActive == false
                            && u.PasswordHash == TestPasswordHasher.Prefix + "Passw0rd!"
                            && u.Role == UserRole.Student),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("email-sai")]
    [InlineData("@missing-local.com")]
    public async Task Register_InvalidEmail_ThrowsValidation(string email)
    {
        var service = CreateService();

        var exception = await Assert.ThrowsAsync<ValidationException>(() => service.RegisterAsync(
            new UserRegisterRequest("Nguyen Van B", email, "Passw0rd!", UserRole.Student, null, null, null, null, null)));

        Assert.Contains(exception.Errors, e => e.Contains("Email"));
    }

    [Theory]
    [InlineData("12345678")]      // không có chữ
    [InlineData("short1A")]       // < 8 ký tự
    public async Task Register_WeakPassword_ThrowsValidation(string password)
    {
        var service = CreateService();

        var exception = await Assert.ThrowsAsync<ValidationException>(() => service.RegisterAsync(
            new UserRegisterRequest("Nguyen Van B", "vanb@epu.edu.vn", password, UserRole.Student, null, null, null, null, null)));

        Assert.Contains(exception.Errors, e => e.Contains("Mật khẩu"));
    }

    [Fact]
    public async Task Register_DuplicateEmail_ThrowsDuplicateUser()
    {
        _userRepository.Setup(r => r.FindByEmailAsync("exists@epu.edu.vn", It.IsAny<CancellationToken>()))
            .ReturnsAsync(TestData.NewUser());

        var service = CreateService();

        var exception = await Assert.ThrowsAsync<DuplicateUserException>(() => service.RegisterAsync(
            new UserRegisterRequest("Nguyen Van B", "exists@epu.edu.vn", "Passw0rd!", UserRole.Student, null, null, null, null, null)));

        Assert.Contains("Email đã tồn tại", exception.Message);
    }

    [Fact]
    public async Task Register_DuplicateEmployeeId_ThrowsDuplicateUser()
    {
        _userRepository.Setup(r => r.FindByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);
        _userRepository.Setup(r => r.FindByEmployeeIdAsync("GV999", It.IsAny<CancellationToken>()))
            .ReturnsAsync(TestData.NewUser());

        var service = CreateService();

        var exception = await Assert.ThrowsAsync<DuplicateUserException>(() => service.RegisterAsync(
            new UserRegisterRequest("Nguyen Van B", "vanb@epu.edu.vn", "Passw0rd!", UserRole.Lecturer, null, "GV999", null, null, null)));

        Assert.Contains("Mã số đã tồn tại", exception.Message);
    }

    [Theory]
    [InlineData(UserRole.Admin)]
    [InlineData(UserRole.Manager)]
    public async Task Register_RoleAdminOrManager_ThrowsValidation(UserRole role)
    {
        // FR-USER-01: đăng ký tự do chỉ cho giảng viên/sinh viên
        var service = CreateService();

        var exception = await Assert.ThrowsAsync<ValidationException>(() => service.RegisterAsync(
            new UserRegisterRequest("Nguyen Van B", "vanb@epu.edu.vn", "Passw0rd!", role, null, null, null, null, null)));

        Assert.Contains(exception.Errors, e => e.Contains("Giảng viên hoặc Sinh viên"));
    }

    [Fact]
    public async Task Register_NonexistentDepartment_ThrowsValidation()
    {
        _departmentRepository.Setup(r => r.FindByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Domain.Entities.Department?)null);

        var service = CreateService();

        var exception = await Assert.ThrowsAsync<ValidationException>(() => service.RegisterAsync(
            new UserRegisterRequest("Nguyen Van B", "vanb@epu.edu.vn", "Passw0rd!", UserRole.Student,
                Guid.NewGuid(), null, null, null, null)));

        Assert.Contains(exception.Errors, e => e.Contains("Đơn vị"));
    }

    [Fact]
    public async Task ActivateUser_NonAdminActor_ThrowsPermissionDenied()
    {
        _authorization.Setup(a => a.CanManageUsersAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var service = CreateService();

        await Assert.ThrowsAsync<PermissionDeniedException>(
            () => service.ActivateUserAsync(Guid.NewGuid(), Guid.NewGuid()));
    }

    [Fact]
    public async Task ActivateUser_AdminActor_CallsSetActive()
    {
        var target = TestData.NewUser(isActive: false);
        _authorization.Setup(a => a.CanManageUsersAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _userRepository.Setup(r => r.FindByIdAsync(target.UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(target);
        _userRepository.Setup(r => r.SetActiveAsync(target.UserId, true, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var service = CreateService();

        await service.ActivateUserAsync(Guid.NewGuid(), target.UserId);
        _userRepository.VerifyAll();
    }

    [Fact]
    public async Task UpdateProfile_NonAdminCannotChangeRole_ThrowsPermissionDenied()
    {
        // FR-USER-03: vai trò bất biến trừ khi Admin thực hiện
        var user = TestData.NewUser(role: UserRole.Student);
        _userRepository.Setup(r => r.FindByIdAsync(user.UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _authorization.Setup(a => a.CanManageUsersAsync(user.UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var service = CreateService();

        await Assert.ThrowsAsync<PermissionDeniedException>(() => service.UpdateProfileAsync(
            user.UserId, new UpdateProfileRequest("Tên mới", "new@epu.edu.vn", null, null, null, null,
                RoleOverrideByAdmin: UserRole.Lecturer)));
    }

    [Fact]
    public async Task UpdateProfile_EmployeeIdNeverChanged_Verified()
    {
        // FR-USER-03: mã số không thể thay đổi qua cập nhật hồ sơ
        var user = TestData.NewUser();
        user.EmployeeId = "GV001";
        _userRepository.Setup(r => r.FindByIdAsync(user.UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _authorization.Setup(a => a.CanManageUsersAsync(user.UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _userRepository.Setup(r => r.UpdateProfileAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var service = CreateService();

        await service.UpdateProfileAsync(user.UserId,
            new UpdateProfileRequest("Tên mới", user.Email, null, "PGS", null, null));

        _userRepository.Verify(r => r.UpdateProfileAsync(
            It.Is<User>(u => u.EmployeeId == "GV001"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetProfile_UnknownUser_ThrowsUserNotFound()
    {
        _userRepository.Setup(r => r.FindByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        var service = CreateService();

        await Assert.ThrowsAsync<UserNotFoundException>(() => service.GetProfileAsync(Guid.NewGuid()));
    }
}

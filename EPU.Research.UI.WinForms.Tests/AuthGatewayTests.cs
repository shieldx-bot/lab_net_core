using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using EPU.Research.Application;
using EPU.Research.Application.DTOs;
using EPU.Research.Application.Exceptions;
using EPU.Research.Application.Services;
using EPU.Research.Domain.Enums;
using EPU.Research.Infrastructure;
using EPU.Research.Infrastructure.Repositories;
using EPU.Research.UI.WinForms.Data;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace EPU.Research.UI.WinForms.Tests;

public class AuthGatewayTests
{
    [Fact]
    public void DemoAuthGateway_InitialState_IsNotDbConnected()
    {
        var gateway = new DemoAuthGateway();

        Assert.False(gateway.IsDbConnected);
        Assert.Contains("DEMO", gateway.ConnectionLabel);
    }

    [Fact]
    public async Task DemoAuthGateway_GetDepartmentsAsync_ReturnsExpectedHierarchy()
    {
        var gateway = new DemoAuthGateway();

        var depts = await gateway.GetDepartmentsAsync();

        Assert.NotEmpty(depts);
        Assert.Contains(depts, d => d.DepartmentName == "Khoa Công nghệ thông tin" && d.Level == 1);
        Assert.Contains(depts, d => d.DepartmentName == "Khoa Hệ thống điện" && d.Level == 1);
        Assert.Contains(depts, d => d.DepartmentName == "Bộ môn Khoa học máy tính" && d.Level == 2);
    }

    [Theory]
    [InlineData("admin@epu.edu.vn", "Admin@2024", UserRole.Admin)]
    [InlineData("namnv@epu.edu.vn", "Epu@2024", UserRole.Lecturer)]
    [InlineData("  admin@epu.edu.vn  ", "Admin@2024", UserRole.Admin)] // Whitespace trimming
    [InlineData("ADMIN@EPU.EDU.VN", "Admin@2024", UserRole.Admin)]     // Case insensitivity
    public async Task DemoAuthGateway_LoginAsync_ValidCredentials_Succeeds(string email, string password, UserRole expectedRole)
    {
        var gateway = new DemoAuthGateway();

        var result = await gateway.LoginAsync(email, password);

        Assert.NotNull(result);
        Assert.NotNull(result.User);
        Assert.Equal(expectedRole, result.User.Role);
        Assert.True(result.ExpiresAtUtc > DateTime.UtcNow);
    }

    [Fact]
    public async Task DemoAuthGateway_LoginAsync_InvalidCredentials_ThrowsInvalidCredentialsException()
    {
        var gateway = new DemoAuthGateway();

        var ex = await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
            gateway.LoginAsync("admin@epu.edu.vn", "WrongPassword!"));

        Assert.Contains("Email hoặc mật khẩu không đúng", ex.Message);
    }

    [Fact]
    public async Task DemoAuthGateway_LoginAsync_5ConsecutiveFailures_LocksAccount()
    {
        var gateway = new DemoAuthGateway();

        // 5 consecutive invalid attempts
        for (int i = 0; i < 5; i++)
        {
            await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
                gateway.LoginAsync("admin@epu.edu.vn", "WrongPassword!"));
        }

        // 6th attempt, even with CORRECT password, must throw AccountLockedException
        var lockedEx = await Assert.ThrowsAsync<AccountLockedException>(() =>
            gateway.LoginAsync("admin@epu.edu.vn", "Admin@2024"));

        Assert.Contains("khoá tạm thời", lockedEx.Message);
        Assert.True(lockedEx.LockedUntilUtc > DateTime.UtcNow);
    }

    [Fact]
    public async Task DemoAuthGateway_LoginAsync_SuccessfulLogin_ResetsFailCount()
    {
        var gateway = new DemoAuthGateway();

        // 4 consecutive invalid attempts
        for (int i = 0; i < 4; i++)
        {
            await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
                gateway.LoginAsync("admin@epu.edu.vn", "WrongPassword!"));
        }

        // 5th attempt is valid -> resets fail count
        var result = await gateway.LoginAsync("admin@epu.edu.vn", "Admin@2024");
        Assert.NotNull(result);

        // Another invalid attempt should be fail #1, not fail #5
        await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
            gateway.LoginAsync("admin@epu.edu.vn", "WrongPassword!"));
    }

    [Fact]
    public async Task DemoAuthGateway_RegisterAsync_ValidRequest_CanLoginImmediately()
    {
        var gateway = new DemoAuthGateway();
        var email = "newuser@epu.edu.vn";
        var password = "NewUserPass@123";

        var newUserId = await gateway.RegisterAsync(new UserRegisterRequest(
            FullName: "New Researcher",
            Email: email,
            Password: password,
            Role: UserRole.Lecturer,
            DepartmentId: null,
            EmployeeId: "CB99999",
            AcademicTitle: "ThS",
            ResearchFields: new[] { "Smart Grid" },
            OrcidId: null));

        Assert.NotEqual(Guid.Empty, newUserId);

        // Immediate login check
        var login = await gateway.LoginAsync(email, password);
        Assert.NotNull(login);
        Assert.Equal(email, login.User.Email);
        Assert.Equal("New Researcher", login.User.FullName);
    }

    [Fact]
    public async Task DemoAuthGateway_RegisterAsync_DuplicateEmail_ThrowsDuplicateUserException()
    {
        var gateway = new DemoAuthGateway();

        var ex = await Assert.ThrowsAsync<DuplicateUserException>(() =>
            gateway.RegisterAsync(new UserRegisterRequest(
                FullName: "Duplicate Admin",
                Email: "admin@epu.edu.vn",
                Password: "Password@123",
                Role: UserRole.Lecturer,
                DepartmentId: null,
                EmployeeId: null,
                AcademicTitle: null,
                ResearchFields: null,
                OrcidId: null)));

        Assert.Contains("đã tồn tại", ex.Message);
    }

    [Fact]
    public void DatabaseAuthGateway_Constructor_MissingDependencies_ThrowsInvalidOperationException()
    {
        var emptyServices = new ServiceCollection().BuildServiceProvider();

        Assert.Throws<InvalidOperationException>(() => new DatabaseAuthGateway(emptyServices));
    }

    [Fact]
    public async Task DatabaseAuthGateway_DelegatesProperlyToInjectedServices()
    {
        var mockAuth = new Mock<IAuthService>();
        var mockUsers = new Mock<IUserService>();
        var mockDeptRepo = new Mock<IDepartmentRepository>();

        var fakeUser = new UserDto(
            Guid.NewGuid(), "Db User", "dbuser@epu.edu.vn", UserRole.Lecturer,
            null, null, "CB002", null, null, null, true, DateTime.UtcNow);

        mockAuth.Setup(a => a.LoginAsync(It.IsAny<LoginRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LoginResultDto(Guid.NewGuid(), DateTime.UtcNow.AddHours(24), fakeUser));

        var services = new ServiceCollection();
        services.AddSingleton(mockAuth.Object);
        services.AddSingleton(mockUsers.Object);
        services.AddSingleton(mockDeptRepo.Object);
        var provider = services.BuildServiceProvider();

        var gateway = new DatabaseAuthGateway(provider);

        Assert.True(gateway.IsDbConnected);
        Assert.Contains("SQL Server", gateway.ConnectionLabel);

        var loginResult = await gateway.LoginAsync("dbuser@epu.edu.vn", "Pass123!");
        Assert.NotNull(loginResult);
        Assert.Equal("dbuser@epu.edu.vn", loginResult.User.Email);
        mockAuth.Verify(a => a.LoginAsync(It.Is<LoginRequest>(r => r.Email == "dbuser@epu.edu.vn"), It.IsAny<CancellationToken>()), Times.Once);
    }
}

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using EPU.Research.Application;
using EPU.Research.Application.DTOs;
using EPU.Research.Application.Exceptions;
using EPU.Research.Application.Services;
using EPU.Research.Domain.Enums;
using EPU.Research.Infrastructure;
using EPU.Research.Infrastructure.Persistence;
using EPU.Research.Infrastructure.Repositories;
using EPU.Research.UI.WinForms;
using EPU.Research.UI.WinForms.Data;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace EPU.Research.UI.WinForms.Tests;

public interface IUnregisteredService { }

[Collection("AppSessionSequential")]
public class AppSessionTests : IDisposable
{
    public AppSessionTests()
    {
        // Reset static session before each test
        AppSession.Services = null;
        AppSession.CurrentUser = null;
        AppSession.Gateway = null;
    }

    public void Dispose()
    {
        // Cleanup after test
        AppSession.Services = null;
        AppSession.CurrentUser = null;
        AppSession.Gateway = null;
    }

    [Fact]
    public void GetService_WhenServicesIsNull_ReturnsNullCleanly()
    {
        AppSession.Services = null;

        var result = AppSession.GetService<IAuthService>();

        Assert.Null(result);
    }

    [Fact]
    public void GetRequiredService_WhenServicesIsNull_ThrowsDescriptiveInvalidOperationException()
    {
        AppSession.Services = null;

        var ex = Assert.Throws<InvalidOperationException>(() => AppSession.GetRequiredService<IAuthService>());

        Assert.Contains("Dịch vụ DI chưa được khởi tạo", ex.Message);
        Assert.Contains("AppSession.Services is null", ex.Message);
    }

    [Fact]
    public void IsLoggedIn_BeforeAndAfterSettingCurrentUser_ReflectsStateAccurately()
    {
        // 1. Initial state
        AppSession.CurrentUser = null;
        Assert.False(AppSession.IsLoggedIn);

        // 2. Setting CurrentUser
        var user = new UserDto(
            UserId: Guid.NewGuid(),
            FullName: "Test User",
            Email: "test@epu.edu.vn",
            Role: UserRole.Lecturer,
            DepartmentId: Guid.NewGuid(),
            DepartmentName: "Khoa CNTT",
            EmployeeId: "CB12345",
            AcademicTitle: "TS",
            ResearchFields: new[] { "AI", "Cloud" },
            OrcidId: "0000-0001-2345-6789",
            IsActive: true,
            CreatedAt: DateTime.UtcNow);

        AppSession.CurrentUser = user;
        Assert.True(AppSession.IsLoggedIn);
        Assert.Same(user, AppSession.CurrentUser);

        // 3. Reset / Logout
        AppSession.CurrentUser = null;
        Assert.False(AppSession.IsLoggedIn);
    }

    [Fact]
    public void RegisteredServices_WhenServicesConfigured_ResolvesAllKeyServices()
    {
        var services = new ServiceCollection();
        services.AddLogging(logging => logging.AddConsole().SetMinimumLevel(LogLevel.Warning));
        services.AddInfrastructure("Server=(localdb)\\MSSQLLocalDB;Database=EPU.Research.Test;Trusted_Connection=True;");
        services.AddApplication();
        services.AddSingleton(TimeProvider.System);

        using var provider = services.BuildServiceProvider();
        AppSession.Services = provider;

        // Verify DatabaseInitializer
        var dbInit = AppSession.GetService<DatabaseInitializer>();
        Assert.NotNull(dbInit);
        Assert.NotNull(AppSession.GetRequiredService<DatabaseInitializer>());

        // Verify TimeProvider
        var timeProvider = AppSession.GetRequiredService<TimeProvider>();
        Assert.NotNull(timeProvider);
        Assert.Same(TimeProvider.System, timeProvider);

        // Verify Application services
        Assert.NotNull(AppSession.GetRequiredService<IAuthService>());
        Assert.NotNull(AppSession.GetRequiredService<IUserService>());
        Assert.NotNull(AppSession.GetRequiredService<IPublicationService>());
        Assert.NotNull(AppSession.GetRequiredService<IRankingService>());
        Assert.NotNull(AppSession.GetRequiredService<IScoreCalculationService>());
        Assert.NotNull(AppSession.GetRequiredService<IReportService>());
        Assert.NotNull(AppSession.GetRequiredService<IPasswordHasher>());

        // Verify Infrastructure repositories
        Assert.NotNull(AppSession.GetRequiredService<IDepartmentRepository>());
        Assert.NotNull(AppSession.GetRequiredService<IUserRepository>());
        Assert.NotNull(AppSession.GetRequiredService<IPublicationRepository>());
        Assert.NotNull(AppSession.GetRequiredService<IAuthorshipRepository>());
        Assert.NotNull(AppSession.GetRequiredService<IAlgorithmConfigRepository>());
        Assert.NotNull(AppSession.GetRequiredService<IScoreResultRepository>());
        Assert.NotNull(AppSession.GetRequiredService<IReportRepository>());
    }

    [Fact]
    public void UnregisteredService_WhenServicesConfigured_BehavesCorrectly()
    {
        var services = new ServiceCollection();
        using var provider = services.BuildServiceProvider();
        AppSession.Services = provider;

        // GetService returns null
        Assert.Null(AppSession.GetService<IUnregisteredService>());

        // GetRequiredService throws InvalidOperationException (from DI container)
        Assert.Throws<InvalidOperationException>(() => AppSession.GetRequiredService<IUnregisteredService>());
    }

    [Fact]
    public async Task ProgramLifecycle_SimulateStartupFailureFallback_CleansUpServices()
    {
        // Simulate Program.cs try-catch fallback logic
        IAuthGateway gateway;
        ServiceProvider? provider = null;
        try
        {
            // Simulate building provider
            var services = new ServiceCollection();
            services.AddInfrastructure("Server=NonExistentServer;Database=BadDb;Connection Timeout=1;");
            services.AddApplication();
            provider = services.BuildServiceProvider();
            AppSession.Services = provider;

            // Simulate failure during initialization
            await Task.Yield();
            throw new InvalidOperationException("Simulated SQL Connection Failure");
        }
        catch
        {
            provider?.Dispose();
            AppSession.Services = null;
            gateway = new DemoAuthGateway();
        }

        // Verify state after failure fallback
        Assert.Null(AppSession.Services);
        Assert.IsType<DemoAuthGateway>(gateway);
        Assert.Null(AppSession.GetService<IAuthService>());
        Assert.Throws<InvalidOperationException>(() => AppSession.GetRequiredService<IAuthService>());
    }

    [Fact]
    public async Task ProgramLifecycle_SimulateNormalTermination_ResetsServicesToNull()
    {
        var services = new ServiceCollection();
        var provider = services.BuildServiceProvider();
        AppSession.Services = provider;

        Assert.NotNull(AppSession.Services);

        // Simulate shutdown block in Program.cs
        if (provider is not null)
        {
            await provider.DisposeAsync();
            AppSession.Services = null;
        }

        Assert.Null(AppSession.Services);
        Assert.Null(AppSession.GetService<IAuthService>());
    }

    [Fact]
    public void Concurrency_MultiThreadedGetServiceAndCurrentUser_ThreadSafeReads()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IUnregisteredService, DummyService>();
        using var provider = services.BuildServiceProvider();
        AppSession.Services = provider;

        var user = new UserDto(
            Guid.NewGuid(), "Concurrent User", "user@epu.edu.vn", UserRole.Lecturer,
            null, null, "CB001", null, null, null, true, DateTime.UtcNow);
        AppSession.CurrentUser = user;

        const int threadCount = 20;
        const int iterationsPerThread = 500;
        var exceptions = new List<Exception>();
        var threads = new List<Thread>();

        for (int i = 0; i < threadCount; i++)
        {
            var t = new Thread(() =>
            {
                try
                {
                    for (int j = 0; j < iterationsPerThread; j++)
                    {
                        var s = AppSession.GetService<IUnregisteredService>();
                        Assert.NotNull(s);
                        var req = AppSession.GetRequiredService<IUnregisteredService>();
                        Assert.NotNull(req);
                        Assert.True(AppSession.IsLoggedIn);
                        Assert.Equal("user@epu.edu.vn", AppSession.CurrentUser?.Email);
                    }
                }
                catch (Exception ex)
                {
                    lock (exceptions)
                    {
                        exceptions.Add(ex);
                    }
                }
            });
            threads.Add(t);
        }

        foreach (var t in threads) t.Start();
        foreach (var t in threads) t.Join();

        Assert.Empty(exceptions);
    }

    private sealed class DummyService : IUnregisteredService { }
}

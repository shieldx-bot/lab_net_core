using System;
using EPU.Research.Application.DTOs;
using EPU.Research.UI.WinForms.Data;
using Microsoft.Extensions.DependencyInjection;

namespace EPU.Research.UI.WinForms;

/// <summary>
/// Quản lý phiên làm việc toàn cục và Service Locator cho DI container trong EPU.Research.UI.WinForms.
/// Cung cấp thông tin phiên đăng nhập (CurrentUser, Gateway) và giải quyết dependencies (Services, GetService, GetRequiredService).
/// </summary>
public static class AppSession
{
    /// <summary>Thông tin người dùng đang đăng nhập.</summary>
    public static UserDto? CurrentUser { get; set; }

    /// <summary>Cổng xác thực đang hoạt động (DatabaseAuthGateway hoặc DemoAuthGateway).</summary>
    public static IAuthGateway? Gateway { get; set; }

    /// <summary>DI ServiceProvider toàn cục do Program.cs cấu hình.</summary>
    public static IServiceProvider? Services { get; set; }

    /// <summary>Kiểm tra xem đã có người dùng đăng nhập hay chưa.</summary>
    public static bool IsLoggedIn => CurrentUser is not null;

    /// <summary>
    /// Lấy dịch vụ T từ DI container. Trả về null nếu Services chưa được gán hoặc dịch vụ chưa được đăng ký.
    /// </summary>
    public static T? GetService<T>() where T : class
        => Services?.GetService<T>();

    /// <summary>
    /// Lấy dịch vụ bắt buộc T từ DI container. Ném InvalidOperationException nếu Services là null hoặc không tìm thấy dịch vụ.
    /// </summary>
    public static T GetRequiredService<T>() where T : class
    {
        var services = Services;
        if (services is null)
            throw new InvalidOperationException("Dịch vụ DI chưa được khởi tạo (AppSession.Services is null).");

        return services.GetRequiredService<T>();
    }
}

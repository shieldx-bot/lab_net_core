using EPU.Research.Application.Services;
using EPU.Research.Infrastructure;
using EPU.Research.Infrastructure.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace EPU.Research.Application;

/// <summary>Đăng ký dịch vụ tầng nghiệp vụ (BLL) vào DI container.</summary>
public static class DependencyInjection
{
    /// <summary>UI/Runner gọi cả AddInfrastructure + AddApplication để có đủ dependency graph.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // ----- Service nghiệp vụ (mỗi phân hệ một service — Single Responsibility, policy.md Mục 5) -----
        services.AddSingleton<IAuthService, AuthService>();
        services.AddSingleton<IUserService, UserService>();
        services.AddSingleton<IAuthorizationService, AuthorizationService>();
        services.AddSingleton<IPublicationService, PublicationService>();
        services.AddSingleton<IScoreCalculationService, ScoreCalculationService>();
        services.AddSingleton<IRankingService, RankingService>();
        services.AddSingleton<IReportService, ReportService>();

        // ----- Bảo mật: BCrypt cost 12 (Mục 9.1 SRS) -----
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();

        // ----- Tích hợp ngoài: HttpClient timeout 5 giây đúng Mục 8.1 -----
        services.AddHttpClient<ICrossrefClient, CrossrefClient>(client =>
            client.Timeout = CrossrefClient.RequestTimeout);
        services.AddHttpClient<IOpenAlexClient, OpenAlexClient>(client =>
            client.Timeout = TimeSpan.FromSeconds(10)); // batch hàng tuần — cho phép rộng hơn

        return services;
    }
}

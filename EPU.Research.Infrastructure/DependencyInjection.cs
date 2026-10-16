using EPU.Research.Infrastructure.Persistence;
using EPU.Research.Infrastructure.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace EPU.Research.Infrastructure;

/// <summary>
/// Đăng ký dịch vụ tầng Data vào DI container (policy.md Mục 1).
/// UI/Runner gọi <c>services.AddInfrastructure(connectionString)</c>.
/// </summary>
public static class DependencyInjection
{
    /// <param name="services">DI container.</param>
    /// <param name="connectionString">
    /// Connection string SQL Server — đọc từ cấu hình, không hard-code (Mục 4.2 SRS, Câu 19).
    /// Ví dụ LocalDB: "Server=(localdb)\MSSQLLocalDB;Database=EPU.Research;Trusted_Connection=True;TrustServerCertificate=True"
    /// </param>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        // Factory giữ nguyên chuỗi kết nối → các kết nối dùng chung Connection Pool (Câu 20)
        services.AddSingleton<IDbConnectionFactory>(new SqlConnectionFactory(connectionString));

        // Khởi tạo lược đồ chạy 1 lần khi ứng dụng start
        services.AddSingleton<DatabaseInitializer>();

        // Repository: Singleton an toàn vì mọi phương thức tự mở/đóng kết nối riêng (stateless)
        services.AddSingleton<IUserRepository, UserRepository>();
        services.AddSingleton<IDepartmentRepository, DepartmentRepository>();
        services.AddSingleton<IPublicationRepository, PublicationRepository>();
        services.AddSingleton<IAuthorshipRepository, AuthorshipRepository>();
        services.AddSingleton<IAlgorithmConfigRepository, AlgorithmConfigRepository>();
        services.AddSingleton<IScoreResultRepository, ScoreResultRepository>();
        services.AddSingleton<IReportRepository, ReportRepository>();

        return services;
    }
}

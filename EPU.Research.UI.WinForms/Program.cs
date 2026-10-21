using EPU.Research.Application;
using EPU.Research.Application.Services;
using EPU.Research.Domain.Entities;
using EPU.Research.Domain.Enums;
using EPU.Research.Infrastructure;
using EPU.Research.Infrastructure.Persistence;
using EPU.Research.Infrastructure.Repositories;
using EPU.Research.UI.WinForms.Data;
using EPU.Research.UI.WinForms.Forms;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Windows.Forms;

namespace EPU.Research.UI.WinForms;

/// <summary>
/// Điểm vào ứng dụng desktop EPU Research Hub.
/// Luồng khởi động: đọc connection string (env EPU_DB_CONNECTION, mặc định LocalDB) →
/// dựng DI → khởi tạo lược đồ idempotent → seed dữ liệu gốc (khoa/bộ môn + admin) →
/// thử kết nối: thành công dùng DatabaseAuthGateway, thất bại rơi về DemoAuthGateway →
/// mở LoginForm (FR-USER-01/02) → HomeForm sau khi đăng nhập thành công.
/// </summary>
internal static class Program
{
    [STAThread]
    private static async Task Main()
    {
        // Tên đầy đủ System.Windows.Forms.Application vì namespace EPU.Research.Application (BLL)
        // gây mơ hồ khi phân giải tên "Application".
        System.Windows.Forms.Application.EnableVisualStyles();
        System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);
        System.Windows.Forms.Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);

        var connectionString = Environment.GetEnvironmentVariable("EPU_DB_CONNECTION")
            ?? @"Server=(localdb)\MSSQLLocalDB;Database=EPU.Research;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True";

        IAuthGateway gateway;
        ServiceProvider? provider = null;
        try
        {
            provider = BuildProvider(connectionString);
            AppSession.Services = provider;
            await provider.GetRequiredService<DatabaseInitializer>().InitializeAsync();
            await SeedReferenceDataAsync(provider);
            gateway = new DatabaseAuthGateway(provider);
        }
        catch
        {
            // Không có SQL Server / CSDL chưa tạo → chạy chế độ demo để UI vẫn dùng được
            provider?.Dispose();
            AppSession.Services = null;
            gateway = new DemoAuthGateway();
        }

        System.Windows.Forms.Application.Run(new LoginForm(gateway));

        if (provider is not null)
        {
            await provider.DisposeAsync();
            AppSession.Services = null;
        }
    }

    /// <summary>Dựng DI container đúng kiến trúc 3 tầng (UI → Application → Infrastructure).</summary>
    private static ServiceProvider BuildProvider(string connectionString)
    {
        var services = new ServiceCollection();
        services.AddLogging(logging => logging.AddConsole().SetMinimumLevel(LogLevel.Warning));
        services.AddInfrastructure(connectionString);
        services.AddApplication();
        services.AddSingleton(TimeProvider.System);
        return services.BuildServiceProvider();
    }

    /// <summary>
    /// Seed dữ liệu gốc (idempotent): cây đơn vị 3 cấp cho dropdown đăng ký
    /// (Cấp 1 = Trường, Cấp 2 = Khoa, Cấp 3 = Bộ môn) + tài khoản quản trị mặc định.
    /// </summary>
    private static async Task SeedReferenceDataAsync(ServiceProvider provider)
    {
        var deptRepo = provider.GetRequiredService<IDepartmentRepository>();
        var userRepo = provider.GetRequiredService<IUserRepository>();
        var hasher = provider.GetRequiredService<IPasswordHasher>();

        // ----- Cây đơn vị: chỉ seed khi bảng trống -----
        var existing = await deptRepo.GetAllAsync();
        if (existing.Count == 0)
        {
            var khoaMap = new Dictionary<string, (Department Khoa, string[] BoMons)>
            {
                ["Khoa Hệ thống điện"] = (new(), new[] { "Bộ môn Hệ thống điện", "Bộ môn Lưới điện thông minh", "Bộ môn Relay bảo vệ" }),
                ["Khoa Công nghệ thông tin"] = (new(), new[] { "Bộ môn Khoa học máy tính", "Bộ môn Hệ thống thông tin", "Bộ môn Mạng & An toàn TT", "Bộ môn Công nghệ phần mềm" }),
                ["Khoa Tự động hóa"] = (new(), new[] { "Bộ môn Tự động hóa", "Bộ môn Điện tử công suất" }),
                ["Khoa Năng lượng"] = (new(), new[] { "Bộ môn Năng lượng tái tạo", "Bộ môn Nhiệt điện" }),
                ["Khoa Điện tử - Viễn thông"] = (new(), new[] { "Bộ môn Điện tử - Viễn thông", "Bộ môn IoT & Embedded" }),
                ["Khoa Kỹ thuật cơ khí"] = (new(), new[] { "Bộ môn Kỹ thuật cơ khí", "Bộ môn Ô tô điện" })
            };

            foreach (var (khoaName, (_, boMons)) in khoaMap)
            {
                var khoa = new Department { DepartmentName = khoaName, Level = 1, ParentId = null };
                await deptRepo.AddAsync(khoa);
                foreach (var bm in boMons)
                    await deptRepo.AddAsync(new Department { DepartmentName = bm, Level = 2, ParentId = khoa.DepartmentId });
            }
        }

        // ----- Tài khoản quản trị mặc định (kích hoạt sẵn) — dùng để duyệt hồ sơ đăng ký -----
        const string adminEmail = "admin@epu.edu.vn";
        if (await userRepo.FindByEmailAsync(adminEmail) is null)
        {
            await userRepo.AddAsync(new User
            {
                FullName = "Quản trị viên hệ thống",
                Email = adminEmail,
                PasswordHash = hasher.Hash("Admin@2024"),
                Role = UserRole.Admin,
                EmployeeId = "CB000000",
                AcademicTitle = "GS.TS",
                IsActive = true,
                ActivatedAt = DateTime.UtcNow
            });
        }

        // ----- Tài khoản test nhanh (123 / 123) -----
        const string testUserEmail = "123";
        if (await userRepo.FindByEmailAsync(testUserEmail) is null)
        {
            await userRepo.AddAsync(new User
            {
                FullName = "Tài khoản kiểm thử",
                Email = testUserEmail,
                PasswordHash = hasher.Hash("123"),
                Role = UserRole.Admin,
                EmployeeId = "CB000123",
                AcademicTitle = "TS",
                IsActive = true,
                ActivatedAt = DateTime.UtcNow
            });
        }
    }
}

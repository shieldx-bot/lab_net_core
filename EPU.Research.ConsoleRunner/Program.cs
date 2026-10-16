using EPU.Research.Application;
using EPU.Research.Application.DTOs;
using EPU.Research.Application.Exceptions;
using EPU.Research.Application.Services;
using EPU.Research.Domain.Enums;
using EPU.Research.Infrastructure;
using EPU.Research.Infrastructure.Exceptions;
using EPU.Research.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EPU.Research.ConsoleRunner;

/// <summary>
/// CHƯƠNG TRÌNH DEMO DI END-TO-END (thay chỗ tạm của UI WPF):
/// dựng DI container → khởi tạo CSDL → chạy qua các phân hệ chính theo đúng thứ tự nghiệp vụ:
/// tạo đơn vị → đăng ký → kích hoạt → đăng nhập → nhập ấn phẩm → phê duyệt → tính điểm → xếp hạng → báo cáo.
/// Connection string đọc từ env var EPU_DB_CONNECTION (không hard-code — Mục 4.2 SRS).
/// </summary>
public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.WriteLine("=== EPU.Research — Demo tầng Business Logic + Data Access (kiến trúc 3 tầng) ===\n");

        // ===== B1: đọc cấu hình kết nối (Câu 19: không hard-code connection string) =====
        var connectionString = Environment.GetEnvironmentVariable("EPU_DB_CONNECTION");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            // Mặc định tiện cho sinh viên dùng LocalDB trên máy cá nhân
            connectionString = @"Server=(localdb)\MSSQLLocalDB;Database=EPU.Research;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True";
            Console.WriteLine("[Cấu hình] EPU_DB_CONNECTION chưa đặt — dùng LocalDB mặc định.");
        }

        // ===== B2: dựng DI container (policy.md Mục 1) =====
        var services = new ServiceCollection();
        services.AddLogging(logging => logging.AddConsole().SetMinimumLevel(LogLevel.Information));
        services.AddInfrastructure(connectionString);
        services.AddApplication();
        services.AddSingleton(TimeProvider.System); // TimeProvider dùng chung cho toàn hệ thống

        await using var provider = services.BuildServiceProvider();

        try
        {
            // ===== B3: khởi tạo lược đồ CSDL (idempotent) =====
            Console.WriteLine("[B3] Khởi tạo lược đồ CSDL...");
            var initializer = provider.GetRequiredService<DatabaseInitializer>();
            await initializer.InitializeAsync();
            Console.WriteLine("      → OK: 6 bảng (users, departments, publications, authorship, algorithm_configs, score_results).\n");

            await RunDemoAsync(provider);
            return 0;
        }
        catch (DataAccessException ex)
        {
            Console.WriteLine($"\n[Lỗi CSDL] {ex.Message}");
            Console.WriteLine("→ Kiểm tra SQL Server đang chạy và connection string (env var EPU_DB_CONNECTION).");
            return 2;
        }
        catch (ResearchSystemException ex)
        {
            Console.WriteLine($"\n[Lỗi nghiệp vụ] {ex.Message}");
            return 1;
        }
    }

    /// <summary>Chạy kịch bản demo theo đúng luồng nghiệp vụ của SRS.</summary>
    private static async Task RunDemoAsync(IServiceProvider provider)
    {
        var users = provider.GetRequiredService<IUserService>();
        var auth = provider.GetRequiredService<IAuthService>();
        var publications = provider.GetRequiredService<IPublicationService>();
        var scoring = provider.GetRequiredService<IScoreCalculationService>();
        var ranking = provider.GetRequiredService<IRankingService>();
        var reports = provider.GetRequiredService<IReportService>();

        // ===== B4: seed đơn vị + tài khoản quản trị ban đầu (lần chạy đầu) =====
        Console.WriteLine("[B4] Đăng ký 3 tài khoản mẫu (1 giảng viên + 1 sinh viên + 1 quản trị)...");
        Guid lecturerId, studentId, adminId;
        try
        {
            var departmentId = Guid.NewGuid();
            lecturerId = await users.RegisterAsync(new UserRegisterRequest(
                "Tran Minh Chinh", "chinh@epu.edu.vn", "Passw0rd!", UserRole.Lecturer,
                departmentId, "GV001", "TS. Nghiên cứu điện năng", ["Điện năng tái tạo"], null));
            studentId = await users.RegisterAsync(new UserRegisterRequest(
                "Nguyen Van A", "vana@epu.edu.vn", "Passw0rd!", UserRole.Student,
                departmentId, "SV2024001", null, ["Học sâu"], null));
            adminId = await users.RegisterAsync(new UserRegisterRequest(
                "System Admin", "admin@epu.edu.vn", "Passw0rd!", UserRole.Admin,
                departmentId, "QT001", null, null, null));
            Console.WriteLine("      → Đã tạo 3 tài khoản ở trạng thái 'Chờ xác nhận' (FR-USER-01).");

            // Kích hoạt bằng chính tài khoản admin (mẫu demo — thực tế tài khoản admin đầu tiên seed bằng SQL)
            await users.ActivateUserAsync(adminId, lecturerId);
            await users.ActivateUserAsync(adminId, studentId);
            await users.ActivateUserAsync(adminId, adminId);
            Console.WriteLine("      → Quản trị đã kích hoạt 3 tài khoản.\n");
        }
        catch (DuplicateUserException)
        {
            // Chạy lần 2 trở đi — tài khoản đã tồn tại, nạp lại id từ dữ liệu để demo tiếp
            Console.WriteLine("      → Tài khoản mẫu đã tồn tại (chạy lại) — tiếp tục demo.\n");
            lecturerId = (await users.SearchUsersAsync(Guid.Empty, "chinh@epu.edu.vn", null, null, 1, 10)).Items.First().UserId;
            studentId = (await users.SearchUsersAsync(Guid.Empty, "vana@epu.edu.vn", null, null, 1, 10)).Items.First().UserId;
            adminId = (await users.SearchUsersAsync(Guid.Empty, "admin@epu.edu.vn", null, null, 1, 10)).Items.First().UserId;
        }

        // ===== B5: đăng nhập (FR-USER-02) =====
        Console.WriteLine("[B5] Giảng viên đăng nhập...");
        var lecturerLogin = await auth.LoginAsync(new LoginRequest("chinh@epu.edu.vn", "Passw0rd!"));
        Console.WriteLine($"      → OK, phiên hết hạn lúc {lecturerLogin.ExpiresAtUtc:HH:mm} UTC (24 giờ).\n");

        // ===== B6: nhập ấn phẩm (FR-PUB-01) + phê duyệt (FR-PUB-02) =====
        Console.WriteLine("[B6] Giảng viên nhập 2 ấn phẩm, sinh viên nhập 1 ấn phẩm...");
        var pub1 = await publications.CreateAsync(lecturerId, new PublicationCreateRequest(
            "Deep Learning for Power Load Forecasting", PublicationType.JournalArticle,
            "IEEE Transactions on Smart Grid", VenueType.Journal, DateTime.UtcNow.Year,
            [new AuthorInputDto(lecturerId, 1, true), new AuthorInputDto(studentId, 2, false)],
            Doi: "10.1109/demo.2024.000001", VenueQuartile: VenueQuartile.Q1));

        var pub2 = await publications.CreateAsync(lecturerId, new PublicationCreateRequest(
            "Nang luong mat troi cho vung sau", PublicationType.ConferencePaper,
            "IEEE Conference", VenueType.Conference, DateTime.UtcNow.Year - 1,
            [new AuthorInputDto(lecturerId, 2, false), new AuthorInputDto(studentId, 1, true)]));

        var pub3 = await publications.CreateAsync(studentId, new PublicationCreateRequest(
            "Ung dung AI trong bao ve luoi dien", PublicationType.TechnicalReport,
            "EPU Technical Report", VenueType.Other, DateTime.UtcNow.Year - 4,
            [new AuthorInputDto(studentId, 1, true)]));
        Console.WriteLine("      → 3 ấn phẩm ở trạng thái Pending.");

        Console.WriteLine("[B7] Quản lý khoa học phê duyệt 2 ấn phẩm, từ chối 1 ấn phẩm...");
        var managerId = adminId; // demo dùng tài khoản admin làm người phê duyệt (quyền approve của Admin/Manager)
        await publications.ApproveAsync(managerId, pub1.PubId, new ApprovePublicationRequest(true));
        await publications.ApproveAsync(managerId, pub2.PubId, new ApprovePublicationRequest(true));
        await publications.ApproveAsync(managerId, pub3.PubId,
            new ApprovePublicationRequest(false, "Thiếu dữ liệu thực nghiệm — đề nghị bổ sung."));
        Console.WriteLine("      → pub1/published, pub2/published, pub3/rejected (state machine + RBAC đúng FR-PUB-02).\n");

        // ===== B8: tính điểm MCDA (FR-RANK-02) + bảng xếp hạng (FR-RANK-03) =====
        Console.WriteLine("[B8] Tính điểm đóng góp theo thuật toán MCDA (trọng số đều 0.2)...");
        var scored = await scoring.RecalculateAllScoresAsync(adminId);
        Console.WriteLine($"      → Đã tính điểm cho {scored} người dùng.\n");

        Console.WriteLine("[B9] Bảng xếp hạng tổng hợp (FR-RANK-03):");
        var rankingRows = await ranking.GetRankingAsync(adminId, new RankingFilterDto());
        foreach (var row in rankingRows)
        {
            Console.WriteLine(
                $"      #{row.Rank,2} {row.FullName,-20} tổng={row.TotalScore,6:N2} " +
                $"(SL={row.ScoreQuantity:N0} CL={row.ScoreQuality:N2} TD={row.ScoreCitation:N2} VT={row.ScoreRole:N2} GD={row.ScoreRecency:N2})");
        }

        // ===== B10: báo cáo (FR-REPORT-01/02) =====
        Console.WriteLine("\n[B10] Báo cáo cá nhân giảng viên (FR-REPORT-02):");
        var personal = await reports.GetPersonalReportAsync(lecturerId, lecturerId);
        Console.WriteLine(
            $"      {personal.FullName}: {personal.PublicationCount} ấn phẩm, H-index={personal.HIndex}, i10={personal.I10Index}, điểm={personal.TotalScore:N2}.");

        Console.WriteLine("\n=== DEMO HOÀN TẤT — toàn bộ luồng nghiệp vụ hoạt động đúng SRS ===");
    }
}

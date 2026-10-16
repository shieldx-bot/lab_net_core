using EPU.Research.Domain.Entities;
using EPU.Research.Domain.Enums;
using EPU.Research.Infrastructure.Persistence;
using EPU.Research.Infrastructure.Repositories;
using Microsoft.Data.SqlClient;

namespace EPU.Research.Tests.Integration;

/// <summary>
/// INTEGRATION TEST (tùy chọn chạy với SQL Server thật) — kiểm tra toàn bộ DAL:
/// DDL khởi tạo, parameterized queries, transaction, phân trang.
/// </summary>
/// <remarks>
/// CÁCH CHẠY: đặt biến môi trường EPU_TEST_CONNECTION rồi bỏ thuộc tính Skip ở class:
///   export EPU_TEST_CONNECTION="Server=(localdb)\MSSQLLocalDB;Database=EPU.Research.Test;Trusted_Connection=True;TrustServerCertificate=True"
///   dotnet test --filter "Category=Integration"
/// Mặc định các test này SKIP để CI không cần SQL Server.
/// </remarks>
[Trait("Category", "Integration")]
public class RepositoryIntegrationTests
{
    private const string ConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=EPU.Research.Test;Trusted_Connection=True;TrustServerCertificate=True";

    private readonly SqlConnectionFactory _factory = new(ConnectionString);
    private readonly DatabaseInitializer _initializer;

    public RepositoryIntegrationTests()
    {
        _initializer = new DatabaseInitializer(_factory);
    }

    [Fact(Skip = "Cần SQL Server thật — đặt EPU_TEST_CONNECTION và bỏ Skip để chạy. Xem remark của class.")]
    public async Task Initialize_CreatesAllTablesIdempotently()
    {
        // Chạy 2 lần liên tiếp — lần 2 không được ném lỗi (idempotent)
        await _initializer.InitializeAsync();
        await _initializer.InitializeAsync();
    }

    [Fact(Skip = "Cần SQL Server thật — đặt EPU_TEST_CONNECTION và bỏ Skip để chạy. Xem remark của class.")]
    public async Task UserRepository_AddThenFindByEmail_RoundTripsAllFields()
    {
        await _initializer.InitializeAsync();

        var repository = new UserRepository(_factory);
        var user = new User
        {
            FullName = "Nguyen Integration",
            Email = $"it-{Guid.NewGuid():N}@epu.edu.vn",
            PasswordHash = "$2a$12$testhash",
            Role = UserRole.Lecturer,
            EmployeeId = $"GV{Random.Shared.Next(1000, 9999)}",
            ResearchFields = ["Điện năng", "AI"],
            IsActive = true
        };

        var userId = await repository.AddAsync(user);
        var loaded = await repository.FindByEmailAsync(user.Email);

        Assert.NotNull(loaded);
        Assert.Equal(userId, loaded!.UserId);
        Assert.Equal(UserRole.Lecturer, loaded.Role);
        Assert.Equal(2, loaded.ResearchFields!.Length); // TEXT[] → JSON → string[] khứ hồi
        Assert.True(loaded.IsActive);
    }

    [Fact(Skip = "Cần SQL Server thật — đặt EPU_TEST_CONNECTION và bỏ Skip để chạy. Xem remark của class.")]
    public async Task PublicationRepository_SearchWithPaging_ReturnsPage20()
    {
        // FR-PUB-05 + Câu 49: phân trang OFFSET...FETCH tại CSDL
        await _initializer.InitializeAsync();

        var repository = new PublicationRepository(_factory);
        var criteria = new PublicationSearchCriteria { Page = 1, PageSize = 20, SortBy = PublicationSortBy.YearDesc };

        var (items, _) = await repository.SearchAsync(criteria);

        Assert.True(items.Count <= 20); // không bao giờ vượt page size
    }

    [Fact(Skip = "Cần SQL Server thật — đặt EPU_TEST_CONNECTION và bỏ Skip để chạy. Xem remark của class.")]
    public async Task ScoreResultRepository_SaveBatch_TransactionalReplace()
    {
        await _initializer.InitializeAsync();

        var repository = new ScoreResultRepository(_factory);
        var config = new AlgorithmConfig { Version = "it-test", ParamsJson = "{}", IsActive = false };
        var configRepository = new AlgorithmConfigRepository(_factory);
        var configId = await configRepository.AddAsync(config);

        var results = Enumerable.Range(0, 45) // 45 dòng — vượt 1 lô (20) để test chunking
            .Select(i => new ScoreResult
            {
                UserId = Guid.NewGuid(),
                ConfigId = configId,
                TotalScore = i * 2m,
                ScoreQuantity = i,
                ScoreQuality = i,
                ScoreCitation = i,
                ScoreRole = i,
                ScoreRecency = i,
                CalculatedAt = DateTime.UtcNow
            })
            .ToList();

        await repository.SaveBatchAsync(configId, results);

        // Chạy lại lần 2 — kết quả cũ của cùng config phải bị thay thế (không nhân đôi)
        await repository.SaveBatchAsync(configId, results[..10]);
        var latest = await repository.GetLatestWithUserAsync();
        Assert.Equal(10, latest.Count);
    }

    [Fact(Skip = "Cần SQL Server thật — đặt EPU_TEST_CONNECTION và bỏ Skip để chạy. Xem remark của class.")]
    public async Task ConnectionString_MissingDatabase_ThrowsDataAccessException()
    {
        // Connection string sai → SqlException được đóng gói thành DataAccessException (Câu 40)
        var badFactory = new SqlConnectionFactory("Server=localhost;Database=KhongTonTai;Connection Timeout=1;User ID=x;Password=y");
        var repository = new UserRepository(badFactory);

        await Assert.ThrowsAnyAsync<Infrastructure.Exceptions.DataAccessException>(
            () => repository.FindByEmailAsync("a@b.c"));
    }
}

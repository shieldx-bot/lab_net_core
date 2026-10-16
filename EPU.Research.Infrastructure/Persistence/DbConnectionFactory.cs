using Microsoft.Data.SqlClient;

namespace EPU.Research.Infrastructure.Persistence;

/// <summary>
/// Factory tạo kết nối CSDL đã mở — đầu vào duy nhất của mọi Repository.
/// </summary>
/// <remarks>
/// Workflow chuẩn ADO.NET (Câu 12, Câu 20 — bộ câu hỏi ôn tập):
/// 1. Tạo SqlConnection từ connection string.
/// 2. OpenAsync — ADO.NET tự lấy kết nối sẵn từ Connection Pool (chi phí thấp).
/// 3. Repository dùng xong sẽ Dispose (await using) — kết nối quay về Pool chứ không
///    đóng vật lý, giúp tái sử dụng và tránh cạn pool.
/// QUAN TRỌNG: connection string phải giữ nguyên vẹn từng ký tự trong toàn bộ vòng đời
/// ứng dụng để các kết nối dùng chung một pool (Mục 4.2/Câu 20 SRS).
/// </remarks>
public interface IDbConnectionFactory
{
    /// <summary>Tạo và mở một SqlConnection mới (từ pool nếu có sẵn).</summary>
    Task<SqlConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken = default);
}

/// <summary>Hiện thực SQL Server của IDbConnectionFactory.</summary>
public sealed class SqlConnectionFactory : IDbConnectionFactory
{
    private readonly string _connectionString;

    /// <param name="connectionString">
    /// Đọc từ cấu hình (env var / appsettings) — tuyệt đối không hard-code trong .cs
    /// (Mục 4.2 SRS, Câu 19: quản lý connection string an toàn).
    /// </param>
    public SqlConnectionFactory(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ArgumentException("Connection string không được rỗng — cấu hình qua env var EPU_DB_CONNECTION.", nameof(connectionString));
        }

        _connectionString = connectionString;
    }

    /// <inheritdoc />
    public async Task<SqlConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken = default)
    {
        var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }
}

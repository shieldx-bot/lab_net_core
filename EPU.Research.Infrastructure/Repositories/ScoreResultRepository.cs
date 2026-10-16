using System.Data;
using System.Text;
using EPU.Research.Domain.Entities;
using EPU.Research.Infrastructure.Exceptions;
using EPU.Research.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;

namespace EPU.Research.Infrastructure.Repositories;

/// <summary>Dòng điểm gộp kèm thông tin người dùng — phục vụ bảng xếp hạng (FR-RANK-03) và báo cáo (FR-REPORT-01).</summary>
public sealed class ScoreWithUserRow
{
    public ScoreResult Score { get; init; } = new();
    public string FullName { get; init; } = string.Empty;
    public string RoleDb { get; init; } = string.Empty;
    public Guid? DepartmentId { get; init; }
    public string? DepartmentName { get; init; }
}

/// <summary>
/// Kho dữ liệu kết quả tính điểm — FR-RANK-02/03/04.
/// Mỗi lần tính lại theo một cấu hình sẽ thay toàn bộ kết quả của cấu hình đó (đảm bảo đồng bộ).
/// </summary>
public interface IScoreResultRepository
{
    /// <summary>
    /// Lưu một lô kết quả trong MỘT giao dịch: xóa kết quả cũ của cấu hình rồi chèn lô mới
    /// (chèn theo lô nhiều dòng để giảm round-trip — tối ưu hiệu năng Câu 49).
    /// </summary>
    Task SaveBatchAsync(int configId, IReadOnlyList<ScoreResult> results, CancellationToken cancellationToken = default);

    /// <summary>
    /// Điểm mới nhất của từng người dùng (JOIN users/departments), sắp giảm dần theo tổng điểm —
    /// dùng cho bảng xếp hạng và trung bình đơn vị trong báo cáo.
    /// </summary>
    Task<IReadOnlyList<ScoreWithUserRow>> GetLatestWithUserAsync(CancellationToken cancellationToken = default);

    /// <summary>Điểm mới nhất của một người dùng (FR-RANK-04).</summary>
    Task<ScoreResult?> GetLatestForUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Lịch sử điểm của người dùng theo thời gian (biểu đồ xu hướng — FR-RANK-04).</summary>
    Task<IReadOnlyList<ScoreResult>> GetHistoryForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}

/// <summary>Hiện thực ADO.NET của IScoreResultRepository.</summary>
public sealed class ScoreResultRepository : IScoreResultRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    /// <summary>Số dòng mỗi lô INSERT: 20 dòng × 10 tham số = 200 tham số — dưới giới hạn 2100 của SQL Server.</summary>
    private const int BatchSize = 20;

    public ScoreResultRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    /// <inheritdoc />
    public async Task SaveBatchAsync(int configId, IReadOnlyList<ScoreResult> results,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            await using (var deleteCommand = new SqlCommand(
                             "DELETE FROM dbo.score_results WHERE config_id = @config_id;", connection, transaction))
            {
                deleteCommand.Parameters.Add("@config_id", SqlDbType.Int).Value = configId;
                await deleteCommand.ExecuteNonQueryAsync(cancellationToken);
            }

            // Chèn theo lô nhiều dòng: INSERT INTO ... VALUES (...), (...), ... giảm chi phí round-trip
            for (var offset = 0; offset < results.Count; offset += BatchSize)
            {
                var chunk = results.Skip(offset).Take(BatchSize).ToList();
                if (chunk.Count == 0)
                {
                    break;
                }

                var (sql, parameters) = BuildBatchInsert(chunk, configId);
                await using var insertCommand = new SqlCommand(sql, connection, transaction);
                insertCommand.Parameters.AddRange(parameters);
                await insertCommand.ExecuteNonQueryAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        }
        catch (SqlException ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            throw new DataAccessException("Lỗi CSDL khi lưu kết quả tính điểm (đã rollback).", ex);
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ScoreWithUserRow>> GetLatestWithUserAsync(CancellationToken cancellationToken = default)
    {
        // CTE + ROW_NUMBER: lấy dòng điểm mới nhất của MỖI người dùng (SQL Server 2012+)
        const string sql = """
            WITH latest AS (
                SELECT sr.*,
                       ROW_NUMBER() OVER (PARTITION BY sr.user_id ORDER BY sr.calculated_at DESC) AS rn
                  FROM dbo.score_results AS sr
                 WHERE sr.config_id = (SELECT TOP 1 config_id FROM dbo.algorithm_configs WHERE is_active = 1)
            )
            SELECT l.result_id, l.user_id, l.config_id, l.total_score, l.score_quantity, l.score_quality,
                   l.score_citation, l.score_role, l.score_recency, l.calculated_at,
                   u.full_name, u.role, u.department_id, d.department_name
              FROM latest AS l
              JOIN dbo.users u ON u.user_id = l.user_id
              LEFT JOIN dbo.departments d ON d.department_id = u.department_id
             WHERE l.rn = 1
             ORDER BY l.total_score DESC;
            """;

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);

            var rows = new List<ScoreWithUserRow>();
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                rows.Add(new ScoreWithUserRow
                {
                    Score = MapScore(reader),
                    FullName = reader.GetString(reader.GetOrdinal("full_name")),
                    RoleDb = reader.GetString(reader.GetOrdinal("role")),
                    DepartmentId = reader.IsDBNull(reader.GetOrdinal("department_id"))
                        ? null
                        : reader.GetGuid(reader.GetOrdinal("department_id")),
                    DepartmentName = reader.IsDBNull(reader.GetOrdinal("department_name"))
                        ? null
                        : reader.GetString(reader.GetOrdinal("department_name"))
                });
            }

            return rows;
        }
        catch (SqlException ex)
        {
            throw new DataAccessException("Lỗi CSDL khi đọc bảng xếp hạng.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<ScoreResult?> GetLatestForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT TOP 1 result_id, user_id, config_id, total_score, score_quantity, score_quality,
                   score_citation, score_role, score_recency, calculated_at
              FROM dbo.score_results
             WHERE user_id = @user_id
             ORDER BY calculated_at DESC;
            """;

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add("@user_id", SqlDbType.UniqueIdentifier).Value = userId;

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            return await reader.ReadAsync(cancellationToken) ? MapScore(reader) : null;
        }
        catch (SqlException ex)
        {
            throw new DataAccessException($"Lỗi CSDL khi đọc điểm của người dùng '{userId}'.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ScoreResult>> GetHistoryForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT result_id, user_id, config_id, total_score, score_quantity, score_quality,
                   score_citation, score_role, score_recency, calculated_at
              FROM dbo.score_results
             WHERE user_id = @user_id
             ORDER BY calculated_at ASC;
            """;

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add("@user_id", SqlDbType.UniqueIdentifier).Value = userId;

            var results = new List<ScoreResult>();
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                results.Add(MapScore(reader));
            }

            return results;
        }
        catch (SqlException ex)
        {
            throw new DataAccessException($"Lỗi CSDL khi đọc lịch sử điểm của '{userId}'.", ex);
        }
    }

    /// <summary>Dựng câu INSERT nhiều dòng + tham số tương ứng (tên tham số duy nhất theo chỉ số dòng).</summary>
    private static (string Sql, SqlParameter[] Parameters) BuildBatchInsert(List<ScoreResult> chunk, int configId)
    {
        var values = new StringBuilder();
        var parameters = new List<SqlParameter>(chunk.Count * 10);

        for (var i = 0; i < chunk.Count; i++)
        {
            var r = chunk[i];
            if (i > 0)
            {
                values.Append(',');
            }

            values.Append($"(@r{i}_id, @r{i}_user, @config_id, @r{i}_total, @r{i}_qty, @r{i}_qual, @r{i}_cite, @r{i}_role, @r{i}_rec, @r{i}_calc)");

            parameters.Add(new SqlParameter($"@r{i}_id", SqlDbType.UniqueIdentifier) { Value = r.ResultId });
            parameters.Add(new SqlParameter($"@r{i}_user", SqlDbType.UniqueIdentifier) { Value = r.UserId });
            parameters.Add(new SqlParameter($"@r{i}_total", SqlDbType.Decimal) { Precision = 5, Scale = 2, Value = r.TotalScore });
            parameters.Add(new SqlParameter($"@r{i}_qty", SqlDbType.Decimal) { Precision = 5, Scale = 2, Value = r.ScoreQuantity });
            parameters.Add(new SqlParameter($"@r{i}_qual", SqlDbType.Decimal) { Precision = 5, Scale = 2, Value = r.ScoreQuality });
            parameters.Add(new SqlParameter($"@r{i}_cite", SqlDbType.Decimal) { Precision = 5, Scale = 2, Value = r.ScoreCitation });
            parameters.Add(new SqlParameter($"@r{i}_role", SqlDbType.Decimal) { Precision = 5, Scale = 2, Value = r.ScoreRole });
            parameters.Add(new SqlParameter($"@r{i}_rec", SqlDbType.Decimal) { Precision = 5, Scale = 2, Value = r.ScoreRecency });
            parameters.Add(new SqlParameter($"@r{i}_calc", SqlDbType.DateTime2) { Value = r.CalculatedAt });
        }

        var sql = "INSERT INTO dbo.score_results\n"
            + "    (result_id, user_id, config_id, total_score, score_quantity, score_quality,\n"
            + "     score_citation, score_role, score_recency, calculated_at)\n"
            + "VALUES " + values + ";";

        parameters.Insert(2, new SqlParameter("@config_id", SqlDbType.Int) { Value = configId });
        return (sql, parameters.ToArray());
    }

    private static ScoreResult MapScore(SqlDataReader reader)
    {
        return new ScoreResult
        {
            ResultId = reader.GetGuid(reader.GetOrdinal("result_id")),
            UserId = reader.GetGuid(reader.GetOrdinal("user_id")),
            ConfigId = reader.GetInt32(reader.GetOrdinal("config_id")),
            TotalScore = reader.GetDecimal(reader.GetOrdinal("total_score")),
            ScoreQuantity = reader.GetDecimal(reader.GetOrdinal("score_quantity")),
            ScoreQuality = reader.GetDecimal(reader.GetOrdinal("score_quality")),
            ScoreCitation = reader.GetDecimal(reader.GetOrdinal("score_citation")),
            ScoreRole = reader.GetDecimal(reader.GetOrdinal("score_role")),
            ScoreRecency = reader.GetDecimal(reader.GetOrdinal("score_recency")),
            CalculatedAt = reader.GetDateTime(reader.GetOrdinal("calculated_at"))
        };
    }
}

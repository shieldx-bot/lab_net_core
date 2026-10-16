using System.Data;
using EPU.Research.Domain.Entities;
using EPU.Research.Infrastructure.Exceptions;
using EPU.Research.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;

namespace EPU.Research.Infrastructure.Repositories;

/// <summary>Kho dữ liệu cấu hình thuật toán MCDA — FR-RANK-01 (lưu theo phiên bản, chỉ 1 bản ghi active).</summary>
public interface IAlgorithmConfigRepository
{
    /// <summary>Cấu hình đang áp dụng (NULL nếu chưa có).</summary>
    Task<AlgorithmConfig?> GetActiveAsync(CancellationToken cancellationToken = default);

    /// <summary>Thêm cấu hình mới (mặc định is_active = 0).</summary>
    Task<int> AddAsync(AlgorithmConfig config, CancellationToken cancellationToken = default);

    /// <summary>
    /// Kích hoạt một cấu hình trong MỘT giao dịch: tắt toàn bộ bản ghi active cũ rồi bật bản ghi mới.
    /// Đảm bảo tại mỗi thời điểm chỉ tồn tại tối đa 1 cấu hình active.
    /// </summary>
    Task ActivateAsync(int configId, CancellationToken cancellationToken = default);
}

/// <summary>Hiện thực ADO.NET của IAlgorithmConfigRepository.</summary>
public sealed class AlgorithmConfigRepository : IAlgorithmConfigRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public AlgorithmConfigRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    /// <inheritdoc />
    public async Task<AlgorithmConfig?> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT config_id, version, params, is_active, created_at FROM dbo.algorithm_configs WHERE is_active = 1;";

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            return await reader.ReadAsync(cancellationToken) ? MapConfig(reader) : null;
        }
        catch (SqlException ex)
        {
            throw new DataAccessException("Lỗi CSDL khi đọc cấu hình thuật toán.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<int> AddAsync(AlgorithmConfig config, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO dbo.algorithm_configs (version, params, is_active)
            OUTPUT INSERTED.config_id
            VALUES (@version, @params, @is_active);
            """;

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add("@version", SqlDbType.NVarChar, 20).Value = config.Version;
            command.Parameters.Add("@params", SqlDbType.NVarChar, -1).Value = config.ParamsJson;
            command.Parameters.Add("@is_active", SqlDbType.Bit).Value = config.IsActive;

            var inserted = await command.ExecuteScalarAsync(cancellationToken);
            return Convert.ToInt32(inserted);
        }
        catch (SqlException ex)
        {
            throw new DataAccessException("Lỗi CSDL khi thêm cấu hình thuật toán.", ex);
        }
    }

    /// <inheritdoc />
    public async Task ActivateAsync(int configId, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            await using (var deactivateCommand = new SqlCommand(
                             "UPDATE dbo.algorithm_configs SET is_active = 0 WHERE is_active = 1;", connection, transaction))
            {
                await deactivateCommand.ExecuteNonQueryAsync(cancellationToken);
            }

            await using (var activateCommand = new SqlCommand(
                             "UPDATE dbo.algorithm_configs SET is_active = 1 WHERE config_id = @config_id;", connection, transaction))
            {
                activateCommand.Parameters.Add("@config_id", SqlDbType.Int).Value = configId;
                await activateCommand.ExecuteNonQueryAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        }
        catch (SqlException ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            throw new DataAccessException($"Lỗi CSDL khi kích hoạt cấu hình '{configId}' (đã rollback).", ex);
        }
    }

    private static AlgorithmConfig MapConfig(SqlDataReader reader)
    {
        return new AlgorithmConfig
        {
            ConfigId = reader.GetInt32(reader.GetOrdinal("config_id")),
            Version = reader.GetString(reader.GetOrdinal("version")),
            ParamsJson = reader.GetString(reader.GetOrdinal("params")),
            IsActive = reader.GetBoolean(reader.GetOrdinal("is_active")),
            CreatedAt = reader.GetDateTime(reader.GetOrdinal("created_at"))
        };
    }
}

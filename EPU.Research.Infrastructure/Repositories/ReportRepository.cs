using System.Data;
using EPU.Research.Domain.Enums;
using EPU.Research.Infrastructure.Exceptions;
using EPU.Research.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;

namespace EPU.Research.Infrastructure.Repositories;

/// <summary>Dòng thống kê số lượng ấn phẩm.</summary>
public sealed class CountRow<TGroup>
{
    public TGroup GroupKey { get; init; } = default!;
    public int Count { get; init; }
}

/// <summary>Dòng thống kê theo đơn vị.</summary>
public sealed class DepartmentCountRow
{
    public Guid? DepartmentId { get; init; }
    public string DepartmentName { get; init; } = "(Chưa xác định)";
    public int Count { get; init; }
}

/// <summary>Dòng top tác giả.</summary>
public sealed class TopAuthorRow
{
    public Guid UserId { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string? DepartmentName { get; init; }
    public int PublicationCount { get; init; }
    public int TotalCitations { get; init; }
}

/// <summary>
/// Kho dữ liệu thống kê tổng hợp — FR-REPORT-01 (báo cáo tổng quan).
/// Toàn bộ là truy vấn GROUP BY tại CSDL để tận dụng index, không tải dữ liệu thô về client.
/// </summary>
public interface IReportRepository
{
    /// <summary>Số ấn phẩm đã công bố theo năm.</summary>
    Task<IReadOnlyList<CountRow<int>>> CountByYearAsync(int? fromYear, int? toYear, CancellationToken cancellationToken = default);

    /// <summary>Số ấn phẩm đã công bố theo loại.</summary>
    Task<IReadOnlyList<CountRow<PublicationType>>> CountByTypeAsync(CancellationToken cancellationToken = default);

    /// <summary>Số ấn phẩm đã công bố theo đơn vị.</summary>
    Task<IReadOnlyList<DepartmentCountRow>> CountByDepartmentAsync(CancellationToken cancellationToken = default);

    /// <summary>Top tác giả theo số ấn phẩm đã công bố (mặc định Top 10 — FR-REPORT-01).</summary>
    Task<IReadOnlyList<TopAuthorRow>> GetTopAuthorsAsync(int top, CancellationToken cancellationToken = default);
}

/// <summary>Hiện thực ADO.NET của IReportRepository.</summary>
public sealed class ReportRepository : IReportRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public ReportRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<CountRow<int>>> CountByYearAsync(int? fromYear, int? toYear,
        CancellationToken cancellationToken = default)
    {
        var conditions = new List<string> { "status = 'published'" };
        if (fromYear.HasValue)
        {
            conditions.Add("publication_year >= @year_from");
        }
        if (toYear.HasValue)
        {
            conditions.Add("publication_year <= @year_to");
        }

        var sql = $"""
            SELECT publication_year, COUNT(*) AS row_count
              FROM dbo.publications
             WHERE {string.Join(" AND ", conditions)}
             GROUP BY publication_year
             ORDER BY publication_year;
            """;

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            if (fromYear.HasValue)
            {
                command.Parameters.Add("@year_from", SqlDbType.Int).Value = fromYear.Value;
            }
            if (toYear.HasValue)
            {
                command.Parameters.Add("@year_to", SqlDbType.Int).Value = toYear.Value;
            }

            return await ReadCountRowsAsync(command, r => r.GetInt32(r.GetOrdinal("publication_year")), cancellationToken);
        }
        catch (SqlException ex)
        {
            throw new DataAccessException("Lỗi CSDL khi thống kê ấn phẩm theo năm.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<CountRow<PublicationType>>> CountByTypeAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT pub_type, COUNT(*) AS row_count
              FROM dbo.publications
             WHERE status = 'published'
             GROUP BY pub_type
             ORDER BY COUNT(*) DESC;
            """;

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            return await ReadCountRowsAsync(command,
                r => EnumMapper.ParsePublicationType(r.GetString(r.GetOrdinal("pub_type"))), cancellationToken);
        }
        catch (SqlException ex)
        {
            throw new DataAccessException("Lỗi CSDL khi thống kê ấn phẩm theo loại.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DepartmentCountRow>> CountByDepartmentAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT d.department_id, d.department_name, COUNT(*) AS row_count
              FROM dbo.publications p
              JOIN dbo.authorship a ON a.pub_id = p.pub_id
              JOIN dbo.users u ON u.user_id = a.user_id
              LEFT JOIN dbo.departments d ON d.department_id = u.department_id
             WHERE p.status = 'published'
             GROUP BY d.department_id, d.department_name
             ORDER BY COUNT(*) DESC;
            """;

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);

            var rows = new List<DepartmentCountRow>();
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                rows.Add(new DepartmentCountRow
                {
                    DepartmentId = reader.IsDBNull(reader.GetOrdinal("department_id"))
                        ? null
                        : reader.GetGuid(reader.GetOrdinal("department_id")),
                    DepartmentName = reader.IsDBNull(reader.GetOrdinal("department_name"))
                        ? "(Chưa xác định)"
                        : reader.GetString(reader.GetOrdinal("department_name")),
                    Count = reader.GetInt32(reader.GetOrdinal("row_count"))
                });
            }

            return rows;
        }
        catch (SqlException ex)
        {
            throw new DataAccessException("Lỗi CSDL khi thống kê ấn phẩm theo đơn vị.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TopAuthorRow>> GetTopAuthorsAsync(int top, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT TOP (@top) u.user_id, u.full_name, d.department_name,
                   COUNT(DISTINCT p.pub_id) AS pub_count,
                   COALESCE(SUM(p.citation_count), 0) AS total_citations
              FROM dbo.users u
              JOIN dbo.authorship a ON a.user_id = u.user_id
              JOIN dbo.publications p ON p.pub_id = a.pub_id AND p.status = 'published'
              LEFT JOIN dbo.departments d ON d.department_id = u.department_id
             GROUP BY u.user_id, u.full_name, d.department_name
             ORDER BY pub_count DESC, total_citations DESC;
            """;

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add("@top", SqlDbType.Int).Value = top;

            var rows = new List<TopAuthorRow>();
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                rows.Add(new TopAuthorRow
                {
                    UserId = reader.GetGuid(reader.GetOrdinal("user_id")),
                    FullName = reader.GetString(reader.GetOrdinal("full_name")),
                    DepartmentName = reader.IsDBNull(reader.GetOrdinal("department_name"))
                        ? null
                        : reader.GetString(reader.GetOrdinal("department_name")),
                    PublicationCount = reader.GetInt32(reader.GetOrdinal("pub_count")),
                    TotalCitations = reader.GetInt32(reader.GetOrdinal("total_citations"))
                });
            }

            return rows;
        }
        catch (SqlException ex)
        {
            throw new DataAccessException("Lỗi CSDL khi thống kê top tác giả.", ex);
        }
    }

    private static async Task<IReadOnlyList<CountRow<TGroup>>> ReadCountRowsAsync<TGroup>(
        SqlCommand command, Func<SqlDataReader, TGroup> keySelector, CancellationToken cancellationToken)
    {
        var rows = new List<CountRow<TGroup>>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(new CountRow<TGroup>
            {
                GroupKey = keySelector(reader),
                Count = reader.GetInt32(reader.GetOrdinal("row_count"))
            });
        }

        return rows;
    }
}

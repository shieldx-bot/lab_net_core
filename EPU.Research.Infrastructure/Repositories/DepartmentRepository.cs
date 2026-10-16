using System.Data;
using EPU.Research.Domain.Entities;
using EPU.Research.Infrastructure.Exceptions;
using EPU.Research.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;

namespace EPU.Research.Infrastructure.Repositories;

/// <summary>Kho dữ liệu đơn vị công tác — phục vụ đăng ký (FR-USER-01) và báo cáo theo đơn vị (FR-REPORT-01).</summary>
public interface IDepartmentRepository
{
    /// <summary>Danh sách toàn bộ đơn vị (bộ lọc UI).</summary>
    Task<IReadOnlyList<Department>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Tìm đơn vị theo id.</summary>
    Task<Department?> FindByIdAsync(Guid departmentId, CancellationToken cancellationToken = default);

    /// <summary>Thêm đơn vị mới (seed dữ liệu ban đầu).</summary>
    Task<Guid> AddAsync(Department department, CancellationToken cancellationToken = default);
}

/// <summary>Hiện thực ADO.NET của IDepartmentRepository.</summary>
public sealed class DepartmentRepository : IDepartmentRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public DepartmentRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Department>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT department_id, department_name, parent_id, level FROM dbo.departments ORDER BY level, department_name;";

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);

            var result = new List<Department>();
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                result.Add(MapDepartment(reader));
            }

            return result;
        }
        catch (SqlException ex)
        {
            throw new DataAccessException("Lỗi CSDL khi đọc danh sách đơn vị.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<Department?> FindByIdAsync(Guid departmentId, CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT department_id, department_name, parent_id, level FROM dbo.departments WHERE department_id = @department_id;";

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add("@department_id", SqlDbType.UniqueIdentifier).Value = departmentId;

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            return await reader.ReadAsync(cancellationToken) ? MapDepartment(reader) : null;
        }
        catch (SqlException ex)
        {
            throw new DataAccessException($"Lỗi CSDL khi tìm đơn vị '{departmentId}'.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<Guid> AddAsync(Department department, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO dbo.departments (department_id, department_name, parent_id, level)
            VALUES (@department_id, @department_name, @parent_id, @level);
            """;

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add("@department_id", SqlDbType.UniqueIdentifier).Value = department.DepartmentId;
            command.Parameters.Add("@department_name", SqlDbType.NVarChar, 255).Value = department.DepartmentName;
            command.Parameters.Add("@parent_id", SqlDbType.UniqueIdentifier).Value =
                (object?)department.ParentId ?? DBNull.Value;
            command.Parameters.Add("@level", SqlDbType.Int).Value = department.Level;
            await command.ExecuteNonQueryAsync(cancellationToken);
            return department.DepartmentId;
        }
        catch (SqlException ex)
        {
            throw new DataAccessException("Lỗi CSDL khi thêm đơn vị.", ex);
        }
    }

    private static Department MapDepartment(SqlDataReader reader)
    {
        return new Department
        {
            DepartmentId = reader.GetGuid(reader.GetOrdinal("department_id")),
            DepartmentName = reader.GetString(reader.GetOrdinal("department_name")),
            ParentId = reader.IsDBNull(reader.GetOrdinal("parent_id"))
                ? null
                : reader.GetGuid(reader.GetOrdinal("parent_id")),
            Level = reader.GetInt32(reader.GetOrdinal("level"))
        };
    }
}

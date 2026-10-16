using System.Data;
using EPU.Research.Domain.Entities;
using EPU.Research.Domain.Enums;
using EPU.Research.Infrastructure.Exceptions;
using EPU.Research.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;

namespace EPU.Research.Infrastructure.Repositories;

/// <summary>
/// Hiện thực IUserRepository bằng ADO.NET (SqlClient).
/// Quy trình chuẩn Connected model (Câu 12): mở kết nối → tạo command + tham số →
/// ExecuteReader/NonQuery → ánh xạ SqlDataReader → Dispose (await using).
/// </summary>
public sealed class UserRepository : IUserRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public UserRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    /// <inheritdoc />
    public async Task<User?> FindByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT user_id, full_name, email, password_hash, role, department_id, employee_id,
                   academic_title, research_fields, orcid_id, created_at, updated_at, is_active,
                   failed_login_attempts, locked_until, activated_at
            FROM dbo.users
            WHERE email = @email;
            """;

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add("@email", SqlDbType.NVarChar, 255).Value = email.Trim().ToLowerInvariant();

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            return await reader.ReadAsync(cancellationToken) ? MapUser(reader) : null;
        }
        catch (SqlException ex)
        {
            throw new DataAccessException($"Lỗi CSDL khi tìm người dùng theo email '{email}'.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<User?> FindByEmployeeIdAsync(string employeeId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT user_id, full_name, email, password_hash, role, department_id, employee_id,
                   academic_title, research_fields, orcid_id, created_at, updated_at, is_active,
                   failed_login_attempts, locked_until, activated_at
            FROM dbo.users
            WHERE employee_id = @employee_id;
            """;

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add("@employee_id", SqlDbType.NVarChar, 20).Value = employeeId.Trim();

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            return await reader.ReadAsync(cancellationToken) ? MapUser(reader) : null;
        }
        catch (SqlException ex)
        {
            throw new DataAccessException($"Lỗi CSDL khi tìm người dùng theo mã số '{employeeId}'.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<User?> FindByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT user_id, full_name, email, password_hash, role, department_id, employee_id,
                   academic_title, research_fields, orcid_id, created_at, updated_at, is_active,
                   failed_login_attempts, locked_until, activated_at
            FROM dbo.users
            WHERE user_id = @user_id;
            """;

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add("@user_id", SqlDbType.UniqueIdentifier).Value = userId;

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            return await reader.ReadAsync(cancellationToken) ? MapUser(reader) : null;
        }
        catch (SqlException ex)
        {
            throw new DataAccessException($"Lỗi CSDL khi tìm người dùng theo id '{userId}'.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<Guid> AddAsync(User user, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO dbo.users
                (user_id, full_name, email, password_hash, role, department_id, employee_id,
                 academic_title, research_fields, orcid_id, created_at, updated_at, is_active,
                 failed_login_attempts, locked_until, activated_at)
            VALUES
                (@user_id, @full_name, @email, @password_hash, @role, @department_id, @employee_id,
                 @academic_title, @research_fields, @orcid_id, @created_at, @updated_at, @is_active,
                 @failed_login_attempts, @locked_until, @activated_at);
            """;

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            FillUserParameters(command, user);
            await command.ExecuteNonQueryAsync(cancellationToken);
            return user.UserId;
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            // Vi phạm unique index (email/employee_id) — tầng BLL dịch thành DuplicateUserException
            throw new DataAccessException("Vi phạm ràng buộc duy nhất (email hoặc mã số đã tồn tại).", ex);
        }
        catch (SqlException ex)
        {
            throw new DataAccessException("Lỗi CSDL khi thêm người dùng mới.", ex);
        }
    }

    /// <inheritdoc />
    public async Task UpdateProfileAsync(User user, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE dbo.users
               SET full_name = @full_name,
                   email = @email,
                   department_id = @department_id,
                   academic_title = @academic_title,
                   research_fields = @research_fields,
                   orcid_id = @orcid_id,
                   is_active = @is_active,
                   updated_at = SYSUTCDATETIME()
             WHERE user_id = @user_id;
            """;

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add("@user_id", SqlDbType.UniqueIdentifier).Value = user.UserId;
            command.Parameters.Add("@full_name", SqlDbType.NVarChar, 255).Value = user.FullName;
            command.Parameters.Add("@email", SqlDbType.NVarChar, 255).Value = user.Email.Trim().ToLowerInvariant();
            command.Parameters.Add("@department_id", SqlDbType.UniqueIdentifier).Value =
                (object?)user.DepartmentId ?? DBNull.Value;
            command.Parameters.Add("@academic_title", SqlDbType.NVarChar, 100).Value =
                (object?)user.AcademicTitle ?? DBNull.Value;
            command.Parameters.Add("@research_fields", SqlDbType.NVarChar, -1).Value =
                (object?)JsonArrayHelper.ToDbJson(user.ResearchFields) ?? DBNull.Value;
            command.Parameters.Add("@orcid_id", SqlDbType.NVarChar, 20).Value =
                (object?)user.OrcidId ?? DBNull.Value;
            command.Parameters.Add("@is_active", SqlDbType.Bit).Value = user.IsActive;

            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (SqlException ex)
        {
            throw new DataAccessException($"Lỗi CSDL khi cập nhật hồ sơ người dùng '{user.UserId}'.", ex);
        }
    }

    /// <inheritdoc />
    public async Task UpdateLoginSecurityAsync(Guid userId, int failedLoginAttempts, DateTime? lockedUntil, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE dbo.users
               SET failed_login_attempts = @failed_login_attempts,
                   locked_until = @locked_until,
                   updated_at = SYSUTCDATETIME()
             WHERE user_id = @user_id;
            """;

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add("@user_id", SqlDbType.UniqueIdentifier).Value = userId;
            command.Parameters.Add("@failed_login_attempts", SqlDbType.Int).Value = failedLoginAttempts;
            command.Parameters.Add("@locked_until", SqlDbType.DateTime2).Value = (object?)lockedUntil ?? DBNull.Value;
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (SqlException ex)
        {
            throw new DataAccessException($"Lỗi CSDL khi cập nhật trạng thái bảo mật đăng nhập '{userId}'.", ex);
        }
    }

    /// <inheritdoc />
    public async Task SetActiveAsync(Guid userId, bool isActive, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE dbo.users
               SET is_active = @is_active,
                   activated_at = CASE WHEN @is_active = 1 AND activated_at IS NULL THEN SYSUTCDATETIME() ELSE activated_at END,
                   updated_at = SYSUTCDATETIME()
             WHERE user_id = @user_id;
            """;

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add("@user_id", SqlDbType.UniqueIdentifier).Value = userId;
            command.Parameters.Add("@is_active", SqlDbType.Bit).Value = isActive;
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (SqlException ex)
        {
            throw new DataAccessException($"Lỗi CSDL khi đổi trạng thái hoạt động của người dùng '{userId}'.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<(IReadOnlyList<User> Items, int TotalCount)> SearchAsync(
        string? keyword, UserRole? role, Guid? departmentId, int page, int pageSize,
        CancellationToken cancellationToken = default)
    {
        // Điều kiện WHERE dựng từ whitelist kiểu dữ liệu cố định — giá trị người dùng luôn đi qua tham số
        var conditions = new List<string>();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            conditions.Add("(full_name LIKE @keyword OR email LIKE @keyword OR employee_id LIKE @keyword)");
        }
        if (role.HasValue)
        {
            conditions.Add("role = @role");
        }
        if (departmentId.HasValue)
        {
            conditions.Add("department_id = @department_id");
        }

        var whereClause = conditions.Count == 0 ? string.Empty : " WHERE " + string.Join(" AND ", conditions);
        var offset = (page - 1) * pageSize;

        // COUNT(*) OVER() cho tổng số dòng trong cùng 1 lượt đọc (tiết kiệm 1 round-trip — hiệu năng Câu 49)
        var sql = $"""
            SELECT user_id, full_name, email, password_hash, role, department_id, employee_id,
                   academic_title, research_fields, orcid_id, created_at, updated_at, is_active,
                   failed_login_attempts, locked_until, activated_at,
                   COUNT(*) OVER() AS total_count
            FROM dbo.users{whereClause}
            ORDER BY created_at DESC
            OFFSET @offset ROWS FETCH NEXT @page_size ROWS ONLY;
            """;

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                command.Parameters.Add("@keyword", SqlDbType.NVarChar, 255).Value = $"%{keyword.Trim()}%";
            }
            if (role.HasValue)
            {
                command.Parameters.Add("@role", SqlDbType.NVarChar, 20).Value = role.Value.ToDb();
            }
            if (departmentId.HasValue)
            {
                command.Parameters.Add("@department_id", SqlDbType.UniqueIdentifier).Value = departmentId.Value;
            }
            command.Parameters.Add("@offset", SqlDbType.Int).Value = offset;
            command.Parameters.Add("@page_size", SqlDbType.Int).Value = pageSize;

            var users = new List<User>();
            int totalCount = 0;

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                totalCount = reader.GetInt32(reader.GetOrdinal("total_count"));
                users.Add(MapUser(reader));
            }

            return (users, totalCount);
        }
        catch (SqlException ex)
        {
            throw new DataAccessException("Lỗi CSDL khi tra cứu danh sách người dùng.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT user_id, full_name, email, password_hash, role, department_id, employee_id,
                   academic_title, research_fields, orcid_id, created_at, updated_at, is_active,
                   failed_login_attempts, locked_until, activated_at
            FROM dbo.users;
            """;

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);

            var users = new List<User>();
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                users.Add(MapUser(reader));
            }

            return users;
        }
        catch (SqlException ex)
        {
            throw new DataAccessException("Lỗi CSDL khi đọc toàn bộ người dùng.", ex);
        }
    }

    /// <summary>Đóng gói bộ tham số dùng chung cho INSERT.</summary>
    private static void FillUserParameters(SqlCommand command, User user)
    {
        command.Parameters.Add("@user_id", SqlDbType.UniqueIdentifier).Value = user.UserId;
        command.Parameters.Add("@full_name", SqlDbType.NVarChar, 255).Value = user.FullName;
        command.Parameters.Add("@email", SqlDbType.NVarChar, 255).Value = user.Email.Trim().ToLowerInvariant();
        command.Parameters.Add("@password_hash", SqlDbType.NVarChar, 255).Value = user.PasswordHash;
        command.Parameters.Add("@role", SqlDbType.NVarChar, 20).Value = user.Role.ToDb();
        command.Parameters.Add("@department_id", SqlDbType.UniqueIdentifier).Value =
            (object?)user.DepartmentId ?? DBNull.Value;
        command.Parameters.Add("@employee_id", SqlDbType.NVarChar, 20).Value =
            (object?)user.EmployeeId ?? DBNull.Value;
        command.Parameters.Add("@academic_title", SqlDbType.NVarChar, 100).Value =
            (object?)user.AcademicTitle ?? DBNull.Value;
        command.Parameters.Add("@research_fields", SqlDbType.NVarChar, -1).Value =
            (object?)JsonArrayHelper.ToDbJson(user.ResearchFields) ?? DBNull.Value;
        command.Parameters.Add("@orcid_id", SqlDbType.NVarChar, 20).Value =
            (object?)user.OrcidId ?? DBNull.Value;
        command.Parameters.Add("@created_at", SqlDbType.DateTime2).Value = user.CreatedAt;
        command.Parameters.Add("@updated_at", SqlDbType.DateTime2).Value = user.UpdatedAt;
        command.Parameters.Add("@is_active", SqlDbType.Bit).Value = user.IsActive;
        command.Parameters.Add("@failed_login_attempts", SqlDbType.Int).Value = user.FailedLoginAttempts;
        command.Parameters.Add("@locked_until", SqlDbType.DateTime2).Value = (object?)user.LockedUntil ?? DBNull.Value;
        command.Parameters.Add("@activated_at", SqlDbType.DateTime2).Value = (object?)user.ActivatedAt ?? DBNull.Value;
    }

    /// <summary>
    /// Ánh xạ dòng SqlDataReader → Entity User. Thứ tự cột khớp các câu SELECT ở trên.
    /// </summary>
    private static User MapUser(SqlDataReader reader)
    {
        return new User
        {
            UserId = reader.GetGuid(reader.GetOrdinal("user_id")),
            FullName = reader.GetString(reader.GetOrdinal("full_name")),
            Email = reader.GetString(reader.GetOrdinal("email")),
            PasswordHash = reader.GetString(reader.GetOrdinal("password_hash")),
            Role = EnumMapper.ParseUserRole(reader.GetString(reader.GetOrdinal("role"))),
            DepartmentId = reader.IsDBNull(reader.GetOrdinal("department_id"))
                ? null
                : reader.GetGuid(reader.GetOrdinal("department_id")),
            EmployeeId = reader.IsDBNull(reader.GetOrdinal("employee_id"))
                ? null
                : reader.GetString(reader.GetOrdinal("employee_id")),
            AcademicTitle = reader.IsDBNull(reader.GetOrdinal("academic_title"))
                ? null
                : reader.GetString(reader.GetOrdinal("academic_title")),
            ResearchFields = JsonArrayHelper.FromDbJson(
                reader.IsDBNull(reader.GetOrdinal("research_fields"))
                    ? null
                    : reader.GetString(reader.GetOrdinal("research_fields"))),
            OrcidId = reader.IsDBNull(reader.GetOrdinal("orcid_id"))
                ? null
                : reader.GetString(reader.GetOrdinal("orcid_id")),
            CreatedAt = reader.GetDateTime(reader.GetOrdinal("created_at")),
            UpdatedAt = reader.GetDateTime(reader.GetOrdinal("updated_at")),
            IsActive = reader.GetBoolean(reader.GetOrdinal("is_active")),
            FailedLoginAttempts = reader.GetInt32(reader.GetOrdinal("failed_login_attempts")),
            LockedUntil = reader.IsDBNull(reader.GetOrdinal("locked_until"))
                ? null
                : reader.GetDateTime(reader.GetOrdinal("locked_until")),
            ActivatedAt = reader.IsDBNull(reader.GetOrdinal("activated_at"))
                ? null
                : reader.GetDateTime(reader.GetOrdinal("activated_at"))
        };
    }
}

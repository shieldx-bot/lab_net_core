using System.Data;
using EPU.Research.Domain.Entities;
using EPU.Research.Infrastructure.Exceptions;
using EPU.Research.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;

namespace EPU.Research.Infrastructure.Repositories;

/// <summary>Kho dữ liệu quan hệ tác giả — phục vụ chi tiết ấn phẩm (FR-PUB-06) và tính điểm (FR-RANK-02).</summary>
public interface IAuthorshipRepository
{
    /// <summary>Danh sách tác giả của một ấn phẩm (sắp theo thứ tự tác giả).</summary>
    Task<IReadOnlyList<Authorship>> ListByPublicationAsync(Guid pubId, CancellationToken cancellationToken = default);

    /// <summary>Danh sách bản ghi authorship của một người dùng (điểm chi tiết cá nhân — FR-RANK-04).</summary>
    Task<IReadOnlyList<Authorship>> ListByUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Toàn bộ bản ghi authorship (batch tính điểm FR-RANK-02 — quy mô lab).</summary>
    Task<IReadOnlyList<Authorship>> ListAllAsync(CancellationToken cancellationToken = default);
}

/// <summary>Hiện thực ADO.NET của IAuthorshipRepository.</summary>
public sealed class AuthorshipRepository : IAuthorshipRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    private const string AuthorshipColumns = """
        SELECT authorship_id, pub_id, user_id, author_order, is_corresponding, credit_roles
        """;

    public AuthorshipRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Authorship>> ListByPublicationAsync(Guid pubId, CancellationToken cancellationToken = default)
    {
        var sql = AuthorshipColumns + " FROM dbo.authorship WHERE pub_id = @pub_id ORDER BY author_order;";

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add("@pub_id", SqlDbType.UniqueIdentifier).Value = pubId;
            return await ReadAllAsync(command, cancellationToken);
        }
        catch (SqlException ex)
        {
            throw new DataAccessException($"Lỗi CSDL khi đọc tác giả của ấn phẩm '{pubId}'.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Authorship>> ListByUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var sql = AuthorshipColumns + " FROM dbo.authorship WHERE user_id = @user_id ORDER BY author_order;";

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add("@user_id", SqlDbType.UniqueIdentifier).Value = userId;
            return await ReadAllAsync(command, cancellationToken);
        }
        catch (SqlException ex)
        {
            throw new DataAccessException($"Lỗi CSDL khi đọc ấn phẩm của người dùng '{userId}'.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Authorship>> ListAllAsync(CancellationToken cancellationToken = default)
    {
        var sql = AuthorshipColumns + " FROM dbo.authorship;";

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            return await ReadAllAsync(command, cancellationToken);
        }
        catch (SqlException ex)
        {
            throw new DataAccessException("Lỗi CSDL khi đọc toàn bộ authorship.", ex);
        }
    }

    private static async Task<IReadOnlyList<Authorship>> ReadAllAsync(SqlCommand command, CancellationToken cancellationToken)
    {
        var result = new List<Authorship>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            result.Add(new Authorship
            {
                AuthorshipId = reader.GetGuid(reader.GetOrdinal("authorship_id")),
                PubId = reader.GetGuid(reader.GetOrdinal("pub_id")),
                UserId = reader.GetGuid(reader.GetOrdinal("user_id")),
                AuthorOrder = reader.GetInt32(reader.GetOrdinal("author_order")),
                IsCorresponding = reader.GetBoolean(reader.GetOrdinal("is_corresponding")),
                CreditRoles = JsonArrayHelper.FromDbJson(
                    reader.IsDBNull(reader.GetOrdinal("credit_roles"))
                        ? null
                        : reader.GetString(reader.GetOrdinal("credit_roles")))
            });
        }

        return result;
    }
}

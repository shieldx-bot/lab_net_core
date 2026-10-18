using System.Data;
using System.Text;
using EPU.Research.Domain.Entities;
using EPU.Research.Domain.Enums;
using EPU.Research.Infrastructure.Exceptions;
using EPU.Research.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;

namespace EPU.Research.Infrastructure.Repositories;

/// <summary>Hiện thực ADO.NET của IPublicationRepository.</summary>
public sealed class PublicationRepository : IPublicationRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public PublicationRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    /// <inheritdoc />
    public async Task<Guid> AddWithAuthorshipsAsync(Publication publication, IReadOnlyList<Authorship> authorships,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        // Giao dịch (Câu 48): INSERT publications + INSERT authorship phải cùng thành công hoặc cùng hủy
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            const string insertPubSql = """
                INSERT INTO dbo.publications
                    (pub_id, title, title_en, abstract, keywords, pub_type, venue_name, venue_type,
                     venue_quartile, impact_factor, publication_year, volume, issue, pages, doi, issn,
                     isbn, url, citation_count, status, created_by, created_at, updated_at)
                VALUES
                    (@pub_id, @title, @title_en, @abstract, @keywords, @pub_type, @venue_name, @venue_type,
                     @venue_quartile, @impact_factor, @publication_year, @volume, @issue, @pages, @doi, @issn,
                     @isbn, @url, @citation_count, @status, @created_by, @created_at, @updated_at);
                """;

            await using (var command = new SqlCommand(insertPubSql, connection, transaction))
            {
                FillPublicationParameters(command, publication);
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            const string insertAuthorSql = """
                INSERT INTO dbo.authorship (authorship_id, pub_id, user_id, author_order, is_corresponding, credit_roles)
                VALUES (@authorship_id, @pub_id, @user_id, @author_order, @is_corresponding, @credit_roles);
                """;

            foreach (var authorship in authorships)
            {
                await using var command = new SqlCommand(insertAuthorSql, connection, transaction);
                command.Parameters.Add("@authorship_id", SqlDbType.UniqueIdentifier).Value = authorship.AuthorshipId;
                command.Parameters.Add("@pub_id", SqlDbType.UniqueIdentifier).Value = authorship.PubId;
                command.Parameters.Add("@user_id", SqlDbType.UniqueIdentifier).Value = authorship.UserId;
                command.Parameters.Add("@author_order", SqlDbType.Int).Value = authorship.AuthorOrder;
                command.Parameters.Add("@is_corresponding", SqlDbType.Bit).Value = authorship.IsCorresponding;
                command.Parameters.Add("@credit_roles", SqlDbType.NVarChar, -1).Value =
                    (object?)JsonArrayHelper.ToDbJson(authorship.CreditRoles) ?? DBNull.Value;
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            return publication.PubId;
        }
        catch (Exception ex) when (ex is SqlException or DBConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken); // ACID — Rollback toàn bộ khi có lỗi
            throw new DataAccessException("Lỗi CSDL khi lưu ấn phẩm mới (đã rollback giao dịch).", ex);
        }
    }

    /// <inheritdoc />
    public async Task UpdateCoreWithAuthorshipsAsync(Publication publication, IReadOnlyList<Authorship> authorships,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            const string updateSql = """
                UPDATE dbo.publications
                   SET title = @title, title_en = @title_en, abstract = @abstract, keywords = @keywords,
                       pub_type = @pub_type, venue_name = @venue_name, venue_type = @venue_type,
                       venue_quartile = @venue_quartile, impact_factor = @impact_factor,
                       publication_year = @publication_year, volume = @volume, issue = @issue, pages = @pages,
                       doi = @doi, issn = @issn, isbn = @isbn, url = @url, updated_at = SYSUTCDATETIME()
                 WHERE pub_id = @pub_id;
                """;

            await using (var command = new SqlCommand(updateSql, connection, transaction))
            {
                FillPublicationParameters(command, publication);
                command.Parameters["@citation_count"].Value = publication.CitationCount; // không đổi nhưng cần tồn tại
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            // Thay mới danh sách tác giả: xóa hết rồi chèn lại (đơn giản, an toàn ràng buộc UNIQUE)
            await using (var deleteCommand = new SqlCommand("DELETE FROM dbo.authorship WHERE pub_id = @pub_id;", connection, transaction))
            {
                deleteCommand.Parameters.Add("@pub_id", SqlDbType.UniqueIdentifier).Value = publication.PubId;
                await deleteCommand.ExecuteNonQueryAsync(cancellationToken);
            }

            const string insertAuthorSql = """
                INSERT INTO dbo.authorship (authorship_id, pub_id, user_id, author_order, is_corresponding, credit_roles)
                VALUES (@authorship_id, @pub_id, @user_id, @author_order, @is_corresponding, @credit_roles);
                """;

            foreach (var authorship in authorships)
            {
                await using var command = new SqlCommand(insertAuthorSql, connection, transaction);
                command.Parameters.Add("@authorship_id", SqlDbType.UniqueIdentifier).Value = authorship.AuthorshipId;
                command.Parameters.Add("@pub_id", SqlDbType.UniqueIdentifier).Value = authorship.PubId;
                command.Parameters.Add("@user_id", SqlDbType.UniqueIdentifier).Value = authorship.UserId;
                command.Parameters.Add("@author_order", SqlDbType.Int).Value = authorship.AuthorOrder;
                command.Parameters.Add("@is_corresponding", SqlDbType.Bit).Value = authorship.IsCorresponding;
                command.Parameters.Add("@credit_roles", SqlDbType.NVarChar, -1).Value =
                    (object?)JsonArrayHelper.ToDbJson(authorship.CreditRoles) ?? DBNull.Value;
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is SqlException or DBConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            throw new DataAccessException("Lỗi CSDL khi cập nhật ấn phẩm (đã rollback giao dịch).", ex);
        }
    }

    /// <inheritdoc />
    public async Task<Publication?> FindByIdAsync(Guid pubId, CancellationToken cancellationToken = default)
    {
        const string sql = PublicationColumns + " FROM dbo.publications WHERE pub_id = @pub_id;";

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add("@pub_id", SqlDbType.UniqueIdentifier).Value = pubId;

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            return await reader.ReadAsync(cancellationToken) ? MapPublication(reader) : null;
        }
        catch (SqlException ex)
        {
            throw new DataAccessException($"Lỗi CSDL khi tìm ấn phẩm '{pubId}'.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<Publication?> FindByDoiAsync(string doi, CancellationToken cancellationToken = default)
    {
        const string sql = PublicationColumns + " FROM dbo.publications WHERE doi = @doi;";

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add("@doi", SqlDbType.NVarChar, 255).Value = doi.Trim();

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            return await reader.ReadAsync(cancellationToken) ? MapPublication(reader) : null;
        }
        catch (SqlException ex)
        {
            throw new DataAccessException($"Lỗi CSDL khi tìm ấn phẩm theo DOI '{doi}'.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<int> UpdateStatusAsync(Guid pubId, PublicationStatus status, string? rejectionReason,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE dbo.publications
               SET status = @status,
                   rejection_reason = @rejection_reason,
                   updated_at = SYSUTCDATETIME()
             WHERE pub_id = @pub_id;
            """;

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add("@pub_id", SqlDbType.UniqueIdentifier).Value = pubId;
            command.Parameters.Add("@status", SqlDbType.NVarChar, 20).Value = status.ToDb();
            command.Parameters.Add("@rejection_reason", SqlDbType.NVarChar, 1000).Value =
                (object?)rejectionReason ?? DBNull.Value;
            return await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (SqlException ex)
        {
            throw new DataAccessException($"Lỗi CSDL khi đổi trạng thái ấn phẩm '{pubId}'.", ex);
        }
    }

    /// <inheritdoc />
    public async Task UpdateCitationCountAsync(Guid pubId, int citationCount, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE dbo.publications
               SET citation_count = @citation_count,
                   citation_updated_at = SYSUTCDATETIME(),
                   updated_at = SYSUTCDATETIME()
             WHERE pub_id = @pub_id;
            """;

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add("@pub_id", SqlDbType.UniqueIdentifier).Value = pubId;
            command.Parameters.Add("@citation_count", SqlDbType.Int).Value = citationCount;
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (SqlException ex)
        {
            throw new DataAccessException($"Lỗi CSDL khi cập nhật trích dẫn ấn phẩm '{pubId}'.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<(IReadOnlyList<PublicationSearchRow> Items, int TotalCount)> SearchAsync(PublicationSearchCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        // ===== Bước 1: dựng WHERE từ điều kiện cố định — giá trị luôn đi qua tham số (chống SQL Injection) =====
        var conditions = new List<string>();
        var parameters = new List<SqlParameter>();

        var statuses = criteria.Statuses.Count == 0
            ? new[] { PublicationStatus.Published }
            : criteria.Statuses;

        var statusNames = string.Join(", ", statuses.Select((_, i) => $"@status{i}"));
        conditions.Add($"status IN ({statusNames})");
        for (var i = 0; i < statuses.Count; i++)
        {
            parameters.Add(new SqlParameter($"@status{i}", SqlDbType.NVarChar, 20) { Value = statuses[i].ToDb() });
        }

        if (!string.IsNullOrWhiteSpace(criteria.Keyword))
        {
            conditions.Add("(title LIKE @keyword OR abstract LIKE @keyword OR title_en LIKE @keyword)");
            parameters.Add(new SqlParameter("@keyword", SqlDbType.NVarChar, 400) { Value = $"%{criteria.Keyword.Trim()}%" });
        }

        if (!string.IsNullOrWhiteSpace(criteria.AuthorName))
        {
            // EXISTS tránh nhân bản dòng khi 1 ấn phẩm có nhiều tác giả khớp
            conditions.Add("""
                EXISTS (SELECT 1 FROM dbo.authorship ax
                        JOIN dbo.users ux ON ux.user_id = ax.user_id
                        WHERE ax.pub_id = p.pub_id AND ux.full_name LIKE @author_name)
                """);
            parameters.Add(new SqlParameter("@author_name", SqlDbType.NVarChar, 255) { Value = $"%{criteria.AuthorName.Trim()}%" });
        }

        if (!string.IsNullOrWhiteSpace(criteria.VenueNameKeyword))
        {
            conditions.Add("venue_name LIKE @venue_name");
            parameters.Add(new SqlParameter("@venue_name", SqlDbType.NVarChar, 500) { Value = $"%{criteria.VenueNameKeyword.Trim()}%" });
        }

        if (!string.IsNullOrWhiteSpace(criteria.FieldKeyword))
        {
            conditions.Add("keywords LIKE @field_keyword");
            parameters.Add(new SqlParameter("@field_keyword", SqlDbType.NVarChar, 400) { Value = $"%{criteria.FieldKeyword.Trim()}%" });
        }

        if (criteria.PubType.HasValue)
        {
            conditions.Add("pub_type = @pub_type");
            parameters.Add(new SqlParameter("@pub_type", SqlDbType.NVarChar, 30) { Value = criteria.PubType.Value.ToDb() });
        }

        if (criteria.VenueType.HasValue)
        {
            conditions.Add("venue_type = @venue_type");
            parameters.Add(new SqlParameter("@venue_type", SqlDbType.NVarChar, 20) { Value = criteria.VenueType.Value.ToDb() });
        }

        if (criteria.VenueQuartile.HasValue)
        {
            conditions.Add("venue_quartile = @venue_quartile");
            parameters.Add(new SqlParameter("@venue_quartile", SqlDbType.NVarChar, 2) { Value = criteria.VenueQuartile.Value.ToDb() });
        }

        if (criteria.YearFrom.HasValue)
        {
            conditions.Add("publication_year >= @year_from");
            parameters.Add(new SqlParameter("@year_from", SqlDbType.Int) { Value = criteria.YearFrom.Value });
        }

        if (criteria.YearTo.HasValue)
        {
            conditions.Add("publication_year <= @year_to");
            parameters.Add(new SqlParameter("@year_to", SqlDbType.Int) { Value = criteria.YearTo.Value });
        }

        // ===== Bước 2: ORDER BY từ whitelist cố định (FR-PUB-05 + FR-PUB-08) =====
        var orderBy = criteria.SortBy switch
        {
            PublicationSortBy.YearDesc => "publication_year DESC, created_at DESC",
            PublicationSortBy.YearAsc => "publication_year ASC, created_at DESC",
            PublicationSortBy.CitationsDesc => "citation_count DESC, publication_year DESC",
            PublicationSortBy.ImpactFactorDesc => "impact_factor DESC, citation_count DESC, publication_year DESC",
            // MCDA bài báo chưa lưu tại CSDL — xấp xỉ bằng quartile + trích dẫn (whitelist an toàn SQL injection)
            PublicationSortBy.McdaDesc => "CASE venue_quartile WHEN 'Q1' THEN 1 WHEN 'Q2' THEN 2 WHEN 'Q3' THEN 3 WHEN 'Q4' THEN 4 ELSE 5 END ASC, " +
                 "citation_count DESC, publication_year DESC",
            _ => "CASE venue_quartile WHEN 'Q1' THEN 1 WHEN 'Q2' THEN 2 WHEN 'Q3' THEN 3 WHEN 'Q4' THEN 4 ELSE 5 END ASC, " +
                 "citation_count DESC, publication_year DESC" // relevance: Q1 → Q4 rồi trích dẫn giảm dần
        };

        var whereClause = " WHERE " + string.Join(" AND ", conditions);
        var offset = (criteria.Page - 1) * criteria.PageSize;

        var sql = $"""
            SELECT {PublicationColumnsCommaP}, COUNT(*) OVER() AS total_count,
                   (SELECT STRING_AGG(u.full_name, ', ') WITHIN GROUP (ORDER BY a.author_order)
                      FROM dbo.authorship a
                      JOIN dbo.users u ON u.user_id = a.user_id
                     WHERE a.pub_id = p.pub_id) AS authors_brief
              FROM dbo.publications AS p{whereClause}
             ORDER BY {orderBy}
             OFFSET @offset ROWS FETCH NEXT @page_size ROWS ONLY;
            """;

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.AddRange(parameters.ToArray());
            command.Parameters.Add("@offset", SqlDbType.Int).Value = offset;
            command.Parameters.Add("@page_size", SqlDbType.Int).Value = criteria.PageSize;

            var items = new List<PublicationSearchRow>();
            int totalCount = 0;

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                totalCount = reader.GetInt32(reader.GetOrdinal("total_count"));
                items.Add(new PublicationSearchRow
                {
                    Publication = MapPublication(reader),
                    AuthorsBrief = reader.IsDBNull(reader.GetOrdinal("authors_brief"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("authors_brief"))
                });
            }

            return (items, totalCount);
        }
        catch (SqlException ex)
        {
            throw new DataAccessException("Lỗi CSDL khi tìm kiếm ấn phẩm.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Publication>> SearchExternalAsync(string keyword, int take,
        CancellationToken cancellationToken = default)
    {
        var sql = """
            SELECT TOP (@take) p.pub_id, p.title, p.title_en, p.abstract, p.keywords, p.pub_type, p.venue_name, p.venue_type,
                   p.venue_quartile, p.impact_factor, p.publication_year, p.volume, p.issue, p.pages, p.doi, p.issn,
                   p.isbn, p.url, p.citation_count, p.citation_updated_at, p.status, p.rejection_reason, p.created_by,
                   p.created_at, p.updated_at
              FROM dbo.publications AS p
             WHERE p.status = 'published'
               AND (p.title LIKE @keyword OR p.abstract LIKE @keyword OR p.keywords LIKE @keyword)
             ORDER BY CASE venue_quartile WHEN 'Q1' THEN 1 WHEN 'Q2' THEN 2 WHEN 'Q3' THEN 3 WHEN 'Q4' THEN 4 ELSE 5 END ASC,
                      citation_count DESC,
                      publication_year DESC;
            """;

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add("@take", SqlDbType.Int).Value = take;
            command.Parameters.Add("@keyword", SqlDbType.NVarChar, 400).Value = $"%{keyword.Trim()}%";

            var items = new List<Publication>();
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                items.Add(MapPublication(reader));
            }

            return items;
        }
        catch (SqlException ex)
        {
            throw new DataAccessException("Lỗi CSDL khi tra cứu ấn phẩm công khai.", ex);
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Publication>> GetAllApprovedAsync(CancellationToken cancellationToken = default)
    {
        var sql = PublicationColumns + " FROM dbo.publications WHERE status = 'published';";

        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await using var command = new SqlCommand(sql, connection);

            var items = new List<Publication>();
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                items.Add(MapPublication(reader));
            }

            return items;
        }
        catch (SqlException ex)
        {
            throw new DataAccessException("Lỗi CSDL khi đọc toàn bộ ấn phẩm đã công bố.", ex);
        }
    }

    // ---------- Hằng số cột dùng chung cho SELECT ----------
    private const string PublicationColumns = """
        SELECT pub_id, title, title_en, abstract, keywords, pub_type, venue_name, venue_type,
               venue_quartile, impact_factor, publication_year, volume, issue, pages, doi, issn,
               isbn, url, citation_count, citation_updated_at, status, rejection_reason, created_by,
               created_at, updated_at
        """;

    private const string PublicationColumnsCommaP = """
        p.pub_id, p.title, p.title_en, p.abstract, p.keywords, p.pub_type, p.venue_name, p.venue_type,
        p.venue_quartile, p.impact_factor, p.publication_year, p.volume, p.issue, p.pages, p.doi, p.issn,
        p.isbn, p.url, p.citation_count, p.citation_updated_at, p.status, p.rejection_reason, p.created_by,
        p.created_at, p.updated_at
        """;

    private static void FillPublicationParameters(SqlCommand command, Publication publication)
    {
        command.Parameters.Add("@pub_id", SqlDbType.UniqueIdentifier).Value = publication.PubId;
        command.Parameters.Add("@title", SqlDbType.NVarChar, -1).Value = publication.Title;
        command.Parameters.Add("@title_en", SqlDbType.NVarChar, -1).Value = (object?)publication.TitleEn ?? DBNull.Value;
        command.Parameters.Add("@abstract", SqlDbType.NVarChar, -1).Value = (object?)publication.Abstract ?? DBNull.Value;
        command.Parameters.Add("@keywords", SqlDbType.NVarChar, -1).Value =
            (object?)JsonArrayHelper.ToDbJson(publication.Keywords) ?? DBNull.Value;
        command.Parameters.Add("@pub_type", SqlDbType.NVarChar, 30).Value = publication.PubType.ToDb();
        command.Parameters.Add("@venue_name", SqlDbType.NVarChar, 500).Value = publication.VenueName;
        command.Parameters.Add("@venue_type", SqlDbType.NVarChar, 20).Value = publication.VenueType.ToDb();
        command.Parameters.Add("@venue_quartile", SqlDbType.NVarChar, 2).Value =
            (object?)publication.VenueQuartile?.ToDb() ?? DBNull.Value;
        command.Parameters.Add("@impact_factor", SqlDbType.Decimal).Value =
            (object?)publication.ImpactFactor ?? DBNull.Value;
        command.Parameters["@impact_factor"].Precision = 6;
        command.Parameters["@impact_factor"].Scale = 3;
        command.Parameters.Add("@publication_year", SqlDbType.Int).Value = publication.PublicationYear;
        command.Parameters.Add("@volume", SqlDbType.NVarChar, 50).Value = (object?)publication.Volume ?? DBNull.Value;
        command.Parameters.Add("@issue", SqlDbType.NVarChar, 50).Value = (object?)publication.Issue ?? DBNull.Value;
        command.Parameters.Add("@pages", SqlDbType.NVarChar, 50).Value = (object?)publication.Pages ?? DBNull.Value;
        command.Parameters.Add("@doi", SqlDbType.NVarChar, 255).Value = (object?)publication.Doi ?? DBNull.Value;
        command.Parameters.Add("@issn", SqlDbType.NVarChar, 20).Value = (object?)publication.Issn ?? DBNull.Value;
        command.Parameters.Add("@isbn", SqlDbType.NVarChar, 20).Value = (object?)publication.Isbn ?? DBNull.Value;
        command.Parameters.Add("@url", SqlDbType.NVarChar, -1).Value = (object?)publication.Url ?? DBNull.Value;
        command.Parameters.Add("@citation_count", SqlDbType.Int).Value = publication.CitationCount;
        command.Parameters.Add("@status", SqlDbType.NVarChar, 20).Value = publication.Status.ToDb();
        command.Parameters.Add("@created_by", SqlDbType.UniqueIdentifier).Value = publication.CreatedBy;
        command.Parameters.Add("@created_at", SqlDbType.DateTime2).Value = publication.CreatedAt;
        command.Parameters.Add("@updated_at", SqlDbType.DateTime2).Value = publication.UpdatedAt;
    }

    private static Publication MapPublication(SqlDataReader reader)
    {
        var publication = new Publication
        {
            PubId = reader.GetGuid(reader.GetOrdinal("pub_id")),
            Title = reader.GetString(reader.GetOrdinal("title")),
            TitleEn = reader.IsDBNull(reader.GetOrdinal("title_en")) ? null : reader.GetString(reader.GetOrdinal("title_en")),
            Abstract = reader.IsDBNull(reader.GetOrdinal("abstract")) ? null : reader.GetString(reader.GetOrdinal("abstract")),
            Keywords = JsonArrayHelper.FromDbJson(
                reader.IsDBNull(reader.GetOrdinal("keywords")) ? null : reader.GetString(reader.GetOrdinal("keywords"))),
            PubType = EnumMapper.ParsePublicationType(reader.GetString(reader.GetOrdinal("pub_type"))),
            VenueName = reader.GetString(reader.GetOrdinal("venue_name")),
            VenueType = EnumMapper.ParseVenueType(reader.GetString(reader.GetOrdinal("venue_type"))),
            VenueQuartile = EnumMapper.ParseVenueQuartileOrNull(
                reader.IsDBNull(reader.GetOrdinal("venue_quartile")) ? null : reader.GetString(reader.GetOrdinal("venue_quartile"))),
            ImpactFactor = reader.IsDBNull(reader.GetOrdinal("impact_factor"))
                ? null
                : reader.GetDecimal(reader.GetOrdinal("impact_factor")),
            PublicationYear = reader.GetInt32(reader.GetOrdinal("publication_year")),
            Volume = reader.IsDBNull(reader.GetOrdinal("volume")) ? null : reader.GetString(reader.GetOrdinal("volume")),
            Issue = reader.IsDBNull(reader.GetOrdinal("issue")) ? null : reader.GetString(reader.GetOrdinal("issue")),
            Pages = reader.IsDBNull(reader.GetOrdinal("pages")) ? null : reader.GetString(reader.GetOrdinal("pages")),
            Doi = reader.IsDBNull(reader.GetOrdinal("doi")) ? null : reader.GetString(reader.GetOrdinal("doi")),
            Issn = reader.IsDBNull(reader.GetOrdinal("issn")) ? null : reader.GetString(reader.GetOrdinal("issn")),
            Isbn = reader.IsDBNull(reader.GetOrdinal("isbn")) ? null : reader.GetString(reader.GetOrdinal("isbn")),
            Url = reader.IsDBNull(reader.GetOrdinal("url")) ? null : reader.GetString(reader.GetOrdinal("url")),
            CitationCount = reader.GetInt32(reader.GetOrdinal("citation_count")),
            CitationUpdatedAt = reader.IsDBNull(reader.GetOrdinal("citation_updated_at"))
                ? null
                : reader.GetDateTime(reader.GetOrdinal("citation_updated_at")),
            RejectionReason = reader.IsDBNull(reader.GetOrdinal("rejection_reason"))
                ? null
                : reader.GetString(reader.GetOrdinal("rejection_reason")),
            CreatedBy = reader.GetGuid(reader.GetOrdinal("created_by")),
            CreatedAt = reader.GetDateTime(reader.GetOrdinal("created_at")),
            UpdatedAt = reader.GetDateTime(reader.GetOrdinal("updated_at"))
        };

        // Hydration từ CSDL — đi qua cổng riêng, không dùng state machine nghiệp vụ
        publication.SetStatusFromPersistence(
            EnumMapper.ParsePublicationStatus(reader.GetString(reader.GetOrdinal("status"))));

        return publication;
    }
}

using Microsoft.Data.SqlClient;

namespace EPU.Research.Infrastructure.Persistence;

/// <summary>
/// Khởi tạo lược đồ CSDL SQL Server theo đúng Mục 6.1 SRS — chạy idempotent
/// (an toàn khi gọi lại nhiều lần, chỉ tạo bảng/index còn thiếu).
/// </summary>
/// <remarks>
/// Quy ước mapping kiểu dữ liệu từ SRS (đặc tả gốc viết cho PostgreSQL) sang SQL Server:
///   UUID     → UNIQUEIDENTIFIER (Guid sinh phía ứng dụng)
///   TEXT[]   → NVARCHAR(MAX) chứa mảng JSON (cột: keywords, research_fields, credit_roles)
///   JSONB    → NVARCHAR(MAX) + CHECK (value IS JSON)   (cột: params)
///   ENUM     → NVARCHAR + CHECK constraint             (cột: role, pub_type, venue_type, ...)
///   TIMESTAMP→ DATETIME2 DEFAULT SYSUTCDATETIME()
/// Bổ sung so với SRS (nêu rõ tại docs/TECHNICAL_DESIGN.md - Mục "Giả định"):
///   users.failed_login_attempts, users.locked_until → khoá tài khoản server-side (FR-USER-02, policy.md Mục 9)
///   users.activated_at                               → trạng thái "Chờ xác nhận" (FR-USER-01)
///   publications.rejection_reason                    → ghi chú lý do từ chối (FR-PUB-02)
/// Yêu cầu: SQL Server 2017+ (dùng STRING_AGG và IS JSON).
/// </remarks>
public sealed class DatabaseInitializer
{
    private readonly IDbConnectionFactory _connectionFactory;

    public DatabaseInitializer(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    /// <summary>JSON tham số mặc định của thuật toán MCDA — trọng số đều 0.2 (tổng = 1.0, FR-RANK-01).</summary>
    public const string DefaultAlgorithmParamsJson =
        """
        {
          "weights": { "alpha": 0.2, "beta": 0.2, "gamma": 0.2, "delta": 0.2, "epsilon": 0.2 },
          "qualityMapQuartile": { "Q1": 100, "Q2": 75, "Q3": 50, "Q4": 25, "NA": 10 },
          "qualityMapPubType": { "journal_article": 10, "conference_paper": 20, "book": 60, "book_chapter": 40, "thesis": 50, "technical_report": 30 },
          "quantityScorePerPublication": 10,
          "citationScorePerCitation": 2,
          "roleScoreFirstAuthor": 100,
          "roleScoreSecondAuthor": 70,
          "roleScoreOtherAuthor": 50,
          "roleScoreCorrespondingBonus": 10,
          "recencyWindowYears": 5
        }
        """;

    private const string SchemaScript = """
        IF OBJECT_ID(N'dbo.departments', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.departments (
                department_id    UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_departments PRIMARY KEY DEFAULT NEWID(),
                department_name  NVARCHAR(255)    NOT NULL,
                parent_id        UNIQUEIDENTIFIER NULL CONSTRAINT FK_departments_parent REFERENCES dbo.departments(department_id),
                level            INT              NOT NULL CONSTRAINT CK_departments_level CHECK (level IN (0, 1, 2))
            );
        END;

        IF OBJECT_ID(N'dbo.users', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.users (
                user_id               UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_users PRIMARY KEY DEFAULT NEWID(),
                full_name             NVARCHAR(255)    NOT NULL,
                email                 NVARCHAR(255)    NOT NULL,
                password_hash         NVARCHAR(255)    NOT NULL,
                role                  NVARCHAR(20)     NOT NULL CONSTRAINT CK_users_role CHECK (role IN ('admin','manager','lecturer','student')),
                department_id         UNIQUEIDENTIFIER NULL CONSTRAINT FK_users_department REFERENCES dbo.departments(department_id),
                employee_id           NVARCHAR(20)     NULL,
                academic_title        NVARCHAR(100)    NULL,
                research_fields       NVARCHAR(MAX)    NULL,          -- mảng JSON (map TEXT[] của SRS)
                orcid_id              NVARCHAR(20)     NULL,
                created_at            DATETIME2(3)     NOT NULL CONSTRAINT DF_users_created DEFAULT SYSUTCDATETIME(),
                updated_at            DATETIME2(3)     NOT NULL CONSTRAINT DF_users_updated DEFAULT SYSUTCDATETIME(),
                is_active             BIT              NOT NULL CONSTRAINT DF_users_active DEFAULT 1,
                failed_login_attempts INT              NOT NULL CONSTRAINT DF_users_failed DEFAULT 0,  -- bổ sung: FR-USER-02
                locked_until          DATETIME2(3)     NULL,                                                            -- bổ sung: FR-USER-02
                activated_at          DATETIME2(3)     NULL                                                             -- bổ sung: FR-USER-01
            );
            CREATE UNIQUE INDEX UX_users_email ON dbo.users (email);
            CREATE UNIQUE INDEX UX_users_employee_id ON dbo.users (employee_id) WHERE employee_id IS NOT NULL;
        END;

        IF OBJECT_ID(N'dbo.publications', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.publications (
                pub_id              UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_publications PRIMARY KEY DEFAULT NEWID(),
                title               NVARCHAR(MAX)    NOT NULL,
                title_en            NVARCHAR(MAX)    NULL,
                abstract            NVARCHAR(MAX)    NULL,
                keywords            NVARCHAR(MAX)    NULL,           -- mảng JSON (map TEXT[] của SRS)
                pub_type            NVARCHAR(30)     NOT NULL CONSTRAINT CK_publications_type CHECK (pub_type IN ('journal_article','conference_paper','book','book_chapter','thesis','technical_report')),
                venue_name          NVARCHAR(500)    NOT NULL,
                venue_type          NVARCHAR(20)     NOT NULL CONSTRAINT CK_publications_venue_type CHECK (venue_type IN ('journal','conference','book','other')),
                venue_quartile      NVARCHAR(2)      NULL CONSTRAINT CK_publications_quartile CHECK (venue_quartile IN ('Q1','Q2','Q3','Q4','NA')),
                impact_factor       DECIMAL(6,3)     NULL CONSTRAINT CK_publications_if CHECK (impact_factor >= 0),
                publication_year    INT              NOT NULL CONSTRAINT CK_publications_year CHECK (publication_year BETWEEN 1900 AND 2100),
                volume              NVARCHAR(50)     NULL,
                issue               NVARCHAR(50)     NULL,
                pages               NVARCHAR(50)     NULL,
                doi                 NVARCHAR(255)    NULL,
                issn                NVARCHAR(20)     NULL,
                isbn                NVARCHAR(20)     NULL,
                url                 NVARCHAR(MAX)    NULL,
                citation_count      INT              NOT NULL CONSTRAINT DF_publications_citations DEFAULT 0 CONSTRAINT CK_publications_citations CHECK (citation_count >= 0),
                citation_updated_at DATETIME2(3)     NULL,
                status              NVARCHAR(20)     NOT NULL CONSTRAINT DF_publications_status DEFAULT 'pending' CONSTRAINT CK_publications_status CHECK (status IN ('pending','published','rejected','deleted')),
                rejection_reason    NVARCHAR(1000)   NULL,            -- bổ sung: FR-PUB-02
                created_by          UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_publications_creator REFERENCES dbo.users(user_id),
                created_at          DATETIME2(3)     NOT NULL CONSTRAINT DF_publications_created DEFAULT SYSUTCDATETIME(),
                updated_at          DATETIME2(3)     NOT NULL CONSTRAINT DF_publications_updated DEFAULT SYSUTCDATETIME()
            );
            -- DOI UNIQUE nhưng cho phép nhiều NULL: filtered unique index (Mục 6.1 SRS)
            CREATE UNIQUE INDEX UX_publications_doi ON dbo.publications (doi) WHERE doi IS NOT NULL;
            CREATE INDEX IX_publications_status_year ON dbo.publications (status, publication_year DESC);
            CREATE INDEX IX_publications_created_by ON dbo.publications (created_by);
        END;

        IF OBJECT_ID(N'dbo.authorship', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.authorship (
                authorship_id    UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_authorship PRIMARY KEY DEFAULT NEWID(),
                pub_id           UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_authorship_pub REFERENCES dbo.publications(pub_id),
                user_id          UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_authorship_user REFERENCES dbo.users(user_id),
                author_order     INT              NOT NULL CONSTRAINT CK_authorship_order CHECK (author_order >= 1),
                is_corresponding BIT              NOT NULL CONSTRAINT DF_authorship_corresponding DEFAULT 0,
                credit_roles     NVARCHAR(MAX)    NULL            -- mảng JSON (map TEXT[] của SRS)
            );
            -- Ràng buộc toàn vẹn Mục 6.2: không có 2 bản ghi authorship trùng (pub_id, user_id)
            CREATE UNIQUE INDEX UX_authorship_pub_user ON dbo.authorship (pub_id, user_id);
            CREATE INDEX IX_authorship_user ON dbo.authorship (user_id);
        END;

        IF OBJECT_ID(N'dbo.algorithm_configs', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.algorithm_configs (
                config_id   INT            IDENTITY(1,1) CONSTRAINT PK_algorithm_configs PRIMARY KEY,
                version     NVARCHAR(20)   NOT NULL,
                params      NVARCHAR(MAX)  NOT NULL CONSTRAINT CK_algorithm_configs_json CHECK (params IS JSON),
                is_active   BIT            NOT NULL CONSTRAINT DF_algorithm_configs_active DEFAULT 0,
                created_at  DATETIME2(3)   NOT NULL CONSTRAINT DF_algorithm_configs_created DEFAULT SYSUTCDATETIME()
            );
        END;

        IF OBJECT_ID(N'dbo.score_results', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.score_results (
                result_id       UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_score_results PRIMARY KEY DEFAULT NEWID(),
                user_id         UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_score_results_user REFERENCES dbo.users(user_id),
                config_id       INT              NOT NULL CONSTRAINT FK_score_results_config REFERENCES dbo.algorithm_configs(config_id),
                total_score     DECIMAL(5,2)     NOT NULL CONSTRAINT CK_score_total CHECK (total_score >= 0 AND total_score <= 100),
                score_quantity  DECIMAL(5,2)     NOT NULL CONSTRAINT CK_score_quantity CHECK (score_quantity >= 0 AND score_quantity <= 100),
                score_quality   DECIMAL(5,2)     NOT NULL CONSTRAINT CK_score_quality CHECK (score_quality >= 0 AND score_quality <= 100),
                score_citation  DECIMAL(5,2)     NOT NULL CONSTRAINT CK_score_citation CHECK (score_citation >= 0 AND score_citation <= 100),
                score_role      DECIMAL(5,2)     NOT NULL CONSTRAINT CK_score_role CHECK (score_role >= 0 AND score_role <= 100),
                score_recency   DECIMAL(5,2)     NOT NULL CONSTRAINT CK_score_recency CHECK (score_recency >= 0 AND score_recency <= 100),
                calculated_at   DATETIME2(3)     NOT NULL CONSTRAINT DF_score_calculated DEFAULT SYSUTCDATETIME()
            );
            CREATE INDEX IX_score_results_user_config ON dbo.score_results (user_id, config_id, calculated_at DESC);
        END;
        """;

    /// <summary>
    /// Tạo lược đồ + seed cấu hình thuật toán mặc định nếu chưa có.
    /// Ném <see cref="Exceptions.DataAccessException"/> nếu CSDL không truy cập được.
    /// </summary>
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

            await using (var schemaCommand = new SqlCommand(SchemaScript, connection))
            {
                await schemaCommand.ExecuteNonQueryAsync(cancellationToken);
            }

            // Seed cấu hình thuật toán mặc định (đều 0.2) khi CSDL còn trống — FR-RANK-01
            const string seedSql = """
                IF NOT EXISTS (SELECT 1 FROM dbo.algorithm_configs WHERE is_active = 1)
                    INSERT INTO dbo.algorithm_configs (version, params, is_active)
                    VALUES (@version, @params, 1);
                """;
            await using var seedCommand = new SqlCommand(seedSql, connection);
            seedCommand.Parameters.AddWithValue("@version", "v1.0-default");
            seedCommand.Parameters.AddWithValue("@params", DefaultAlgorithmParamsJson);
            await seedCommand.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (SqlException ex)
        {
            // Đóng gói lỗi CSDL thành DataAccessException, giữ inner exception (Câu 40 SRS)
            throw new Exceptions.DataAccessException(
                "Không thể khởi tạo lược đồ CSDL. Kiểm tra connection string và quyền của tài khoản CSDL.", ex);
        }
    }
}

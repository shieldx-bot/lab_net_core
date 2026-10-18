namespace EPU.Research.Domain.Enums;

/// <summary>
/// Loại ấn phẩm khoa học (FR-PUB-01, Mục 6.1 bảng publications SRS).
/// Cột CSDL: pub_type (NVARCHAR + CHECK constraint).
/// </summary>
public enum PublicationType
{
    JournalArticle = 0,   // 'journal_article'  — bài báo tạp chí
    ConferencePaper = 1,  // 'conference_paper' — bài báo hội nghị
    Book = 2,             // 'book'             — sách
    BookChapter = 3,      // 'book_chapter'     — chương sách
    Thesis = 4,           // 'thesis'           — luận văn
    TechnicalReport = 5   // 'technical_report' — báo cáo kỹ thuật
}

/// <summary>
/// Loại nơi xuất bản (Mục 6.1 bảng publications SRS).
/// Cột CSDL: venue_type ('journal','conference','book','other').
/// </summary>
public enum VenueType
{
    Journal = 0,
    Conference = 1,
    Book = 2,
    Other = 3
}

/// <summary>
/// Xếp hạng tạp chí theo Scimago/Web of Science (Mục 10 SRS).
/// Cột CSDL: venue_quartile ('Q1','Q2','Q3','Q4','NA'); NULL khi không áp dụng.
/// </summary>
public enum VenueQuartile
{
    Q1 = 0,
    Q2 = 1,
    Q3 = 2,
    Q4 = 3,
    NA = 4
}

/// <summary>
/// Trạng thái vòng đời ấn phẩm — state machine tường minh theo policy.md Mục 5.
/// Cột CSDL: status ('pending','published','rejected','deleted') — Mục 6.1 SRS.
/// Luồng hợp lệ: Pending → Published | Rejected; Pending → Deleted (xóa mềm FR-PUB-04).
/// </summary>
public enum PublicationStatus
{
    Pending = 0,    // 'pending'   — chờ phê duyệt
    Published = 1,  // 'published' — đã công bố
    Rejected = 2,   // 'rejected'  — bị từ chối
    Deleted = 3     // 'deleted'   — đã xóa mềm (soft delete)
}

/// <summary>
/// Kiểu sắp xếp kết quả tìm kiếm ấn phẩm (FR-PUB-05).
/// Dùng whitelist khi map sang ORDER BY trong SQL để chống SQL Injection.
/// </summary>
public enum PublicationSortBy
{
    /// <summary>Mức độ liên quan: xếp hạng tạp chí (Q1→Q4) rồi số trích dẫn giảm dần (FR-PUB-08).</summary>
    Relevance = 0,

    /// <summary>Năm xuất bản giảm dần.</summary>
    YearDesc = 1,

    /// <summary>Năm xuất bản tăng dần.</summary>
    YearAsc = 2,

    /// <summary>Số trích dẫn giảm dần — "Nhiều trích dẫn nhất" (FR-PUB-08).</summary>
    CitationsDesc = 3,

    /// <summary>Impact Factor giảm dần — "IF cao nhất".</summary>
    ImpactFactorDesc = 4,

    /// <summary>Điểm MCDA ước tính của bài báo giảm dần (quartile + IF + trích dẫn).</summary>
    McdaDesc = 5
}

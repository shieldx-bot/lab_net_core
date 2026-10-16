using System.Globalization;
using EPU.Research.Domain.Enums;
using EPU.Research.Infrastructure.Exceptions;

namespace EPU.Research.Infrastructure.Persistence;

/// <summary>
/// Bộ chuyển đổi Enum ↔ chuỗi lưu trong CSDL (các cột ENUM dạng NVARCHAR + CHECK của SRS Mục 6.1).
/// Map tường minh 2 chiều để tránh lệch tên giữa code và CHECK constraint.
/// </summary>
public static class EnumMapper
{
    // ---------- UserRole ----------
    public static string ToDb(this UserRole value) => value switch
    {
        UserRole.Admin => "admin",
        UserRole.Manager => "manager",
        UserRole.Lecturer => "lecturer",
        UserRole.Student => "student",
        _ => throw new DataMappingException($"UserRole không hợp lệ: {value}", null!)
    };

    public static UserRole ParseUserRole(string? dbValue)
    {
        return (dbValue?.Trim().ToLower(CultureInfo.InvariantCulture)) switch
        {
            "admin" => UserRole.Admin,
            "manager" => UserRole.Manager,
            "lecturer" => UserRole.Lecturer,
            "student" => UserRole.Student,
            _ => throw new DataMappingException($"Giá trị role không nhận dạng được trong CSDL: '{dbValue}'", null!)
        };
    }

    // ---------- PublicationType ----------
    public static string ToDb(this PublicationType value) => value switch
    {
        PublicationType.JournalArticle => "journal_article",
        PublicationType.ConferencePaper => "conference_paper",
        PublicationType.Book => "book",
        PublicationType.BookChapter => "book_chapter",
        PublicationType.Thesis => "thesis",
        PublicationType.TechnicalReport => "technical_report",
        _ => throw new DataMappingException($"PublicationType không hợp lệ: {value}", null!)
    };

    public static PublicationType ParsePublicationType(string? dbValue)
    {
        return (dbValue?.Trim().ToLower(CultureInfo.InvariantCulture)) switch
        {
            "journal_article" => PublicationType.JournalArticle,
            "conference_paper" => PublicationType.ConferencePaper,
            "book" => PublicationType.Book,
            "book_chapter" => PublicationType.BookChapter,
            "thesis" => PublicationType.Thesis,
            "technical_report" => PublicationType.TechnicalReport,
            _ => throw new DataMappingException($"Giá trị pub_type không nhận dạng được trong CSDL: '{dbValue}'", null!)
        };
    }

    // ---------- VenueType ----------
    public static string ToDb(this VenueType value) => value switch
    {
        VenueType.Journal => "journal",
        VenueType.Conference => "conference",
        VenueType.Book => "book",
        VenueType.Other => "other",
        _ => throw new DataMappingException($"VenueType không hợp lệ: {value}", null!)
    };

    public static VenueType ParseVenueType(string? dbValue)
    {
        return (dbValue?.Trim().ToLower(CultureInfo.InvariantCulture)) switch
        {
            "journal" => VenueType.Journal,
            "conference" => VenueType.Conference,
            "book" => VenueType.Book,
            "other" => VenueType.Other,
            _ => throw new DataMappingException($"Giá trị venue_type không nhận dạng được trong CSDL: '{dbValue}'", null!)
        };
    }

    // ---------- VenueQuartile ----------
    public static string ToDb(this VenueQuartile value) => value switch
    {
        VenueQuartile.Q1 => "Q1",
        VenueQuartile.Q2 => "Q2",
        VenueQuartile.Q3 => "Q3",
        VenueQuartile.Q4 => "Q4",
        VenueQuartile.NA => "NA",
        _ => throw new DataMappingException($"VenueQuartile không hợp lệ: {value}", null!)
    };

    public static VenueQuartile? ParseVenueQuartileOrNull(string? dbValue)
    {
        if (string.IsNullOrWhiteSpace(dbValue))
        {
            return null;
        }

        return dbValue.Trim().ToUpper(CultureInfo.InvariantCulture) switch
        {
            "Q1" => VenueQuartile.Q1,
            "Q2" => VenueQuartile.Q2,
            "Q3" => VenueQuartile.Q3,
            "Q4" => VenueQuartile.Q4,
            "NA" => VenueQuartile.NA,
            _ => throw new DataMappingException($"Giá trị venue_quartile không nhận dạng được trong CSDL: '{dbValue}'", null!)
        };
    }

    // ---------- PublicationStatus ----------
    public static string ToDb(this PublicationStatus value) => value switch
    {
        PublicationStatus.Pending => "pending",
        PublicationStatus.Published => "published",
        PublicationStatus.Rejected => "rejected",
        PublicationStatus.Deleted => "deleted",
        _ => throw new DataMappingException($"PublicationStatus không hợp lệ: {value}", null!)
    };

    public static PublicationStatus ParsePublicationStatus(string? dbValue)
    {
        return (dbValue?.Trim().ToLower(CultureInfo.InvariantCulture)) switch
        {
            "pending" => PublicationStatus.Pending,
            "published" => PublicationStatus.Published,
            "rejected" => PublicationStatus.Rejected,
            "deleted" => PublicationStatus.Deleted,
            _ => throw new DataMappingException($"Giá trị status không nhận dạng được trong CSDL: '{dbValue}'", null!)
        };
    }
}

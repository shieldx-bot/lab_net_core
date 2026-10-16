using EPU.Research.Application.DTOs;
using EPU.Research.Domain.Entities;
using EPU.Research.Domain.Enums;

namespace EPU.Research.Tests.Helpers;

/// <summary>
/// TimeProvider cố định cho unit test — kiểm soát chính xác thời gian để test
/// logic khoá 15 phút, phiên 24 giờ, cửa sổ gần đây... mà không phụ thuộc đồng hồ thật.
/// </summary>
public sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    public static readonly FixedTimeProvider Default = new(new DateTimeOffset(2026, 10, 15, 0, 0, 0, TimeSpan.Zero));

    public override DateTimeOffset GetUtcNow() => utcNow;

    /// <summary>Di chuyển thời gian ảo (dùng trong test khoá tài khoản).</summary>
    public void Advance(TimeSpan span) => utcNow = utcNow.Add(span);
}

/// <summary>
/// Password hasher giả lập cho unit test — nhanh (không BCrypt ~250ms),
/// ánh xạ 1-1 "hash" = "!h!" + mật khẩu để Verify kiểm tra được.
/// Production vẫn dùng BCryptPasswordHasher cost 12 (được test riêng).
/// </summary>
public sealed class TestPasswordHasher : EPU.Research.Application.Services.IPasswordHasher
{
    public const string Prefix = "!h!";

    public string Hash(string password) => Prefix + password;

    public bool Verify(string password, string passwordHash) => passwordHash == Prefix + password;
}

/// <summary>Factory dựng dữ liệu mẫu dùng chung cho các test (DRY).</summary>
public static class TestData
{
    public const int CurrentYear = 2026;

    public static User NewUser(UserRole role = UserRole.Lecturer, bool isActive = true) => new()
    {
        FullName = "Nguyen Van Test",
        Email = $"user-{Guid.NewGuid():N}@epu.edu.vn",
        PasswordHash = TestPasswordHasher.Prefix + "Passw0rd!",
        Role = role,
        IsActive = isActive,
        CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
    };

    public static Publication NewPublication(
        Guid createdBy,
        PublicationStatus status = PublicationStatus.Pending,
        VenueQuartile? quartile = VenueQuartile.Q1,
        int year = CurrentYear,
        int citationCount = 0,
        string? doi = null,
        PublicationType pubType = PublicationType.JournalArticle)
    {
        var publication = new Publication
        {
            Title = $"Research paper {Guid.NewGuid():N}"[..40],
            PubType = pubType,
            VenueName = "Journal of Testing",
            VenueType = VenueType.Journal,
            VenueQuartile = quartile,
            PublicationYear = year,
            CitationCount = citationCount,
            Doi = doi,
            CreatedBy = createdBy
        };
        publication.SetStatusFromPersistence(status);
        return publication;
    }

    public static Authorship NewAuthorship(Guid pubId, Guid userId, int order = 1, bool corresponding = false) => new()
    {
        PubId = pubId,
        UserId = userId,
        AuthorOrder = order,
        IsCorresponding = corresponding
    };

    public static Application.DTOs.PublicationUpdateRequest NewUpdateRequest(Guid authorId, string? doi = "10.1000/test.12345") =>
        new(
            Title: "Deep Learning Applications in Power Systems",
            PubType: PublicationType.JournalArticle,
            VenueName: "IEEE Transactions",
            VenueType: VenueType.Journal,
            PublicationYear: CurrentYear,
            Authors: [new AuthorInputDto(authorId, 1, true)],
            Doi: doi,
            VenueQuartile: VenueQuartile.Q1);

    public static Application.DTOs.PublicationCreateRequest NewCreateRequest(Guid authorId, string? doi = "10.1000/test.12345") =>
        new(
            Title: "Deep Learning Applications in Power Systems",
            PubType: PublicationType.JournalArticle,
            VenueName: "IEEE Transactions",
            VenueType: VenueType.Journal,
            PublicationYear: CurrentYear,
            Authors: [new AuthorInputDto(authorId, 1, true)],
            Doi: doi,
            VenueQuartile: VenueQuartile.Q1);
}

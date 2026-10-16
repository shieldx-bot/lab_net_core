using System.Text.Json;
using EPU.Research.Application.Services;
using EPU.Research.Domain.Entities;
using EPU.Research.Domain.Enums;
using EPU.Research.Infrastructure.Repositories;
using EPU.Research.Tests.Helpers;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EPU.Research.Tests.Services;

/// <summary>Test ReportService — FR-REPORT-01..03: H-index, i10-index, xuất CSV/JSON/BibTeX.</summary>
public class ReportServiceTests
{
    private readonly Mock<IReportRepository> _reportRepository = new();
    private readonly Mock<IPublicationRepository> _publicationRepository = new();
    private readonly Mock<IAuthorshipRepository> _authorshipRepository = new();
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IScoreResultRepository> _scoreRepository = new();
    private readonly Mock<IAuthorizationService> _authorization = new();

    private ReportService CreateService() => new(
        _reportRepository.Object, _publicationRepository.Object, _authorshipRepository.Object,
        _userRepository.Object, _scoreRepository.Object, _authorization.Object,
        NullLogger<ReportService>.Instance);

    // ================= Chỉ số học thuật (FR-REPORT-02 — tính nội bộ) =================

    [Theory]
    [InlineData(new[] { 10, 8, 5, 4, 3 }, 4)]   // ví dụ kinh điển: h = 4
    [InlineData(new[] { 100, 90, 80 }, 3)]      // mọi bài ≥ vị trí
    [InlineData(new[] { 1, 1, 1 }, 1)]
    [InlineData(new[] { 0, 0 }, 0)]             // chưa ai trích dẫn
    [InlineData(new int[] { }, 0)]              // chưa có ấn phẩm
    public void ComputeHIndex_KnownCitationSets_CorrectValue(int[] citations, int expected)
    {
        Assert.Equal(expected, ReportService.ComputeHIndex(citations));
    }

    [Fact]
    public async Task PersonalReport_I10Index_CountsPapersWithAtLeast10Citations()
    {
        var user = TestData.NewUser();
        var pubs = new[]
        {
            TestData.NewPublication(user.UserId, PublicationStatus.Published, citationCount: 12), // đếm
            TestData.NewPublication(user.UserId, PublicationStatus.Published, citationCount: 10), // đếm
            TestData.NewPublication(user.UserId, PublicationStatus.Published, citationCount: 3)   // không đếm
        };

        SetupPersonalReport(user, pubs);

        var report = await CreateService().GetPersonalReportAsync(user.UserId, user.UserId);

        Assert.Equal(2, report.I10Index);
        Assert.Equal(3, report.PublicationCount);
        Assert.Equal(25, report.TotalCitations);
    }

    // ================= Xuất dữ liệu (FR-REPORT-03) =================

    [Fact]
    public async Task ExportBibtex_JournalArticle_ContainsStandardFields()
    {
        var user = TestData.NewUser();
        var publication = TestData.NewPublication(user.UserId, PublicationStatus.Published);
        publication.Title = "AI for Power Grids";
        publication.VenueName = "IEEE Access";
        publication.PublicationYear = 2025;
        publication.Doi = "10.1000/bib.1";

        SetupPersonalReport(user, [publication]);

        var bibtex = await CreateService().ExportBibtexAsync(user.UserId);

        Assert.Contains("@article{", bibtex);
        Assert.Contains("title = {AI for Power Grids}", bibtex);
        Assert.Contains("journal = {IEEE Access}", bibtex);
        Assert.Contains("year = {2025}", bibtex);
        Assert.Contains("doi = {10.1000/bib.1}", bibtex);
        Assert.Contains("author = {", bibtex);
    }

    [Fact]
    public async Task ExportCsv_EscapesCommasAndQuotes()
    {
        var user = TestData.NewUser();
        var publication = TestData.NewPublication(user.UserId, PublicationStatus.Published);
        publication.Title = "Nghiên cứu, \"điện gió\"";

        SetupPersonalReport(user, [publication]);

        var csv = await CreateService().ExportCsvAsync(user.UserId);

        // Chuỗi có dấu phẩy/nháy kép phải nằm trong ngoặc kép và nháy được escape đúng chuẩn CSV
        Assert.Contains("\"Nghiên cứu, \"\"điện gió\"\"\"", csv);
        Assert.StartsWith("pub_id,title", csv);
    }

    [Fact]
    public async Task ExportJson_ValidJsonStructure()
    {
        var user = TestData.NewUser();
        SetupPersonalReport(user, [TestData.NewPublication(user.UserId, PublicationStatus.Published)]);

        var json = await CreateService().ExportJsonAsync(user.UserId);

        using var document = System.Text.Json.JsonDocument.Parse(json); // phải là JSON hợp lệ
        Assert.True(document.RootElement.ValueKind == JsonValueKind.Array);
        Assert.Equal(1, document.RootElement.GetArrayLength());
    }

    // ================= Báo cáo tổng quan (FR-REPORT-01) =================

    [Fact]
    public async Task Overview_AggregatesAllRepositories()
    {
        _reportRepository.Setup(r => r.CountByYearAsync(null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new CountRow<int> { GroupKey = 2025, Count = 12 }, new CountRow<int> { GroupKey = 2026, Count = 5 }]);
        _reportRepository.Setup(r => r.CountByTypeAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new CountRow<PublicationType> { GroupKey = PublicationType.JournalArticle, Count = 17 }]);
        _reportRepository.Setup(r => r.CountByDepartmentAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new DepartmentCountRow { DepartmentName = "Khoa Điện", Count = 10 }]);
        _reportRepository.Setup(r => r.GetTopAuthorsAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new TopAuthorRow { UserId = Guid.NewGuid(), FullName = "A", PublicationCount = 5, TotalCitations = 40 }]);

        var overview = await CreateService().GetOverviewAsync();

        Assert.Equal(17, overview.TotalPublishedPublications);
        Assert.Equal(2, overview.PublicationsByYear.Count);
        Assert.Single(overview.TopAuthors);
        Assert.Equal(40, overview.TopAuthors[0].TotalCitations);
    }

    // ---------- Setup chung ----------

    private void SetupPersonalReport(User user, IReadOnlyList<Publication> ownPubs)
    {
        var authorships = ownPubs.Select(p => TestData.NewAuthorship(p.PubId, user.UserId, 1, false)).ToList();
        _userRepository.Setup(r => r.FindByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _authorshipRepository.Setup(r => r.ListByUserAsync(user.UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(authorships);
        _authorshipRepository.Setup(r => r.ListByPublicationAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(authorships);
        _publicationRepository.Setup(r => r.GetAllApprovedAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(ownPubs);
        _scoreRepository.Setup(r => r.GetLatestForUserAsync(user.UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ScoreResult?)null);
        _scoreRepository.Setup(r => r.GetLatestWithUserAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
    }
}

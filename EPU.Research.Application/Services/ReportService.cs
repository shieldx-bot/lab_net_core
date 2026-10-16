using System.Text;
using System.Text.Json;
using EPU.Research.Application.DTOs;
using EPU.Research.Application.Exceptions;
using EPU.Research.Domain.Enums;
using EPU.Research.Infrastructure.Persistence;
using EPU.Research.Infrastructure.Repositories;
using Microsoft.Extensions.Logging;

namespace EPU.Research.Application.Services;

/// <summary>Báo cáo và thống kê — FR-REPORT-01 (tổng quan), 02 (cá nhân + H-index), 03 (xuất dữ liệu).</summary>
public interface IReportService
{
    /// <summary>Báo cáo tổng quan hệ thống (FR-REPORT-01): theo năm/loại/đơn vị + Top tác giả.</summary>
    Task<ReportOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default);

    /// <summary>Báo cáo cá nhân (FR-REPORT-02): ấn phẩm, H-index, i10-index, điểm, so sánh trung bình đơn vị.</summary>
    Task<PersonalReportDto> GetPersonalReportAsync(Guid actorId, Guid targetUserId,
        CancellationToken cancellationToken = default);

    /// <summary>Xuất dữ liệu ấn phẩm dạng CSV (FR-REPORT-03).</summary>
    Task<string> ExportCsvAsync(Guid? userId, CancellationToken cancellationToken = default);

    /// <summary>Xuất dữ liệu ấn phẩm dạng JSON (FR-REPORT-03).</summary>
    Task<string> ExportJsonAsync(Guid? userId, CancellationToken cancellationToken = default);

    /// <summary>Xuất trích dẫn chuẩn BibTeX (Mục 7.1: nút "Xuất trích dẫn").</summary>
    Task<string> ExportBibtexAsync(Guid? userId, CancellationToken cancellationToken = default);
}

/// <summary>Hiện thực nghiệp vụ báo cáo. Mọi aggregate đều tính tại CSDL (GROUP BY) — tối ưu hiệu năng.</summary>
public sealed class ReportService : IReportService
{
    private readonly IReportRepository _reportRepository;
    private readonly IPublicationRepository _publicationRepository;
    private readonly IAuthorshipRepository _authorshipRepository;
    private readonly IUserRepository _userRepository;
    private readonly IScoreResultRepository _scoreRepository;
    private readonly IAuthorizationService _authorization;
    private readonly ILogger<ReportService> _logger;

    public ReportService(IReportRepository reportRepository, IPublicationRepository publicationRepository,
        IAuthorshipRepository authorshipRepository, IUserRepository userRepository,
        IScoreResultRepository scoreRepository, IAuthorizationService authorization,
        ILogger<ReportService> logger)
    {
        _reportRepository = reportRepository;
        _publicationRepository = publicationRepository;
        _authorshipRepository = authorshipRepository;
        _userRepository = userRepository;
        _scoreRepository = scoreRepository;
        _authorization = authorization;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ReportOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default)
    {
        // Mỗi khối thống kê là 1 truy vấn GROUP BY tại CSDL — chạy song song tuần tự nhưng rất nhẹ
        var byYear = await _reportRepository.CountByYearAsync(null, null, cancellationToken);
        var byType = await _reportRepository.CountByTypeAsync(cancellationToken);
        var byDepartment = await _reportRepository.CountByDepartmentAsync(cancellationToken);
        var topAuthors = await _reportRepository.GetTopAuthorsAsync(10, cancellationToken);

        return new ReportOverviewDto(
            TotalPublishedPublications: byYear.Sum(r => r.Count),
            TotalAuthors: topAuthors.Count,
            PublicationsByYear: byYear.Select(r => new CountByYearDto(r.GroupKey, r.Count)).ToList(),
            PublicationsByType: byType.Select(r => new CountByTypeDto(r.GroupKey.ToDb(), r.Count)).ToList(),
            PublicationsByDepartment: byDepartment
                .Select(r => new CountByDepartmentDto(r.DepartmentId, r.DepartmentName, r.Count)).ToList(),
            TopAuthors: topAuthors
                .Select(r => new TopAuthorDto(r.UserId, r.FullName, r.DepartmentName, r.PublicationCount, r.TotalCitations))
                .ToList());
    }

    /// <inheritdoc />
    public async Task<PersonalReportDto> GetPersonalReportAsync(Guid actorId, Guid targetUserId,
        CancellationToken cancellationToken = default)
    {
        // Quyền (FR-RANK-04): cá nhân xem của mình; Admin/Manager xem tất cả
        if (actorId != targetUserId && !await _authorization.CanViewAllScoresAsync(actorId, cancellationToken))
        {
            throw new PermissionDeniedException("xem báo cáo cá nhân của người dùng khác");
        }

        // ----- B1: nạp dữ liệu thô (3 truy vấn) -----
        var user = await _userRepository.FindByIdAsync(targetUserId, cancellationToken)
                   ?? throw new Exceptions.UserNotFoundException(targetUserId);
        var authorships = await _authorshipRepository.ListByUserAsync(targetUserId, cancellationToken);
        var publications = await _publicationRepository.GetAllApprovedAsync(cancellationToken);

        // ----- B2: lọc ấn phẩm của cá nhân + tính tổng trích dẫn -----
        var publicationIds = authorships.Select(a => a.PubId).ToHashSet();
        var ownPublications = publications.Where(p => publicationIds.Contains(p.PubId)).ToList();
        var totalCitations = ownPublications.Sum(p => p.CitationCount);

        // ----- B3: chỉ số H-index / i10-index tính nội bộ (FR-REPORT-02) -----
        var hIndex = ComputeHIndex(ownPublications.Select(p => p.CitationCount));
        var i10Index = ownPublications.Count(p => p.CitationCount >= 10);

        // ----- B4: điểm cá nhân + trung bình đơn vị (so sánh — FR-REPORT-02) -----
        var latestScore = await _scoreRepository.GetLatestForUserAsync(targetUserId, cancellationToken);
        var allScores = await _scoreRepository.GetLatestWithUserAsync(cancellationToken);
        var unitAverage = user.DepartmentId.HasValue
            ? allScores.Where(r => r.DepartmentId == user.DepartmentId).Select(r => r.Score.TotalScore)
                .DefaultIfEmpty(0m).Average()
            : 0m;

        var authorsByPub = authorships.GroupBy(a => a.PubId).ToDictionary(g => g.Key, g => g.First().AuthorOrder);

        _logger.LogInformation("Báo cáo cá nhân {UserId}: {Pubs} ấn phẩm, H={H}, i10={I10}.",
            targetUserId, ownPublications.Count, hIndex, i10Index);

        return new PersonalReportDto(
            targetUserId,
            user.FullName,
            ownPublications.Count,
            totalCitations,
            hIndex,
            i10Index,
            latestScore?.TotalScore ?? 0m,
            Math.Round(unitAverage, 2),
            ownPublications
                .OrderByDescending(p => p.PublicationYear)
                .Select(p => new PublicationBriefDto(
                    p.PubId, p.Title, p.VenueName, p.PublicationYear,
                    p.VenueQuartile.HasValue ? new VenueQuartileDto(p.VenueQuartile.Value.ToDb()) : null,
                    p.CitationCount,
                    authorsByPub.TryGetValue(p.PubId, out var order) ? $"Vị trí tác giả {order}" : string.Empty))
                .ToList());
    }

    /// <inheritdoc />
    public async Task<string> ExportCsvAsync(Guid? userId, CancellationToken cancellationToken = default)
    {
        var publications = await SelectForExportAsync(userId, cancellationToken);

        // CSV chuẩn: header + escape dấu phẩy / nháy kép
        var csv = new StringBuilder();
        csv.AppendLine("pub_id,title,venue_name,venue_quartile,publication_year,citation_count,doi");
        foreach (var p in publications)
        {
            csv.AppendLine(string.Join(',',
                EscapeCsv(p.PubId.ToString()),
                EscapeCsv(p.Title),
                EscapeCsv(p.VenueName),
                p.VenueQuartile?.ToDb() ?? "NA",
                p.PublicationYear,
                p.CitationCount,
                EscapeCsv(p.Doi ?? string.Empty)));
        }

        return csv.ToString();
    }

    /// <inheritdoc />
    public async Task<string> ExportJsonAsync(Guid? userId, CancellationToken cancellationToken = default)
    {
        var publications = await SelectForExportAsync(userId, cancellationToken);
        var payload = publications.Select(p => new
        {
            pubId = p.PubId,
            title = p.Title,
            venue = p.VenueName,
            quartile = p.VenueQuartile?.ToDb(),
            year = p.PublicationYear,
            citations = p.CitationCount,
            doi = p.Doi
        });

        return JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
    }

    /// <inheritdoc />
    public async Task<string> ExportBibtexAsync(Guid? userId, CancellationToken cancellationToken = default)
    {
        var publications = await SelectForExportAsync(userId, cancellationToken);
        var bibtex = new StringBuilder();

        foreach (var p in publications)
        {
            // Entry type theo chuẩn BibTeX — map từ loại ấn phẩm (tài liệu thiết kế Mục "BibTeX mapping")
            var entryType = p.PubType switch
            {
                PublicationType.JournalArticle => "article",
                PublicationType.ConferencePaper => "inproceedings",
                PublicationType.Book => "book",
                PublicationType.BookChapter => "incollection",
                PublicationType.Thesis => "phdthesis",
                _ => "techreport"
            };

            var authors = await GetAuthorNamesAsync(p.PubId, cancellationToken);
            var key = $"{SanitizeKey(p.PubType.ToString())}{p.PublicationYear}{p.PubId.ToString("N")[..6]}";

            bibtex.AppendLine($"@{entryType}{{{key},");
            bibtex.AppendLine($"  title = {{{p.Title}}},");
            bibtex.AppendLine($"  author = {{{authors}}},");
            bibtex.AppendLine($"  year = {{{p.PublicationYear}}},");
            bibtex.AppendLine($"  journal = {{{p.VenueName}}},");
            if (!string.IsNullOrWhiteSpace(p.Volume))
            {
                bibtex.AppendLine($"  volume = {{{p.Volume}}},");
            }
            if (!string.IsNullOrWhiteSpace(p.Issue))
            {
                bibtex.AppendLine($"  number = {{{p.Issue}}},");
            }
            if (!string.IsNullOrWhiteSpace(p.Pages))
            {
                bibtex.AppendLine($"  pages = {{{p.Pages}}},");
            }
            if (!string.IsNullOrWhiteSpace(p.Doi))
            {
                bibtex.AppendLine($"  doi = {{{p.Doi}}},");
            }
            bibtex.AppendLine("}");
            bibtex.AppendLine();
        }

        return bibtex.ToString();
    }

    // ---------- Thuật toán chỉ số ----------

    /// <summary>
    /// H-index (Mục 10 SRS): giá trị h lớn nhất sao cho có h bài báo, mỗi bài được trích dẫn ≥ h lần.
    /// Độ phức tạp O(n log n) do sắp xếp — nhanh ở mọi quy mô lab.
    /// </summary>
    public static int ComputeHIndex(IEnumerable<int> citationCounts)
    {
        var sorted = citationCounts.OrderByDescending(c => c).ToList();
        var h = 0;
        for (var i = 0; i < sorted.Count; i++)
        {
            if (sorted[i] >= i + 1)
            {
                h = i + 1;
            }
            else
            {
                break;
            }
        }

        return h;
    }

    // ---------- Helper ----------

    /// <summary>Chọn tập dữ liệu xuất: toàn bộ đã công bố hoặc theo một cá nhân.</summary>
    private async Task<IReadOnlyList<Domain.Entities.Publication>> SelectForExportAsync(Guid? userId,
        CancellationToken cancellationToken)
    {
        if (userId.HasValue)
        {
            var authorships = await _authorshipRepository.ListByUserAsync(userId.Value, cancellationToken);
            var publicationIds = authorships.Select(a => a.PubId).ToHashSet();
            var all = await _publicationRepository.GetAllApprovedAsync(cancellationToken);
            return all.Where(p => publicationIds.Contains(p.PubId)).ToList();
        }

        return await _publicationRepository.GetAllApprovedAsync(cancellationToken);
    }

    /// <summary>Gộp tên tác giả theo thứ tự — format chuẩn BibTeX: "A and B and C".</summary>
    private async Task<string> GetAuthorNamesAsync(Guid pubId, CancellationToken cancellationToken)
    {
        var authorships = await _authorshipRepository.ListByPublicationAsync(pubId, cancellationToken);
        var names = new List<string>(authorships.Count);
        foreach (var a in authorships.OrderBy(a => a.AuthorOrder))
        {
            var user = await _userRepository.FindByIdAsync(a.UserId, cancellationToken);
            names.Add(user?.FullName ?? "Unknown");
        }

        return string.Join(" and ", names);
    }

    private static string EscapeCsv(string? value)
    {
        var safe = value ?? string.Empty;
        return safe.Contains(',') || safe.Contains('"') || safe.Contains('\n')
            ? $"\"{safe.Replace("\"", "\"\"")}\""
            : safe;
    }

    private static string SanitizeKey(string input) =>
        new(input.Where(char.IsLetterOrDigit).ToArray());
}

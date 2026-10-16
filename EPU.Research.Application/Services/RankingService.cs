using EPU.Research.Application.DTOs;
using EPU.Research.Application.Exceptions;
using EPU.Research.Domain.Entities;
using EPU.Research.Domain.Enums;
using EPU.Research.Infrastructure.Persistence;
using EPU.Research.Infrastructure.Repositories;
using Microsoft.Extensions.Logging;

namespace EPU.Research.Application.Services;

/// <summary>Bảng xếp hạng + điểm chi tiết cá nhân — FR-RANK-03/04.</summary>
public interface IRankingService
{
    /// <summary>
    /// Bảng xếp hạng đóng góp nghiên cứu (FR-RANK-03): tổng hợp/theo đơn vị/theo vai trò,
    /// sắp giảm dần theo tổng điểm, kèm lọc.
    /// </summary>
    Task<IReadOnlyList<RankingRowDto>> GetRankingAsync(Guid? actorId, RankingFilterDto filter,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Điểm chi tiết cá nhân (FR-RANK-04): tổng + thành phần + đóng góp từng ấn phẩm.
    /// Quyền: cá nhân xem của mình; Admin/Manager xem tất cả.
    /// </summary>
    Task<ScoreDetailDto> GetScoreDetailAsync(Guid actorId, Guid targetUserId,
        CancellationToken cancellationToken = default);
}

/// <summary>Hiện thực nghiệp vụ xếp hạng.</summary>
public sealed class RankingService : IRankingService
{
    private readonly IScoreResultRepository _scoreRepository;
    private readonly IUserRepository _userRepository;
    private readonly IPublicationRepository _publicationRepository;
    private readonly IAuthorshipRepository _authorshipRepository;
    private readonly IAuthorizationService _authorization;
    private readonly IScoreCalculationService _scoreCalculation;
    private readonly TimeProvider _clock;
    private readonly ILogger<RankingService> _logger;

    public RankingService(IScoreResultRepository scoreRepository, IUserRepository userRepository,
        IPublicationRepository publicationRepository, IAuthorshipRepository authorshipRepository,
        IAuthorizationService authorization, IScoreCalculationService scoreCalculation,
        TimeProvider clock, ILogger<RankingService> logger)
    {
        _scoreRepository = scoreRepository;
        _userRepository = userRepository;
        _publicationRepository = publicationRepository;
        _authorshipRepository = authorshipRepository;
        _authorization = authorization;
        _scoreCalculation = scoreCalculation;
        _clock = clock;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<RankingRowDto>> GetRankingAsync(Guid? actorId, RankingFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        // Bảng xếp hạng công khai (Khách cũng xem được theo Mục 2.3) — không cần quyền đặc biệt

        // ----- B1: nạp điểm mới nhất kèm thông tin người dùng/đơn vị (1 truy vấn — CTE ROW_NUMBER) -----
        var rows = await _scoreRepository.GetLatestWithUserAsync(cancellationToken);

        // ----- B2: lọc theo đơn vị / vai trò (FR-RANK-03) -----
        var filtered = rows.AsEnumerable();
        if (filter.DepartmentId.HasValue)
        {
            filtered = filtered.Where(r => r.DepartmentId == filter.DepartmentId.Value);
        }
        if (filter.Role.HasValue)
        {
            var roleDb = filter.Role.Value.ToDb();
            filtered = filtered.Where(r => string.Equals(r.RoleDb, roleDb, StringComparison.OrdinalIgnoreCase));
        }

        // ----- B3: sắp xếp + gán thứ hạng (đồng điểm → thứ hạng bằng nhau, xếp kiểu competition ranking) -----
        var ordered = filtered
            .OrderByDescending(r => r.Score.TotalScore)
            .ThenBy(r => r.FullName)
            .ToList();

        var result = new List<RankingRowDto>(ordered.Count);
        var currentRank = 0;
        decimal previousScore = -1;
        var index = 0;
        foreach (var row in ordered)
        {
            index++;
            // Competition ranking: 1, 2, 2, 4... — đồng điểm nhận cùng hạng
            currentRank = row.Score.TotalScore != previousScore ? index : currentRank;
            previousScore = row.Score.TotalScore;

            if (filter.Top > 0 && currentRank > filter.Top)
            {
                break;
            }

            result.Add(new RankingRowDto(
                currentRank,
                row.Score.UserId,
                row.FullName,
                row.DepartmentName,
                EnumMapper.ParseUserRole(row.RoleDb),
                row.Score.TotalScore,
                row.Score.ScoreQuantity,
                row.Score.ScoreQuality,
                row.Score.ScoreCitation,
                row.Score.ScoreRole,
                row.Score.ScoreRecency,
                row.Score.CalculatedAt));
        }

        _logger.LogInformation("Sinh bảng xếp hạng {Count} dòng (lọc: đơn vị={Dept}, vai trò={Role}).",
            result.Count, filter.DepartmentId?.ToString() ?? "tất cả", filter.Role?.ToString() ?? "tất cả");
        return result;
    }

    /// <inheritdoc />
    public async Task<ScoreDetailDto> GetScoreDetailAsync(Guid actorId, Guid targetUserId,
        CancellationToken cancellationToken = default)
    {
        // ----- B1: kiểm tra quyền (FR-RANK-04: chính mình hoặc Admin/Manager) -----
        if (actorId != targetUserId && !await _authorization.CanViewAllScoresAsync(actorId, cancellationToken))
        {
            throw new PermissionDeniedException("xem điểm chi tiết của người dùng khác");
        }

        // ----- B2: nạp điểm mới nhất đã lưu -----
        var latest = await _scoreRepository.GetLatestForUserAsync(targetUserId, cancellationToken);
        if (latest is null)
        {
            // Chưa có kết quả tính → tính tại chỗ theo cấu hình active để trả dữ liệu hữu ích
            var live = await ComputeLiveDetailAsync(targetUserId, cancellationToken);
            return live;
        }

        // ----- B3: dựng breakdown minh bạch từng ấn phẩm (recompute breakdown — cùng công thức đã lưu) -----
        var detail = await ComputeLiveDetailAsync(targetUserId, cancellationToken);

        // Dùng tổng điểm đã lưu chính thức (do batch tính định kỳ phát hành) — breakdown chỉ mang tính minh bạch
        return detail with
        {
            CalculatedAt = latest.CalculatedAt,
            TotalScore = latest.TotalScore,
            ScoreQuantity = latest.ScoreQuantity,
            ScoreQuality = latest.ScoreQuality,
            ScoreCitation = latest.ScoreCitation,
            ScoreRole = latest.ScoreRole,
            ScoreRecency = latest.ScoreRecency
        };
    }

    /// <summary>Tính breakdown tại chỗ (không lưu) — dùng cho trường hợp chưa có kết quả batch.</summary>
    private async Task<ScoreDetailDto> ComputeLiveDetailAsync(Guid targetUserId, CancellationToken cancellationToken)
    {
        var user = await _userRepository.FindByIdAsync(targetUserId, cancellationToken)
                   ?? throw new UserNotFoundException(targetUserId);

        var parameters = await _scoreCalculation.GetActiveParamsAsync(cancellationToken);
        var publications = await _publicationRepository.GetAllApprovedAsync(cancellationToken);
        var publicationsById = publications.ToDictionary(p => p.PubId);
        var userAuthorships = (await _authorshipRepository.ListByUserAsync(targetUserId, cancellationToken))
            .Where(a => publicationsById.ContainsKey(a.PubId))
            .ToList();

        var breakdown = ScoreCalculator.CalculateForUser(
            parameters, user, userAuthorships, publicationsById, _clock.GetUtcNow().Year);

        return new ScoreDetailDto(
            breakdown.UserId, user.FullName, _clock.GetUtcNow().UtcDateTime,
            breakdown.TotalScore, breakdown.ScoreQuantity, breakdown.ScoreQuality,
            breakdown.ScoreCitation, breakdown.ScoreRole, breakdown.ScoreRecency,
            breakdown.ApprovedPublicationCount,
            breakdown.Contributions.Select(c => new PublicationContributionDto(
                c.PubId, c.Title, c.PublicationYear, c.VenueQuartile, c.CitationCount,
                c.AuthorOrder, c.IsCorresponding, c.QualityPoint, c.RolePoint, c.RecencyPoint)).ToList());
    }
}

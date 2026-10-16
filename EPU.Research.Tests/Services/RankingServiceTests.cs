using EPU.Research.Application.DTOs;
using EPU.Research.Application.Exceptions;
using EPU.Research.Application.Services;
using EPU.Research.Domain.Entities;
using EPU.Research.Domain.Enums;
using EPU.Research.Infrastructure.Repositories;
using EPU.Research.Tests.Helpers;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EPU.Research.Tests.Services;

/// <summary>Test RankingService — FR-RANK-03 (bảng xếp hạng) + FR-RANK-04 (điểm chi tiết).</summary>
public class RankingServiceTests
{
    private readonly Mock<IScoreResultRepository> _scoreRepository = new();
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IPublicationRepository> _publicationRepository = new();
    private readonly Mock<IAuthorshipRepository> _authorshipRepository = new();
    private readonly Mock<IAuthorizationService> _authorization = new();
    private readonly Mock<IScoreCalculationService> _scoreCalculation = new();
    private readonly FixedTimeProvider _clock = FixedTimeProvider.Default;

    private RankingService CreateService() => new(
        _scoreRepository.Object, _userRepository.Object, _publicationRepository.Object,
        _authorshipRepository.Object, _authorization.Object, _scoreCalculation.Object, _clock,
        NullLogger<RankingService>.Instance);

    private static ScoreWithUserRow Row(string name, decimal total, string role = "lecturer", string? dept = null) =>
        new()
        {
            Score = new ScoreResult
            {
                UserId = Guid.NewGuid(),
                ConfigId = 1,
                TotalScore = total,
                ScoreQuantity = total * 0.2m,
                ScoreQuality = total * 0.2m,
                ScoreCitation = total * 0.2m,
                ScoreRole = total * 0.2m,
                ScoreRecency = total * 0.2m,
                CalculatedAt = new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            FullName = name,
            RoleDb = role,
            DepartmentName = dept,
            DepartmentId = dept is null ? null : Guid.NewGuid()
        };

    [Fact]
    public async Task GetRanking_SortedByTotalScoreDesc()
    {
        _scoreRepository.Setup(r => r.GetLatestWithUserAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([Row("Tran B", 50), Row("Nguyen A", 90), Row("Le C", 70)]);

        var ranking = await CreateService().GetRankingAsync(null, new RankingFilterDto());

        Assert.Equal([90, 70, 50], ranking.Select(r => r.TotalScore).ToList());
        Assert.Equal("Nguyen A", ranking[0].FullName);
    }

    [Fact]
    public async Task GetRanking_TiedScores_ShareSameRank()
    {
        // Competition ranking chuẩn: đồng điểm nhận cùng hạng, hạng kế tiếp nhảy bậc (1,1,3,4)
        _scoreRepository.Setup(r => r.GetLatestWithUserAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([Row("A", 90), Row("B", 90), Row("C", 80), Row("D", 70)]);

        var ranking = await CreateService().GetRankingAsync(null, new RankingFilterDto());

        Assert.Equal(1, ranking[0].Rank);
        Assert.Equal(1, ranking[1].Rank);
        Assert.Equal(3, ranking[2].Rank);
        Assert.Equal(4, ranking[3].Rank);
    }

    [Fact]
    public async Task GetRanking_FilterByRole_ReturnsOnlyThatRole()
    {
        _scoreRepository.Setup(r => r.GetLatestWithUserAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([Row("Lecturer 1", 90, role: "lecturer"), Row("Student 1", 60, role: "student")]);

        var ranking = await CreateService().GetRankingAsync(null, new RankingFilterDto(Role: UserRole.Student));

        var result = ranking.ToList();
        Assert.Single(result);
        Assert.Equal("Student 1", result[0].FullName);
    }

    [Fact]
    public async Task GetRanking_FilterByDepartment_ReturnsOnlyThatDepartment()
    {
        var deptId = Guid.NewGuid();
        _scoreRepository.Setup(r => r.GetLatestWithUserAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new ScoreWithUserRow { Score = new ScoreResult { TotalScore = 80 }, FullName = "Khoa A", RoleDb = "lecturer", DepartmentId = deptId, DepartmentName = "Khoa Điện" },
                new ScoreWithUserRow { Score = new ScoreResult { TotalScore = 70 }, FullName = "Khoa B", RoleDb = "lecturer", DepartmentId = Guid.NewGuid(), DepartmentName = "Khoa CNTT" }
            ]);

        var ranking = await CreateService().GetRankingAsync(null, new RankingFilterDto(DepartmentId: deptId));

        var result = ranking.ToList();
        Assert.Single(result);
        Assert.Equal("Khoa A", result[0].FullName);
    }

    [Fact]
    public async Task GetRanking_TopFilter_LimitsResults()
    {
        _scoreRepository.Setup(r => r.GetLatestWithUserAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([Row("A", 90), Row("B", 80), Row("C", 70)]);

        var ranking = await CreateService().GetRankingAsync(null, new RankingFilterDto(Top: 2));

        Assert.Equal(2, ranking.Count);
    }

    [Fact]
    public async Task GetScoreDetail_OtherUserNonPrivileged_ThrowsPermissionDenied()
    {
        // FR-RANK-04: chỉ chính mình hoặc Admin/Manager được xem
        _authorization.Setup(a => a.CanViewAllScoresAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _scoreRepository.Setup(r => r.GetLatestForUserAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ScoreResult?)null);
        _scoreCalculation.Setup(s => s.GetActiveParamsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(AlgorithmParamsDto.Default);

        await Assert.ThrowsAsync<PermissionDeniedException>(
            () => CreateService().GetScoreDetailAsync(Guid.NewGuid(), Guid.NewGuid()));
    }

    [Fact]
    public async Task GetScoreDetail_NoStoredScore_ComputesLiveBreakdown()
    {
        var user = TestData.NewUser();
        var publication = TestData.NewPublication(user.UserId, PublicationStatus.Published, VenueQuartile.Q1, citationCount: 0);

        _scoreRepository.Setup(r => r.GetLatestForUserAsync(user.UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ScoreResult?)null);
        _userRepository.Setup(r => r.FindByIdAsync(user.UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _scoreCalculation.Setup(s => s.GetActiveParamsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(AlgorithmParamsDto.Default);
        _publicationRepository.Setup(r => r.GetAllApprovedAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([publication]);
        _authorshipRepository.Setup(r => r.ListByUserAsync(user.UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([TestData.NewAuthorship(publication.PubId, user.UserId, 1, false)]);

        var detail = await CreateService().GetScoreDetailAsync(user.UserId, user.UserId);

        Assert.Equal(10m, detail.ScoreQuantity);   // 1 ấn phẩm × 10
        Assert.Equal(100m, detail.ScoreQuality);   // Q1
        Assert.Single(detail.Contributions);
    }
}

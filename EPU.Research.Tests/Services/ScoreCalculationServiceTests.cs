using System.Diagnostics;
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

/// <summary>Test thuật toán MCDA + dịch vụ tính điểm — FR-RANK-01/02 (Mục 5 SRS).</summary>
public class ScoreCalculationServiceTests
{
    private readonly Mock<IAlgorithmConfigRepository> _configRepository = new();
    private readonly Mock<IPublicationRepository> _publicationRepository = new();
    private readonly Mock<IAuthorshipRepository> _authorshipRepository = new();
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IScoreResultRepository> _scoreRepository = new();
    private readonly Mock<IAuthorizationService> _authorization = new();
    private readonly FixedTimeProvider _clock = FixedTimeProvider.Default;

    private ScoreCalculationService CreateService() => new(
        _configRepository.Object, _publicationRepository.Object, _authorshipRepository.Object,
        _userRepository.Object, _scoreRepository.Object, _authorization.Object, _clock,
        NullLogger<ScoreCalculationService>.Instance);

    // ================= ScoreCalculator — công thức thuần =================

    [Fact]
    public void CalculateForUser_KnownFixture_ProducesExactComponentScores()
    {
        // Fixture: 1 tác giả (lecturer) có 2 ấn phẩm published:
        //   P1: Q1 (100 điểm CL), năm 2026 (gần đây 100), tác giả thứ 1 (100 điểm VT), 50 trích dẫn
        //   P2: Q2 (75 điểm CL), năm 2022 (tuổi 4/5 → 20 điểm GD), tác giả thứ 2 (70 điểm VT), 10 trích dẫn
        var user = TestData.NewUser();
        var p1 = TestData.NewPublication(user.UserId, PublicationStatus.Published, VenueQuartile.Q1,
            year: 2026, citationCount: 50);
        var p2 = TestData.NewPublication(user.UserId, PublicationStatus.Published, VenueQuartile.Q2,
            year: 2022, citationCount: 10);
        var authorships = new[]
        {
            TestData.NewAuthorship(p1.PubId, user.UserId, order: 1),
            TestData.NewAuthorship(p2.PubId, user.UserId, order: 2)
        };
        var publicationsById = new Dictionary<Guid, Publication> { [p1.PubId] = p1, [p2.PubId] = p2 };

        var breakdown = ScoreCalculator.CalculateForUser(
            AlgorithmParamsDto.Default, user, authorships, publicationsById, TestData.CurrentYear);

        // α: 2 ấn phẩm × 10 điểm = 20
        Assert.Equal(20m, breakdown.ScoreQuantity);
        // β: (100 + 75) / 2 = 87.5
        Assert.Equal(87.5m, breakdown.ScoreQuality);
        // γ: (50 + 10) × 2 = 120 → trần 100
        Assert.Equal(100m, breakdown.ScoreCitation);
        // δ: (100 + 70) / 2 = 85
        Assert.Equal(85m, breakdown.ScoreRole);
        // ε: (100 + 20) / 2 = 60
        Assert.Equal(60m, breakdown.ScoreRecency);
        // Tổng với trọng số đều 0.2: 0.2×(20 + 87.5 + 100 + 85 + 60) = 70.5
        Assert.Equal(70.5m, breakdown.TotalScore);
        Assert.Equal(2, breakdown.ApprovedPublicationCount);
    }

    [Fact]
    public void CalculateForUser_NoPublications_AllZero()
    {
        var user = TestData.NewUser();

        var breakdown = ScoreCalculator.CalculateForUser(
            AlgorithmParamsDto.Default, user, [], new Dictionary<Guid, Publication>(), TestData.CurrentYear);

        Assert.Equal(0m, breakdown.TotalScore);
        Assert.Equal(0, breakdown.ApprovedPublicationCount);
    }

    [Fact]
    public void RecencyPoint_OlderThanWindow_ContributesZero()
    {
        // Cửa sổ 5 năm: ấn phẩm cách 5 năm → 0 điểm; cách 6 năm → 0 điểm
        var point5y = ScoreCalculator.RecencyPointOf(AlgorithmParamsDto.Default, 2021, 2026);
        var point6y = ScoreCalculator.RecencyPointOf(AlgorithmParamsDto.Default, 2020, 2026);
        var pointCurrent = ScoreCalculator.RecencyPointOf(AlgorithmParamsDto.Default, 2026, 2026);

        Assert.Equal(0m, point5y);
        Assert.Equal(0m, point6y);
        Assert.Equal(100m, pointCurrent);
    }

    [Fact]
    public void RolePoint_CorrespondingAuthor_GetsBonusCappedAt100()
    {
        var defaultParams = AlgorithmParamsDto.Default;
        var userId = Guid.NewGuid();
        var pubId = Guid.NewGuid();

        var firstCorresponding = TestData.NewAuthorship(pubId, userId, order: 1, corresponding: true);
        var thirdCorresponding = TestData.NewAuthorship(pubId, userId, order: 3, corresponding: true);

        // Tác giả thứ 1 + corresponding = 100 + 10 → trần 100
        Assert.Equal(100m, ScoreCalculator.RolePointOf(defaultParams, firstCorresponding));
        // Tác giả thứ 3 + corresponding = 50 + 10 = 60
        Assert.Equal(60m, ScoreCalculator.RolePointOf(defaultParams, thirdCorresponding));
    }

    [Fact]
    public void QualityPoint_NoQuartile_FallsBackToPubTypeMap()
    {
        var book = TestData.NewPublication(Guid.NewGuid(), quartile: null, pubType: PublicationType.Book);

        // Bảng hệ số theo loại: book = 60
        var point = ScoreCalculator.QualityPointOf(AlgorithmParamsDto.Default, book);

        Assert.Equal(60m, point);
    }

    // ================= Dịch vụ — FR-RANK-01: cấu hình =================

    [Fact]
    public void ValidateParams_WeightsNotSummingTo1_ThrowsAlgorithmConfiguration()
    {
        // Con số cụ thể trong SRS: tổng trọng số phải bằng 1.0 (policy.md Mục 10)
        var invalid = AlgorithmParamsDto.Default with
        {
            Weights = new McdaWeightsDto { Alpha = 0.5m, Beta = 0.2m, Gamma = 0.2m, Delta = 0.2m, Epsilon = 0.2m }
        };

        var exception = Assert.Throws<AlgorithmConfigurationException>(() =>
            ScoreCalculationServiceAccess.Validate(invalid));
        Assert.Contains("1.0", exception.Message);
    }

    [Fact]
    public void ValidateParams_NegativeWeight_ThrowsAlgorithmConfiguration()
    {
        var invalid = AlgorithmParamsDto.Default with
        {
            Weights = new McdaWeightsDto { Alpha = 1.4m, Beta = -0.2m, Gamma = 0m, Delta = 0m, Epsilon = 0m }
        };

        Assert.Throws<AlgorithmConfigurationException>(() => ScoreCalculationServiceAccess.Validate(invalid));
    }

    [Fact]
    public async Task SaveParams_NonAdmin_ThrowsPermissionDenied()
    {
        _authorization.Setup(a => a.CanManageUsersAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        await Assert.ThrowsAsync<PermissionDeniedException>(
            () => CreateService().SaveParamsAsync(Guid.NewGuid(), AlgorithmParamsDto.Default, "v2"));
    }

    [Fact]
    public async Task GetActiveParams_NoConfigActive_ReturnsDefault()
    {
        _configRepository.Setup(r => r.GetActiveAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((AlgorithmConfig?)null);

        var parameters = await CreateService().GetActiveParamsAsync();

        Assert.Equal(1.0m, parameters.Weights.Sum);
    }

    // ================= Dịch vụ — FR-RANK-02: tính toàn bộ =================

    [Fact]
    public async Task RecalculateAll_SavesResultsWithActiveConfigIdAndTimestamp()
    {
        // Arrange — 1 người dùng, 1 ấn phẩm published
        var user = TestData.NewUser();
        var publication = TestData.NewPublication(user.UserId, PublicationStatus.Published, VenueQuartile.Q1, citationCount: 20);
        var config = new AlgorithmConfig
        {
            ConfigId = 7,
            Version = "v1.0-default",
            ParamsJson = System.Text.Json.JsonSerializer.Serialize(AlgorithmParamsDto.Default),
            IsActive = true
        };

        _configRepository.Setup(r => r.GetActiveAsync(It.IsAny<CancellationToken>())).ReturnsAsync(config);
        _publicationRepository.Setup(r => r.GetAllApprovedAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([publication]);
        _authorshipRepository.Setup(r => r.ListAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([TestData.NewAuthorship(publication.PubId, user.UserId, 1, true)]);
        _userRepository.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync([user]);
        _scoreRepository.Setup(r => r.SaveBatchAsync(
                It.IsAny<int>(), It.IsAny<IReadOnlyList<ScoreResult>>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var service = CreateService();

        // Act
        var count = await service.RecalculateAllScoresAsync(actorId: null);

        // Assert
        Assert.Equal(1, count);
        _scoreRepository.Verify(r => r.SaveBatchAsync(
            7,
            It.Is<IReadOnlyList<ScoreResult>>(list =>
                list.Count == 1
                && list[0].UserId == user.UserId
                && list[0].ConfigId == 7
                && list[0].ScoreQuantity == 10m
                && list[0].ScoreQuality == 100m
                && list[0].ScoreCitation == 40m
                && list[0].ScoreRole == 100m
                && list[0].ScoreRecency == 100m),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    // ================= Hiệu năng — ngân sách 50 ms / task =================

    [Fact]
    public void CalculateForUser_1000Publications_CompletesUnder50ms()
    {
        // Yêu cầu phi chức năng của nhóm: mỗi task logic không vượt quá 50 ms
        var user = TestData.NewUser();
        var publicationsById = new Dictionary<Guid, Publication>(1000);
        var authorships = new List<Authorship>(1000);
        for (var i = 0; i < 1000; i++)
        {
            var publication = TestData.NewPublication(
                user.UserId, PublicationStatus.Published,
                quartile: (VenueQuartile)(i % 5), year: 2026 - (i % 6), citationCount: i % 120);
            publicationsById[publication.PubId] = publication;
            authorships.Add(TestData.NewAuthorship(publication.PubId, user.UserId, order: (i % 3) + 1, corresponding: i % 4 == 0));
        }

        // Warm-up (JIT) — đo lần thứ 2 là lần chạy "nóng"
        ScoreCalculator.CalculateForUser(AlgorithmParamsDto.Default, user, authorships, publicationsById, TestData.CurrentYear);

        var stopwatch = Stopwatch.StartNew();
        var breakdown = ScoreCalculator.CalculateForUser(
            AlgorithmParamsDto.Default, user, authorships, publicationsById, TestData.CurrentYear);
        stopwatch.Stop();

        Assert.Equal(1000, breakdown.ApprovedPublicationCount);
        Assert.True(stopwatch.ElapsedMilliseconds < 50,
            $"Tính điểm 1000 ấn phẩm mất {stopwatch.ElapsedMilliseconds} ms — vượt ngân sách 50 ms.");
    }

    /// <summary>Cổng truy cập phương thức private Validate để test riêng (không làm lỗi service public API).</summary>
    private static class ScoreCalculationServiceAccess
    {
        public static void Validate(AlgorithmParamsDto parameters)
        {
            // Gọi đúng validator của service thông qua reflection — giữ logic validate ở 1 nơi duy nhất
            var method = typeof(ScoreCalculationService)
                .GetMethod("ValidateParams", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            try
            {
                method!.Invoke(null, [parameters]);
            }
            catch (System.Reflection.TargetInvocationException ex) when (ex.InnerException is not null)
            {
                // Reflection bọc exception gốc — mở bọc để test thấy đúng loại exception nghiệp vụ
                throw ex.InnerException;
            }
        }
    }
}

using System.Text.Json;
using EPU.Research.Application.DTOs;
using EPU.Research.Application.Exceptions;
using EPU.Research.Domain.Entities;
using EPU.Research.Domain.Enums;
using EPU.Research.Infrastructure.Repositories;
using Microsoft.Extensions.Logging;

namespace EPU.Research.Application.Services;

/// <summary>Quản lý cấu hình + tính toán điểm đóng góp — FR-RANK-01/02.</summary>
public interface IScoreCalculationService
{
    /// <summary>Đọc cấu hình thuật toán đang áp dụng (FR-RANK-01).</summary>
    Task<AlgorithmParamsDto> GetActiveParamsAsync(CancellationToken cancellationToken = default);

    /// <summary>Lưu phiên bản cấu hình mới (FR-RANK-01) — chỉ Admin; tổng trọng số phải bằng 1.0.</summary>
    Task<int> SaveParamsAsync(Guid actorId, AlgorithmParamsDto parameters, string version,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Tính lại điểm cho toàn bộ người dùng theo cấu hình active (FR-RANK-02).
    /// Trả về số người dùng được tính điểm.
    /// </summary>
    Task<int> RecalculateAllScoresAsync(Guid? actorId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Dịch vụ tính điểm đóng góp nghiên cứu — FR-RANK-02.
/// </summary>
/// <remarks>
/// Workflow tính điểm (tối ưu hiệu năng, mỗi cá nhân &lt; 50 ms — yêu cầu phi chức năng):
///   B1. Nạp cấu hình active + parse + validate (tổng trọng số = 1.0 — FR-RANK-01).
///   B2. Nạp BẬT LƯỢT 3 tập dữ liệu (3 câu SELECT — không N+1):
///         toàn bộ ấn phẩm đã công bố, toàn bộ authorship, toàn bộ người dùng.
///   B3. Lập từ điển ấn phẩm theo id + nhóm authorship theo user (O(1) tra cứu mỗi lần tính).
///   B4. Với mỗi người dùng có ít nhất 1 authorship hợp lệ → ScoreCalculator.CalculateForUser
///         (pure in-memory — cực nhanh, ~µs mỗi người).
///   B5. Lưu lô kết quả vào CSDL trong 1 giao dịch, kèm config_id + timestamp (Bảng score_results).
/// </remarks>
public sealed class ScoreCalculationService : IScoreCalculationService
{
    private readonly IAlgorithmConfigRepository _configRepository;
    private readonly IPublicationRepository _publicationRepository;
    private readonly IAuthorshipRepository _authorshipRepository;
    private readonly IUserRepository _userRepository;
    private readonly IScoreResultRepository _scoreRepository;
    private readonly IAuthorizationService _authorization;
    private readonly TimeProvider _clock;
    private readonly ILogger<ScoreCalculationService> _logger;

    /// <summary>Độ lệch cho phép của tổng trọng số so với 1.0 (tránh lỗi làm tròn số thập phân).</summary>
    public const decimal WeightTolerance = 0.0001m;

    public ScoreCalculationService(IAlgorithmConfigRepository configRepository,
        IPublicationRepository publicationRepository, IAuthorshipRepository authorshipRepository,
        IUserRepository userRepository, IScoreResultRepository scoreRepository,
        IAuthorizationService authorization, TimeProvider clock, ILogger<ScoreCalculationService> logger)
    {
        _configRepository = configRepository;
        _publicationRepository = publicationRepository;
        _authorshipRepository = authorshipRepository;
        _userRepository = userRepository;
        _scoreRepository = scoreRepository;
        _authorization = authorization;
        _clock = clock;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<AlgorithmParamsDto> GetActiveParamsAsync(CancellationToken cancellationToken = default)
    {
        var config = await _configRepository.GetActiveAsync(cancellationToken);
        if (config is null)
        {
            // CSDL chưa seed cấu hình → dùng mặc định (trọng số đều 0.2)
            _logger.LogWarning("Chưa có cấu hình thuật toán active — dùng cấu hình mặc định.");
            return AlgorithmParamsDto.Default;
        }

        return ParseAndValidateParams(config.ParamsJson);
    }

    /// <inheritdoc />
    public async Task<int> SaveParamsAsync(Guid actorId, AlgorithmParamsDto parameters, string version,
        CancellationToken cancellationToken = default)
    {
        // RBAC — chỉ Quản trị viên được cấu hình thuật toán (FR-RANK-01, FR-USER-04)
        if (!await _authorization.CanManageUsersAsync(actorId, cancellationToken))
        {
            throw new PermissionDeniedException("cấu hình thuật toán đánh giá");
        }

        ValidateParams(parameters);

        var config = new AlgorithmConfig
        {
            Version = string.IsNullOrWhiteSpace(version) ? $"v{DateTime.UtcNow:yyyyMMdd-HHmmss}" : version.Trim(),
            ParamsJson = JsonSerializer.Serialize(parameters),
            IsActive = false // chưa active — Admin kích hoạt bằng bước riêng để kiểm soát phiên bản
        };

        var configId = await _configRepository.AddAsync(config, cancellationToken);
        _logger.LogInformation("Cấu hình thuật toán {Version} được lưu bởi {ActorId} (FR-RANK-01).", config.Version, actorId);
        return configId;
    }

    /// <inheritdoc />
    public async Task<int> RecalculateAllScoresAsync(Guid? actorId, CancellationToken cancellationToken = default)
    {
        // ----- B1: cấu hình active -----
        var config = await _configRepository.GetActiveAsync(cancellationToken);
        var parameters = config is null ? AlgorithmParamsDto.Default : ParseAndValidateParams(config.ParamsJson);
        var configId = config?.ConfigId ?? 0;

        // ----- B2: nạp 3 tập dữ liệu bằng đúng 3 truy vấn (không N+1) -----
        var publications = await _publicationRepository.GetAllApprovedAsync(cancellationToken);
        var authorships = await _authorshipRepository.ListAllAsync(cancellationToken);
        var users = await _userRepository.GetAllAsync(cancellationToken);

        // ----- B3: dựng cấu trúc tra cứu O(1) + nhóm authorship theo user -----
        var publicationsById = publications.ToDictionary(p => p.PubId);
        var authorshipsByUser = authorships
            .Where(a => publicationsById.ContainsKey(a.PubId)) // chỉ tính trên ấn phẩm đã công bố
            .GroupBy(a => a.UserId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<Authorship>)g.ToList());

        var currentYear = _clock.GetUtcNow().Year;

        // ----- B4: tính điểm từng người dùng (in-memory, pure function) -----
        var results = new List<ScoreResult>(authorshipsByUser.Count);
        foreach (var (userId, userAuthorships) in authorshipsByUser)
        {
            var user = users.FirstOrDefault(u => u.UserId == userId);
            if (user is null)
            {
                continue; // dữ liệu mồ côi (authorship không có user) — bỏ qua an toàn
            }

            var breakdown = ScoreCalculator.CalculateForUser(parameters, user, userAuthorships, publicationsById, currentYear);
            results.Add(new ScoreResult
            {
                ResultId = Guid.NewGuid(),
                UserId = userId,
                ConfigId = configId,
                TotalScore = breakdown.TotalScore,
                ScoreQuantity = breakdown.ScoreQuantity,
                ScoreQuality = breakdown.ScoreQuality,
                ScoreCitation = breakdown.ScoreCitation,
                ScoreRole = breakdown.ScoreRole,
                ScoreRecency = breakdown.ScoreRecency,
                CalculatedAt = _clock.GetUtcNow().UtcDateTime
            });
        }

        // ----- B5: lưu lô vào CSDL trong 1 giao dịch (thay kết quả cũ của cùng config) -----
        await _scoreRepository.SaveBatchAsync(configId, results, cancellationToken);

        _logger.LogInformation(
            "Tính điểm đóng góp hoàn tất (FR-RANK-02): {Users} người dùng, {Pubs} ấn phẩm, cấu hình {Config}. Kích hoạt bởi {Actor}.",
            results.Count, publications.Count, configId, actorId?.ToString() ?? "hàng định");
        return results.Count;
    }

    /// <summary>Parse JSON cấu hình → DTO + validate ràng buộc nghiệp vụ.</summary>
    private static AlgorithmParamsDto ParseAndValidateParams(string paramsJson)
    {
        AlgorithmParamsDto parameters;
        try
        {
            parameters = JsonSerializer.Deserialize<AlgorithmParamsDto>(paramsJson) ?? AlgorithmParamsDto.Default;
        }
        catch (JsonException ex)
        {
            throw new AlgorithmConfigurationException("Tham số thuật toán trong CSDL không đúng định dạng JSON.", ex);
        }

        ValidateParams(parameters);
        return parameters;
    }

    /// <summary>Ràng buộc FR-RANK-01: tổng trọng số phải bằng 1.0; các hệ số phải trong khoảng hợp lệ.</summary>
    private static void ValidateParams(AlgorithmParamsDto parameters)
    {
        var w = parameters.Weights;
        // Điều kiện bắt buộc của SRS — tổng trọng số bằng 1.0 (chấp nhận sai số làm tròn ±0.0001)
        if (Math.Abs(w.Sum - 1.0m) > WeightTolerance)
        {
            throw new AlgorithmConfigurationException(
                $"Tổng trọng số MCDA phải bằng 1.0 (hiện tại = {w.Sum:0.####}) — FR-RANK-01.");
        }

        if (w.Alpha < 0 || w.Beta < 0 || w.Gamma < 0 || w.Delta < 0 || w.Epsilon < 0)
        {
            throw new AlgorithmConfigurationException("Trọng số các tiêu chí không được âm — FR-RANK-01.");
        }

        if (parameters.RecencyWindowYears < 1)
        {
            throw new AlgorithmConfigurationException("Cửa sổ thời gian tính gần đây phải ≥ 1 năm — FR-RANK-01.");
        }

        if (parameters.QuantityScorePerPublication < 0 || parameters.CitationScorePerCitation < 0)
        {
            throw new AlgorithmConfigurationException("Hệ số điểm/ấn phẩm và điểm/trích dẫn không được âm — FR-RANK-01.");
        }
    }
}

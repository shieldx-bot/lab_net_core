using EPU.Research.Application.DTOs;
using EPU.Research.Application.Exceptions;
using EPU.Research.Application.Validators;
using EPU.Research.Domain.Entities;
using EPU.Research.Domain.Enums;
using EPU.Research.Infrastructure.Repositories;
using Microsoft.Extensions.Logging;

namespace EPU.Research.Application.Services;

/// <summary>
/// Hiện thực nghiệp vụ ấn phẩm. Luồng dữ liệu chuẩn kiến trúc 3 tầng (Câu 41):
/// UI → BLL (validate + quyền) → DAL (SQL) → BLL (đóng gói DTO) → UI.
/// </summary>
public sealed class PublicationService : IPublicationService
{
    private readonly IPublicationRepository _publicationRepository;
    private readonly IAuthorshipRepository _authorshipRepository;
    private readonly IUserRepository _userRepository;
    private readonly IAuthorizationService _authorization;
    private readonly ICrossrefClient _crossrefClient;
    private readonly IOpenAlexClient _openAlexClient;
    private readonly TimeProvider _clock;
    private readonly ILogger<PublicationService> _logger;

    /// <summary>Số kết quả tối đa của tra cứu kho dữ liệu lớn — FR-PUB-08 (1 đến 10).</summary>
    public const int MaxExternalResults = 10;

    public PublicationService(IPublicationRepository publicationRepository,
        IAuthorshipRepository authorshipRepository, IUserRepository userRepository,
        IAuthorizationService authorization, ICrossrefClient crossrefClient, IOpenAlexClient openAlexClient,
        TimeProvider clock, ILogger<PublicationService> logger)
    {
        _publicationRepository = publicationRepository;
        _authorshipRepository = authorshipRepository;
        _userRepository = userRepository;
        _authorization = authorization;
        _crossrefClient = crossrefClient;
        _openAlexClient = openAlexClient;
        _clock = clock;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<PublicationDetailResponse> CreateAsync(Guid actorId, PublicationCreateRequest request,
        CancellationToken cancellationToken = default)
    {
        // ----- B1: actor phải là người dùng nội bộ (Khách không có id) -----
        if (actorId == Guid.Empty)
        {
            throw new PermissionDeniedException("tạo ấn phẩm (cần đăng nhập)");
        }

        // ----- B2: Validate theo FR-PUB-01 + Mục 6.2 -----
        PublicationValidator.Validate(request, _clock);
        var doi = PublicationValidator.NormalizeDoi(request.Doi);

        // ----- B3: kiểm tra trùng lặp DOI (Ngoại lệ FR-PUB-01) -----
        if (doi is not null && await _publicationRepository.FindByDoiAsync(doi, cancellationToken) is not null)
        {
            _logger.LogWarning("Tạo ấn phẩm bị từ chối — trùng DOI {Doi}.", doi);
            throw new DuplicatePublicationException(doi);
        }

        // ----- B4: đóng gói entity + trạng thái ban đầu Pending (FR-PUB-01) -----
        var publication = new Publication
        {
            Title = request.Title.Trim(),
            TitleEn = request.TitleEn,
            Abstract = request.Abstract,
            Keywords = request.Keywords,
            PubType = request.PubType,
            VenueName = request.VenueName.Trim(),
            VenueType = request.VenueType,
            VenueQuartile = request.VenueQuartile,
            ImpactFactor = request.ImpactFactor,
            PublicationYear = request.PublicationYear,
            Volume = request.Volume,
            Issue = request.Issue,
            Pages = request.Pages,
            Doi = doi,
            Issn = request.Issn,
            Isbn = request.Isbn,
            Url = request.Url,
            CreatedBy = actorId
        };

        var authorships = request.Authors
            .Select(a => new Authorship
            {
                PubId = publication.PubId,
                UserId = a.UserId,
                AuthorOrder = a.AuthorOrder,
                IsCorresponding = a.IsCorresponding,
                CreditRoles = a.CreditRoles
            })
            .ToList();

        // ----- B5: lưu trong MỘT giao dịch (ấn phẩm + tác giả — Câu 48 ACID) -----
        await _publicationRepository.AddWithAuthorshipsAsync(publication, authorships, cancellationToken);
        _logger.LogInformation("Ấn phẩm mới {PubId} '{Title}' do {ActorId} nhập — chờ phê duyệt (FR-PUB-01).",
            publication.PubId, publication.Title, actorId);

        // (Thông báo đến người phê duyệt thuộc phạm vi tích hợp — xem giả định trong tài liệu thiết kế)
        return await BuildDetailAsync(publication.PubId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<PublicationDetailResponse> UpdateAsync(Guid actorId, Guid pubId, PublicationUpdateRequest request,
        CancellationToken cancellationToken = default)
    {
        // ----- B1: nạp ấn phẩm + kiểm tra quyền (FR-PUB-03) -----
        var publication = await RequirePublicationAsync(pubId, cancellationToken);
        if (!await _authorization.CanEditPublicationAsync(actorId, publication, cancellationToken))
        {
            // Sau khi phê duyệt chỉ Admin được sửa; người khác không được sửa ấn phẩm của người khác
            throw new PermissionDeniedException("chỉnh sửa ấn phẩm này");
        }

        // ----- B2: validate dữ liệu mới -----
        PublicationValidator.Validate(ToCreateLike(request), _clock);
        var doi = PublicationValidator.NormalizeDoi(request.Doi);

        // ----- B3: DOI mới không được trùng ấn phẩm khác -----
        if (doi is not null)
        {
            var existing = await _publicationRepository.FindByDoiAsync(doi, cancellationToken);
            if (existing is not null && existing.PubId != pubId)
            {
                throw new DuplicatePublicationException(doi);
            }
        }

        // ----- B4: áp metadata mới (state machine không bị đụng tới) + thay danh sách tác giả -----
        publication.UpdateMetadata(new Publication
        {
            Title = request.Title.Trim(),
            TitleEn = request.TitleEn,
            Abstract = request.Abstract,
            Keywords = request.Keywords,
            PubType = request.PubType,
            VenueName = request.VenueName.Trim(),
            VenueType = request.VenueType,
            VenueQuartile = request.VenueQuartile,
            ImpactFactor = request.ImpactFactor,
            PublicationYear = request.PublicationYear,
            Volume = request.Volume,
            Issue = request.Issue,
            Pages = request.Pages,
            Doi = doi,
            Issn = request.Issn,
            Isbn = request.Isbn,
            Url = request.Url
        });

        var authorships = request.Authors
            .Select(a => new Authorship
            {
                PubId = publication.PubId,
                UserId = a.UserId,
                AuthorOrder = a.AuthorOrder,
                IsCorresponding = a.IsCorresponding,
                CreditRoles = a.CreditRoles
            })
            .ToList();

        await _publicationRepository.UpdateCoreWithAuthorshipsAsync(publication, authorships, cancellationToken);
        _logger.LogInformation("Ấn phẩm {PubId} đã được cập nhật bởi {ActorId} (FR-PUB-03).", pubId, actorId);

        return await BuildDetailAsync(pubId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<PublicationDetailResponse> ApproveAsync(Guid actorId, Guid pubId, ApprovePublicationRequest request,
        CancellationToken cancellationToken = default)
    {
        // ----- B1: nạp ấn phẩm + kiểm tra quyền phê duyệt (FR-PUB-02) -----
        var publication = await RequirePublicationAsync(pubId, cancellationToken);
        if (!await _authorization.CanApproveAsync(actorId, cancellationToken))
        {
            throw new PermissionDeniedException("phê duyệt ấn phẩm");
        }

        // ----- B2: từ chối phải kèm lý do -----
        if (!request.Accept && string.IsNullOrWhiteSpace(request.ReasonIfRejected))
        {
            throw new ValidationException(new[] { "Phải ghi rõ lý do khi từ chối ấn phẩm (FR-PUB-02)." });
        }

        // ----- B3: state machine — chỉ Pending được phê duyệt/từ chối (InvalidStateTransition nếu sai) -----
        if (request.Accept)
        {
            publication.Approve();
        }
        else
        {
            publication.Reject(request.ReasonIfRejected!);
        }

        await _publicationRepository.UpdateStatusAsync(pubId, publication.Status, publication.RejectionReason, cancellationToken);
        _logger.LogInformation("Ấn phẩm {PubId} đã được {Decision} bởi {ActorId} (FR-PUB-02).",
            pubId, request.Accept ? "phê duyệt" : "từ chối", actorId);

        return await BuildDetailAsync(pubId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task SoftDeleteAsync(Guid actorId, Guid pubId, CancellationToken cancellationToken = default)
    {
        // ----- B1: nạp + kiểm tra quyền (FR-PUB-04: người nhập khi chưa duyệt hoặc Admin) -----
        var publication = await RequirePublicationAsync(pubId, cancellationToken);
        if (!await _authorization.CanDeletePublicationAsync(actorId, publication, cancellationToken))
        {
            throw new PermissionDeniedException("xóa ấn phẩm này");
        }

        // ----- B2: xóa MỀM — chỉ đánh dấu trạng thái Deleted (FR-PUB-04) -----
        publication.MarkDeleted();
        await _publicationRepository.UpdateStatusAsync(pubId, PublicationStatus.Deleted, null, cancellationToken);
        _logger.LogInformation("Ấn phẩm {PubId} đã được xóa mềm bởi {ActorId} (FR-PUB-04).", pubId, actorId);
    }

    /// <inheritdoc />
    public async Task<PublicationDetailResponse> GetByIdAsync(Guid pubId, CancellationToken cancellationToken = default)
    {
        return await BuildDetailAsync(pubId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<PagedResult<PublicationSummaryDto>> SearchAsync(Guid? actorId, PublicationSearchFilter filter,
        CancellationToken cancellationToken = default)
    {
        // ----- Quyết định phạm vi trạng thái theo quyền (FR-USER-04): mặc định chỉ dữ liệu công khai -----
        var statuses = new List<PublicationStatus> { PublicationStatus.Published };
        if (filter.IncludeUnpublished && actorId.HasValue)
        {
            if (await _authorization.CanApproveAsync(actorId.Value, cancellationToken))
            {
                statuses.AddRange(new[] { PublicationStatus.Pending, PublicationStatus.Rejected });
            }
        }

        // ----- Giao bộ lọc cho DAL (mọi giá trị đều qua tham số SQL) -----
        var criteria = new PublicationSearchCriteria
        {
            Keyword = filter.Keyword,
            AuthorName = filter.AuthorName,
            VenueNameKeyword = filter.VenueNameKeyword,
            FieldKeyword = filter.FieldKeyword,
            PubType = filter.PubType,
            VenueType = filter.VenueType,
            VenueQuartile = filter.VenueQuartile,
            YearFrom = filter.YearFrom,
            YearTo = filter.YearTo,
            Statuses = statuses,
            SortBy = filter.SortBy,
            Page = Math.Max(filter.Page, 1),
            PageSize = Math.Clamp(filter.PageSize, 1, 100) // mặc định 20/trang theo FR-PUB-05
        };

        var (items, total) = await _publicationRepository.SearchAsync(criteria, cancellationToken);
        return new PagedResult<PublicationSummaryDto>(
            items.Select(r => ToSummary(r.Publication, r.AuthorsBrief)).ToList(),
            criteria.Page, criteria.PageSize, total);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PublicationSummaryDto>> SearchExternalAsync(string keyword,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            throw new ValidationException(new[] { "Chuỗi tra cứu không được rỗng (FR-PUB-08)." });
        }

        var items = await _publicationRepository.SearchExternalAsync(keyword, MaxExternalResults, cancellationToken);
        return items.Select(p => ToSummary(p, string.Empty)).ToList();
    }

    /// <inheritdoc />
    public async Task<ExternalMetadataDto> FetchMetadataFromDoiAsync(string doi, CancellationToken cancellationToken = default)
    {
        // FR-PUB-07 / Mục 8.1: DOI phải hợp lệ trước khi gọi API ngoài (tiết kiệm 1 round-trip)
        if (!DoiValidator.IsValid(doi))
        {
            throw new ValidationException(new[] { "DOI không đúng định dạng chuẩn (Mục 6.2 SRS)." });
        }

        var metadata = await _crossrefClient.FetchByDoiAsync(doi.Trim(), cancellationToken);
        return metadata;
    }

    /// <inheritdoc />
    public async Task<int> UpdateCitationsFromOpenAlexAsync(CancellationToken cancellationToken = default)
    {
        // FR-INT-02 / Mục 8.2: hàng tuần quét các ấn phẩm có DOI, cập nhật citation_count
        var publications = await _publicationRepository.GetAllApprovedAsync(cancellationToken);
        var updatedCount = 0;

        foreach (var publication in publications)
        {
            if (string.IsNullOrWhiteSpace(publication.Doi))
            {
                continue;
            }

            // Client trả NULL khi API lỗi → giữ nguyên dữ liệu cũ (đúng Mục 8.2), không crash
            var citationCount = await _openAlexClient.TryGetCitationCountAsync(publication.Doi, cancellationToken);
            if (citationCount.HasValue && citationCount.Value != publication.CitationCount)
            {
                await _publicationRepository.UpdateCitationCountAsync(publication.PubId, citationCount.Value, cancellationToken);
                updatedCount++;
            }

            // Nhịp gọi lịch sự để tránh bị chặn IP (Mục 8.3: rate limiting)
            await Task.Delay(TimeSpan.FromMilliseconds(100), cancellationToken);
        }

        _logger.LogInformation("Cập nhật trích dẫn từ OpenAlex hoàn tất: {Count}/{Total} ấn phẩm thay đổi.",
            updatedCount, publications.Count);
        return updatedCount;
    }

    // ---------- Phương thức nội bộ ----------

    /// <summary>Nạp ấn phẩm hoặc ném PublicationNotFoundException.</summary>
    private async Task<Publication> RequirePublicationAsync(Guid pubId, CancellationToken cancellationToken) =>
        await _publicationRepository.FindByIdAsync(pubId, cancellationToken)
        ?? throw new PublicationNotFoundException(pubId);

    /// <summary>
    /// Đóng gói chi tiết ấn phẩm thành DTO đầy đủ (FR-PUB-06): metadata + tác giả (tên thật) + người nhập.
    /// </summary>
    private async Task<PublicationDetailResponse> BuildDetailAsync(Guid pubId, CancellationToken cancellationToken)
    {
        var publication = await RequirePublicationAsync(pubId, cancellationToken);
        var authorships = await _authorshipRepository.ListByPublicationAsync(pubId, cancellationToken);

        var authorNames = new Dictionary<Guid, string>();
        var creatorName = string.Empty;
        foreach (var authorship in authorships)
        {
            if (!authorNames.ContainsKey(authorship.UserId))
            {
                authorNames[authorship.UserId] =
                    (await _userRepository.FindByIdAsync(authorship.UserId, cancellationToken))?.FullName ?? "(ẩn)";
            }
        }

        creatorName = (await _userRepository.FindByIdAsync(publication.CreatedBy, cancellationToken))?.FullName ?? "(ẩn)";

        return new PublicationDetailResponse(
            publication.PubId, publication.Title, publication.TitleEn, publication.Abstract, publication.Keywords,
            publication.PubType, publication.VenueName, publication.VenueType, publication.VenueQuartile,
            publication.ImpactFactor, publication.PublicationYear, publication.Volume, publication.Issue,
            publication.Pages, publication.Doi, publication.Issn, publication.Isbn, publication.Url,
            publication.CitationCount, publication.CitationUpdatedAt, publication.Status,
            publication.RejectionReason, publication.CreatedBy, creatorName,
            authorships.Select(a => new AuthorDisplayDto(
                a.UserId, authorNames.GetValueOrDefault(a.UserId, "(ẩn)"), a.AuthorOrder,
                a.IsCorresponding, a.CreditRoles)).ToList());
    }

    private static PublicationSummaryDto ToSummary(Publication p, string authorsBrief) => new(
        p.PubId, p.Title, p.PubType, p.VenueName, p.VenueQuartile, p.PublicationYear,
        p.CitationCount, p.Status, AuthorsBrief: authorsBrief);

    /// <summary>UpdateRequest và CreateRequest cùng shape — dùng lại validator bằng cách đóng gói.</summary>
    private static PublicationCreateRequest ToCreateLike(PublicationUpdateRequest r) => new(
        r.Title, r.PubType, r.VenueName, r.VenueType, r.PublicationYear, r.Authors,
        r.TitleEn, r.Abstract, r.Keywords, r.VenueQuartile, r.ImpactFactor,
        r.Volume, r.Issue, r.Pages, r.Doi, r.Issn, r.Isbn, r.Url);
}

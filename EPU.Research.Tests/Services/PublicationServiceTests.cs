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

/// <summary>Test PublicationService — FR-PUB-01..08: tạo/sửa/phê duyệt/xóa mềm/tìm kiếm/tích hợp DOI.</summary>
public class PublicationServiceTests
{
    private readonly Mock<IPublicationRepository> _publicationRepository = new();
    private readonly Mock<IAuthorshipRepository> _authorshipRepository = new();
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IAuthorizationService> _authorization = new();
    private readonly Mock<ICrossrefClient> _crossref = new();
    private readonly Mock<IOpenAlexClient> _openAlex = new();
    private readonly FixedTimeProvider _clock = FixedTimeProvider.Default;

    private PublicationService CreateService() => new(
        _publicationRepository.Object, _authorshipRepository.Object, _userRepository.Object,
        _authorization.Object, _crossref.Object, _openAlex.Object, _clock,
        NullLogger<PublicationService>.Instance);

    [Fact]
    public async Task Create_ValidRequest_InsertsPendingPublicationWithAuthorships()
    {
        // Arrange — giả lập CSDL lưu thật: bắt entity khi INSERT rồi trả lại khi tra cứu chi tiết
        var authorId = Guid.NewGuid();
        Publication? savedPublication = null;
        _userRepository.Setup(r => r.FindByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(TestData.NewUser());
        _publicationRepository.Setup(r => r.FindByDoiAsync("10.1000/test.12345", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Publication?)null);
        _authorshipRepository.Setup(r => r.ListByPublicationAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _publicationRepository.Setup(r => r.AddWithAuthorshipsAsync(
                It.IsAny<Publication>(), It.IsAny<IReadOnlyList<Authorship>>(), It.IsAny<CancellationToken>()))
            .Callback<Publication, IReadOnlyList<Authorship>, CancellationToken>((p, _, _) => savedPublication = p)
            .ReturnsAsync(Guid.NewGuid());
        _publicationRepository.Setup(r => r.FindByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => savedPublication);

        var service = CreateService();

        // Act
        var detail = await service.CreateAsync(authorId, TestData.NewCreateRequest(authorId));

        // Assert — lưu trạng thái Pending (FR-PUB-01) + đúng danh sách tác giả
        _publicationRepository.Verify(r => r.AddWithAuthorshipsAsync(
            It.Is<Publication>(p => p.Status == PublicationStatus.Pending
                                    && p.CreatedBy == authorId
                                    && p.Doi == "10.1000/test.12345"),
            It.Is<IReadOnlyList<Authorship>>(list => list.Count == 1 && list[0].UserId == authorId),
            It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(PublicationStatus.Pending, detail.Status);
    }

    [Fact]
    public async Task Create_MissingTitle_ThrowsValidation()
    {
        var authorId = Guid.NewGuid();
        var request = TestData.NewCreateRequest(authorId) with { Title = "   " };

        var exception = await Assert.ThrowsAsync<ValidationException>(
            () => CreateService().CreateAsync(authorId, request));

        Assert.Contains(exception.Errors, e => e.Contains("Tiêu đề"));
    }

    [Fact]
    public async Task Create_InvalidDoiFormat_ThrowsValidation()
    {
        // Mục 6.2 SRS: DOI phải khớp regex ^10\.\d{4,9}/...
        var authorId = Guid.NewGuid();
        var request = TestData.NewCreateRequest(authorId) with { Doi = "not-a-doi" };

        var exception = await Assert.ThrowsAsync<ValidationException>(
            () => CreateService().CreateAsync(authorId, request));

        Assert.Contains(exception.Errors, e => e.Contains("DOI"));
    }

    [Fact]
    public async Task Create_YearBeyondNextYear_ThrowsValidation()
    {
        // Mục 6.2 SRS: năm xuất bản ≤ năm hiện tại + 1
        var authorId = Guid.NewGuid();
        var request = TestData.NewCreateRequest(authorId) with { PublicationYear = TestData.CurrentYear + 2 };

        var exception = await Assert.ThrowsAsync<ValidationException>(
            () => CreateService().CreateAsync(authorId, request));

        Assert.Contains(exception.Errors, e => e.Contains("năm hiện tại + 1"));
    }

    [Fact]
    public async Task Create_DuplicateDoi_ThrowsDuplicatePublication()
    {
        var authorId = Guid.NewGuid();
        _publicationRepository.Setup(r => r.FindByDoiAsync("10.1000/test.12345", It.IsAny<CancellationToken>()))
            .ReturnsAsync(TestData.NewPublication(authorId, status: PublicationStatus.Published, doi: "10.1000/test.12345"));

        var exception = await Assert.ThrowsAsync<DuplicatePublicationException>(
            () => CreateService().CreateAsync(authorId, TestData.NewCreateRequest(authorId)));

        Assert.Contains("10.1000/test.12345", exception.Message);
    }

    [Fact]
    public async Task Create_NoAuthors_ThrowsValidation()
    {
        // Mục 6.2: tổng số tác giả ≥ 1
        var authorId = Guid.NewGuid();
        var request = TestData.NewCreateRequest(authorId) with { Authors = [] };

        var exception = await Assert.ThrowsAsync<ValidationException>(
            () => CreateService().CreateAsync(authorId, request));

        Assert.Contains(exception.Errors, e => e.Contains("ít nhất một tác giả"));
    }

    [Fact]
    public async Task Create_DuplicateAuthorEntries_ThrowsValidation()
    {
        // Ràng buộc UNIQUE (pub_id, user_id) — Mục 6.2
        var authorId = Guid.NewGuid();
        var request = TestData.NewCreateRequest(authorId) with
        {
            Authors = [new AuthorInputDto(authorId, 1, false), new AuthorInputDto(authorId, 2, true)]
        };

        var exception = await Assert.ThrowsAsync<ValidationException>(
            () => CreateService().CreateAsync(authorId, request));

        Assert.Contains(exception.Errors, e => e.Contains("một lần"));
    }

    [Fact]
    public async Task Create_GuestActor_ThrowsPermissionDenied()
    {
        await Assert.ThrowsAsync<PermissionDeniedException>(
            () => CreateService().CreateAsync(Guid.Empty, TestData.NewCreateRequest(Guid.NewGuid())));
    }

    [Fact]
    public async Task Approve_ByManagerWhilePending_ChangesToPublished()
    {
        var pubId = Guid.NewGuid();
        var publication = TestData.NewPublication(Guid.NewGuid(), status: PublicationStatus.Pending);
        _publicationRepository.Setup(r => r.FindByIdAsync(pubId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(publication);
        _authorization.Setup(a => a.CanApproveAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _userRepository.Setup(r => r.FindByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(TestData.NewUser());
        _authorshipRepository.Setup(r => r.ListByPublicationAsync(pubId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _publicationRepository.Setup(r => r.UpdateStatusAsync(
                pubId, PublicationStatus.Published, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var detail = await CreateService().ApproveAsync(Guid.NewGuid(), pubId, new ApprovePublicationRequest(true));

        Assert.Equal(PublicationStatus.Published, detail.Status);
    }

    [Fact]
    public async Task Approve_RejectionWithoutReason_ThrowsValidation()
    {
        // FR-PUB-02: từ chối phải kèm lý do
        var pubId = Guid.NewGuid();
        _publicationRepository.Setup(r => r.FindByIdAsync(pubId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(TestData.NewPublication(Guid.NewGuid(), status: PublicationStatus.Pending));
        _authorization.Setup(a => a.CanApproveAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var exception = await Assert.ThrowsAsync<ValidationException>(
            () => CreateService().ApproveAsync(Guid.NewGuid(), pubId, new ApprovePublicationRequest(false)));

        Assert.Contains(exception.Errors, e => e.Contains("lý do"));
    }

    [Fact]
    public async Task Approve_RejectionWithReason_ChangesToRejected()
    {
        var pubId = Guid.NewGuid();
        var publication = TestData.NewPublication(Guid.NewGuid(), status: PublicationStatus.Pending);
        _publicationRepository.Setup(r => r.FindByIdAsync(pubId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(publication);
        _authorization.Setup(a => a.CanApproveAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _userRepository.Setup(r => r.FindByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(TestData.NewUser());
        _authorshipRepository.Setup(r => r.ListByPublicationAsync(pubId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _publicationRepository.Setup(r => r.UpdateStatusAsync(
                pubId, PublicationStatus.Rejected, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var detail = await CreateService().ApproveAsync(Guid.NewGuid(), pubId,
            new ApprovePublicationRequest(false, "Thiếu dữ liệu thực nghiệm."));

        Assert.Equal(PublicationStatus.Rejected, detail.Status);
        Assert.NotNull(detail.RejectionReason);
    }

    [Fact]
    public async Task Approve_AlreadyPublished_ThrowsInvalidStateTransition()
    {
        // State machine (policy.md Mục 5): chỉ Pending được phê duyệt
        var pubId = Guid.NewGuid();
        _publicationRepository.Setup(r => r.FindByIdAsync(pubId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(TestData.NewPublication(Guid.NewGuid(), status: PublicationStatus.Published));
        _authorization.Setup(a => a.CanApproveAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await Assert.ThrowsAsync<Domain.Exceptions.InvalidStateTransitionException>(
            () => CreateService().ApproveAsync(Guid.NewGuid(), pubId, new ApprovePublicationRequest(true)));
    }

    [Fact]
    public async Task Approve_ByStudent_ThrowsPermissionDenied()
    {
        var pubId = Guid.NewGuid();
        _publicationRepository.Setup(r => r.FindByIdAsync(pubId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(TestData.NewPublication(Guid.NewGuid(), status: PublicationStatus.Pending));
        _authorization.Setup(a => a.CanApproveAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        await Assert.ThrowsAsync<PermissionDeniedException>(
            () => CreateService().ApproveAsync(Guid.NewGuid(), pubId, new ApprovePublicationRequest(true)));
    }

    [Fact]
    public async Task Update_ByOtherUser_ThrowsPermissionDenied()
    {
        var pubId = Guid.NewGuid();
        _publicationRepository.Setup(r => r.FindByIdAsync(pubId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(TestData.NewPublication(Guid.NewGuid(), status: PublicationStatus.Pending));
        _authorization.Setup(a => a.CanEditPublicationAsync(It.IsAny<Guid>(),
                It.IsAny<Publication>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        await Assert.ThrowsAsync<PermissionDeniedException>(
            () => CreateService().UpdateAsync(Guid.NewGuid(), pubId, null!));
    }

    [Fact]
    public async Task Update_NewDoiConflictsAnotherPublication_ThrowsDuplicate()
    {
        var pubId = Guid.NewGuid();
        var publication = TestData.NewPublication(Guid.NewGuid(), status: PublicationStatus.Pending, doi: null);
        _publicationRepository.Setup(r => r.FindByIdAsync(pubId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(publication);
        _authorization.Setup(a => a.CanEditPublicationAsync(It.IsAny<Guid>(),
                It.IsAny<Publication>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _publicationRepository.Setup(r => r.FindByDoiAsync("10.1000/conflict.1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(TestData.NewPublication(Guid.NewGuid(), doi: "10.1000/conflict.1"));

        var request = TestData.NewUpdateRequest(Guid.NewGuid()) with { Doi = "10.1000/conflict.1" };

        await Assert.ThrowsAsync<DuplicatePublicationException>(
            () => CreateService().UpdateAsync(Guid.NewGuid(), pubId, request));
    }

    [Fact]
    public async Task SoftDelete_ByCreatorWhilePending_SetsDeletedStatus()
    {
        // FR-PUB-04: xóa mềm — chỉ đánh dấu Deleted, KHÔNG xóa vật lý
        var pubId = Guid.NewGuid();
        var publication = TestData.NewPublication(Guid.NewGuid(), status: PublicationStatus.Pending);
        _publicationRepository.Setup(r => r.FindByIdAsync(pubId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(publication);
        _authorization.Setup(a => a.CanDeletePublicationAsync(It.IsAny<Guid>(),
                It.IsAny<Publication>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _publicationRepository.Setup(r => r.UpdateStatusAsync(
                pubId, PublicationStatus.Deleted, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        await CreateService().SoftDeleteAsync(Guid.NewGuid(), pubId);

        // Verify: chỉ gọi UpdateStatusAsync với Deleted — không có phương thức xóa vật lý nào được gọi
        _publicationRepository.Verify(r => r.UpdateStatusAsync(
            pubId, PublicationStatus.Deleted, null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetById_UnknownId_ThrowsPublicationNotFound()
    {
        _publicationRepository.Setup(r => r.FindByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Publication?)null);

        await Assert.ThrowsAsync<PublicationNotFoundException>(() => CreateService().GetByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task Search_PublicUser_QueriesOnlyPublishedStatus()
    {
        // FR-USER-04/FR-PUB-05: khách + người thường chỉ thấy dữ liệu công khai
        _authorization.Setup(a => a.CanApproveAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _publicationRepository.Setup(r => r.SearchAsync(It.IsAny<PublicationSearchCriteria>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(([], 0));

        await CreateService().SearchAsync(Guid.NewGuid(), new PublicationSearchFilter(IncludeUnpublished: true));

        _publicationRepository.Verify(r => r.SearchAsync(
            It.Is<PublicationSearchCriteria>(c =>
                c.Statuses.Count == 1 && c.Statuses[0] == PublicationStatus.Published),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Search_ManagerWantsUnpublished_IncludesPendingAndRejected()
    {
        _authorization.Setup(a => a.CanApproveAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _publicationRepository.Setup(r => r.SearchAsync(It.IsAny<PublicationSearchCriteria>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(([], 0));

        await CreateService().SearchAsync(Guid.NewGuid(), new PublicationSearchFilter(IncludeUnpublished: true));

        _publicationRepository.Verify(r => r.SearchAsync(
            It.Is<PublicationSearchCriteria>(c => c.Statuses.Count == 3), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SearchExternal_EmptyKeyword_ThrowsValidation()
    {
        await Assert.ThrowsAsync<ValidationException>(() => CreateService().SearchExternalAsync("   "));
    }

    [Fact]
    public async Task FetchMetadataFromDoi_InvalidDoiFormat_ThrowsValidationBeforeHttpCall()
    {
        // Tiết kiệm round-trip: DOI sai định dạng bị chặn tại BLL, không gọi API ngoài
        await Assert.ThrowsAsync<ValidationException>(
            () => CreateService().FetchMetadataFromDoiAsync("invalid-doi"));
        _crossref.Verify(c => c.FetchByDoiAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task FetchMetadataFromDoi_ValidDoi_CallsCrossref()
    {
        _crossref.Setup(c => c.FetchByDoiAsync("10.1000/ok.1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ExternalMetadataDto("Test title", "Journal", 2025, null, null, null, "10.1000/ok.1", null, []));

        var metadata = await CreateService().FetchMetadataFromDoiAsync("10.1000/ok.1");

        Assert.Equal("Test title", metadata.Title);
    }

    [Fact]
    public async Task UpdateCitationsFromOpenAlex_Failure_KeepsOldCitationCount()
    {
        // Mục 8.2: API lỗi → giữ nguyên dữ liệu cũ, log warning, không crash
        var pubId = Guid.NewGuid();
        var authorId = Guid.NewGuid();
        var publication = TestData.NewPublication(authorId, status: PublicationStatus.Published, citationCount: 7);
        publication.Doi = "10.1000/old.1";

        _openAlex.Setup(o => o.TryGetCitationCountAsync("10.1000/old.1", It.IsAny<CancellationToken>()))
            .ReturnsAsync((int?)null); // API lỗi
        _publicationRepository.Setup(r => r.GetAllApprovedAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([publication]);

        var updated = await CreateService().UpdateCitationsFromOpenAlexAsync();

        Assert.Equal(0, updated);
        _publicationRepository.Verify(r => r.UpdateCitationCountAsync(
            It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateCitationsFromOpenAlex_NewCount_UpdatesDatabase()
    {
        var authorId = Guid.NewGuid();
        var publication = TestData.NewPublication(authorId, status: PublicationStatus.Published, citationCount: 7);
        publication.Doi = "10.1000/up.1";

        _openAlex.Setup(o => o.TryGetCitationCountAsync("10.1000/up.1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(9);
        _publicationRepository.Setup(r => r.GetAllApprovedAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([publication]);
        _publicationRepository.Setup(r => r.UpdateCitationCountAsync(
                publication.PubId, 9, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var updated = await CreateService().UpdateCitationsFromOpenAlexAsync();

        Assert.Equal(1, updated);
        _publicationRepository.VerifyAll();
    }
}

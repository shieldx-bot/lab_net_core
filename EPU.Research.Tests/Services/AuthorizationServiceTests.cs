using EPU.Research.Application.Services;
using EPU.Research.Domain.Enums;
using EPU.Research.Infrastructure.Repositories;
using EPU.Research.Tests.Helpers;
using Moq;

namespace EPU.Research.Tests.Services;

/// <summary>Test ma trận RBAC — FR-USER-04 (kiểm tra quyền tại tầng Service).</summary>
public class AuthorizationServiceTests
{
    private readonly Mock<IUserRepository> _userRepository = new();

    private AuthorizationService CreateService() => new(_userRepository.Object);

    private void SetupRole(Guid userId, UserRole role)
    {
        _userRepository.Setup(r => r.FindByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(TestData.NewUser(role: role));
    }

    // ----- Phê duyệt ấn phẩm (FR-PUB-02): Admin + Manager -----
    [Theory]
    [InlineData(UserRole.Admin, true)]
    [InlineData(UserRole.Manager, true)]
    [InlineData(UserRole.Lecturer, false)]
    [InlineData(UserRole.Student, false)]
    public async Task CanApprove_RoleMatrix_ExpectedResult(UserRole role, bool expected)
    {
        var userId = Guid.NewGuid();
        SetupRole(userId, role);

        var result = await CreateService().CanApproveAsync(userId);

        Assert.Equal(expected, result);
    }

    // ----- Quản lý người dùng: chỉ Admin -----
    [Theory]
    [InlineData(UserRole.Admin, true)]
    [InlineData(UserRole.Manager, false)]
    [InlineData(UserRole.Student, false)]
    public async Task CanManageUsers_RoleMatrix_ExpectedResult(UserRole role, bool expected)
    {
        var userId = Guid.NewGuid();
        SetupRole(userId, role);

        var result = await CreateService().CanManageUsersAsync(userId);

        Assert.Equal(expected, result);
    }

    // ----- Xem toàn bộ điểm (FR-RANK-04): Admin + Manager -----
    [Theory]
    [InlineData(UserRole.Admin, true)]
    [InlineData(UserRole.Manager, true)]
    [InlineData(UserRole.Student, false)]
    public async Task CanViewAllScores_RoleMatrix_ExpectedResult(UserRole role, bool expected)
    {
        var userId = Guid.NewGuid();
        SetupRole(userId, role);

        var result = await CreateService().CanViewAllScoresAsync(userId);

        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task CanEditPublication_CreatorWhilePending_Allowed()
    {
        // FR-PUB-03: người nhập được sửa khi ấn phẩm còn chờ phê duyệt
        var creatorId = Guid.NewGuid();
        var publication = TestData.NewPublication(createdBy: creatorId, status: PublicationStatus.Pending);

        var result = await CreateService().CanEditPublicationAsync(creatorId, publication);

        Assert.True(result);
        // Không cần tra CSDL vì trường hợp 1 tác giả đã đúng sớm (early return)
    }

    [Fact]
    public async Task CanEditPublication_OtherUserWhilePending_Denied()
    {
        var publication = TestData.NewPublication(createdBy: Guid.NewGuid(), status: PublicationStatus.Pending);
        var strangerId = Guid.NewGuid();
        SetupRole(strangerId, UserRole.Student);

        var result = await CreateService().CanEditPublicationAsync(strangerId, publication);

        Assert.False(result);
    }

    [Fact]
    public async Task CanEditPublication_PublishedByNonAdmin_Denied()
    {
        // FR-PUB-03: sau khi phê duyệt chỉ Admin được sửa
        var creatorId = Guid.NewGuid();
        var publication = TestData.NewPublication(createdBy: creatorId, status: PublicationStatus.Published);
        SetupRole(creatorId, UserRole.Lecturer);

        var result = await CreateService().CanEditPublicationAsync(creatorId, publication);

        Assert.False(result);
    }

    [Fact]
    public async Task CanEditPublication_PublishedByAdmin_Allowed()
    {
        var adminId = Guid.NewGuid();
        var publication = TestData.NewPublication(createdBy: Guid.NewGuid(), status: PublicationStatus.Published);
        SetupRole(adminId, UserRole.Admin);

        var result = await CreateService().CanEditPublicationAsync(adminId, publication);

        Assert.True(result);
    }

    [Fact]
    public async Task CanDeletePublication_CreatorWhilePending_Allowed()
    {
        // FR-PUB-04: người nhập xóa mềm khi còn chờ phê duyệt
        var creatorId = Guid.NewGuid();
        var publication = TestData.NewPublication(createdBy: creatorId, status: PublicationStatus.Pending);

        var result = await CreateService().CanDeletePublicationAsync(creatorId, publication);

        Assert.True(result);
    }

    [Fact]
    public async Task CanDeletePublication_CreatorAfterPublished_Denied()
    {
        var creatorId = Guid.NewGuid();
        var publication = TestData.NewPublication(createdBy: creatorId, status: PublicationStatus.Published);
        SetupRole(creatorId, UserRole.Student);

        var result = await CreateService().CanDeletePublicationAsync(creatorId, publication);

        Assert.False(result);
    }
}

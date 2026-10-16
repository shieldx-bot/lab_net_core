using EPU.Research.Application.Exceptions;
using EPU.Research.Application.Services;
using EPU.Research.Application.Validators;
using EPU.Research.Tests.Helpers;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EPU.Research.Tests.Services;

/// <summary>Test validator + bảo mật băm mật khẩu (Mục 6.2 & 9 SRS, policy.md Mục 10).</summary>
public class ValidatorsAndSecurityTests
{
    // ================= DOI regex — Mục 6.2 SRS =================

    [Theory]
    [InlineData("10.1073/pnas.0507655102")]     // DOI thực tế từ tài liệu tham khảo SRS
    [InlineData("10.1038/520429a")]
    [InlineData("10.1000/TEST.12345")]
    [InlineData("10.1234/ABC_123(x)")]
    public void DoiValidator_ValidFormats_Passes(string doi) => Assert.True(DoiValidator.IsValid(doi));

    [Theory]
    [InlineData("not-a-doi")]                   // không bắt đầu 10.
    [InlineData("9.1234/abc")]                  // prefix sai
    [InlineData("10.abc/xyz")]                  // suffix của prefix không phải số
    [InlineData("10.1234/ has space")]
    public void DoiValidator_InvalidFormats_Fails(string doi) => Assert.False(DoiValidator.IsValid(doi));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void DoiValidator_EmptyIsOptional_Passes(string? doi) => Assert.True(DoiValidator.IsValid(doi));

    // ================= Email / mã số / mật khẩu — FR-USER-01 =================

    [Theory]
    [InlineData("user@epu.edu.vn", true)]
    [InlineData("user.name+tag@domain.vn", true)]
    [InlineData("no-at-sign.vn", false)]
    [InlineData("user@.vn", false)]
    [InlineData("", false)]
    public void EmailValidator_BasicMatrix(string email, bool expected) =>
        Assert.Equal(expected, BasicValidators.IsValidEmail(email));

    [Theory]
    [InlineData("GV001", true)]
    [InlineData("SV2024-001", true)]
    [InlineData("ab", false)]                   // quá ngắn
    [InlineData("có dấu/@!", false)]            // ký tự không hợp lệ
    public void EmployeeIdValidator_BasicMatrix(string employeeId, bool expected) =>
        Assert.Equal(expected, BasicValidators.IsValidEmployeeId(employeeId));

    [Fact]
    public void PublicationValidator_MaxAllowedYear_IsCurrentYearPlus1()
    {
        // Con số cụ thể trong SRS: năm hiện tại + 1 (Mục 6.2)
        Assert.Equal(TestData.CurrentYear + 1, PublicationValidator.MaxAllowedYear(FixedTimeProvider.Default));
    }

    // ================= BCrypt cost 12 — Mục 9.1 SRS =================

    [Fact]
    public void BCryptPasswordHasher_HashContainsCost12_AndVerifiesCorrectly()
    {
        var hasher = new BCryptPasswordHasher();
        var hash = hasher.Hash("Passw0rd!");

        // Chuỗi băm BCrypt cost 12 bắt đầu bằng $2a$12$ (hoặc $2b$12$...)
        Assert.Matches(@"^\$2[abxy]\$12\$", hash);
        Assert.True(hasher.Verify("Passw0rd!", hash));
        Assert.False(hasher.Verify("SaiMatKhau", hash));
        // Salt tự sinh: 2 lần băm cùng mật khẩu cho 2 chuỗi khác nhau
        Assert.NotEqual(hasher.Hash("Passw0rd!"), hash);
    }

    [Fact]
    public void BCryptPasswordHasher_CostFactorConstant_Is12() => Assert.Equal(12, BCryptPasswordHasher.CostFactor);

    // ================= Ngoại lệ hệ thống (policy.md Mục 7) =================

    [Fact]
    public void ResearchSystemExceptions_AllInheritBaseClass()
    {
        Assert.IsAssignableFrom<ResearchSystemException>(new DuplicatePublicationException("10.1/x"));
        Assert.IsAssignableFrom<ResearchSystemException>(new PublicationNotFoundException(Guid.NewGuid()));
        Assert.IsAssignableFrom<ResearchSystemException>(new AccountLockedException(DateTime.UtcNow.AddMinutes(5)));
        Assert.IsAssignableFrom<ResearchSystemException>(new PermissionDeniedException("test"));
        Assert.IsAssignableFrom<ResearchSystemException>(new AlgorithmConfigurationException("test"));
        Assert.IsAssignableFrom<ResearchSystemException>(new ExternalServiceException("test"));
    }
}

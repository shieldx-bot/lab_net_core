using System.Text.RegularExpressions;

namespace EPU.Research.Application.Validators;

/// <summary>
/// Validator dùng chung cho dữ liệu người dùng (DRY — policy.md Mục 5).
/// Email và mã số CB/SV kiểm tra theo FR-USER-01.
/// </summary>
public static partial class BasicValidators
{
    // Email đơn giản, đủ dùng cho nghiệp vụ nội bộ (local@domain.tld)
    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled)]
    private static partial Regex EmailPattern();

    // Mã số CB/SV: 4..20 ký tự gồm chữ, số, gạch ngang/chấm (giả định định dạng nội bộ — xem tài liệu giả định)
    [GeneratedRegex(@"^[A-Za-z0-9.\-]{4,20}$", RegexOptions.Compiled)]
    private static partial Regex EmployeeIdPattern();

    public static bool IsValidEmail(string? email) =>
        !string.IsNullOrWhiteSpace(email) && EmailPattern().IsMatch(email.Trim());

    public static bool IsValidEmployeeId(string? employeeId) =>
        !string.IsNullOrWhiteSpace(employeeId) && EmployeeIdPattern().IsMatch(employeeId.Trim());

    /// <summary>Chính sách mật khẩu tối thiểu (giả định nhóm: ≥ 8 ký tự, có chữ và số).</summary>
    public static bool IsValidPassword(string? password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
        {
            return false;
        }

        var hasLetter = password.Any(char.IsLetter);
        var hasDigit = password.Any(char.IsDigit);
        return hasLetter && hasDigit;
    }
}

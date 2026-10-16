using System.Text.RegularExpressions;

namespace EPU.Research.Application.Validators;

/// <summary>
/// Validator dùng chung — DOI theo đúng regex Mục 6.2 SRS.
/// Đặt trong Validators/ để tái sử dụng cho nhiều phân hệ (DRY — policy.md Mục 5).
/// </summary>
public static partial class DoiValidator
{
    // Ràng buộc định dạng DOI theo Mục 6.2 SRS (RegexOptions.Compiled — tối ưu hiệu năng)
    [GeneratedRegex(@"^10\.\d{4,9}/[-._;()/:A-Z0-9]+$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex DoiPattern();

    /// <summary>Kiểm tra DOI hợp lệ; chuỗi rỗng/NULL được coi là hợp lệ (DOI là trường tùy chọn).</summary>
    public static bool IsValid(string? doi)
    {
        if (string.IsNullOrWhiteSpace(doi))
        {
            return true;
        }

        return DoiPattern().IsMatch(doi.Trim());
    }
}

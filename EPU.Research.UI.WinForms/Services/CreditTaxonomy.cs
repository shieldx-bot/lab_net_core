using System;
using System.Collections.Generic;

namespace EPU.Research.UI.WinForms.Services;

/// <summary>
/// Bảng phân định vai trò CRediT (Contributor Roles Taxonomy) — chuẩn quốc tế 14 vai trò,
/// đối chiếu credit.niso.org. Dùng cho Trình biên soạn ấn phẩm (Màn hình 5, FR-PUB-01)
/// và xuất Phiếu điểm / hồ sơ nộp (FR-PUB-02/06).
/// </summary>
public static class CreditTaxonomy
{
    /// <summary>Một vai trò CRediT: tên gốc tiếng Anh + mô tả tiếng Việt.</summary>
    public record CreditRole(string Name, string DescriptionVi);

    /// <summary>Đủ 14 vai trò theo chuẩn CRediT (thứ tự chính thức NISO).</summary>
    public static readonly CreditRole[] All =
    {
        new("Conceptualization", "Xây dựng ý tưởng, hình thành mục tiêu nghiên cứu tổng thể"),
        new("Data curation", "Quản lý dữ liệu: thu thập, làm sạch, chú giải, duy trì"),
        new("Formal Analysis", "Phân tích thống kê/toán học chính thức trên dữ liệu"),
        new("Funding acquisition", "Tìm kiếm và huy động nguồn tài trợ cho nghiên cứu"),
        new("Investigation", "Thực hiện thí nghiệm, khảo sát, thu thập dữ liệu thực nghiệm"),
        new("Methodology", "Thiết kế phương pháp luận, xây dựng thuật toán/quy trình"),
        new("Project administration", "Quản trị dự án: kế hoạch, tiến độ, phối hợp nhóm"),
        new("Resources", "Cung cấp tài nguyên: thiết bị, máy tính, dữ liệu, vật liệu"),
        new("Software", "Lập trình, phát triển mã nguồn, triển khai phần mềm"),
        new("Supervision", "Giám sát học thuật, hướng dẫn và chịu trách nhiệm nhóm"),
        new("Validation", "Kiểm chứng kết quả, tái lập thí nghiệm, xác thực độ tin cậy"),
        new("Visualization", "Trực quan hóa dữ liệu, vẽ biểu đồ, hình minh họa"),
        new("Writing – original draft", "Viết bản thảo đầu tiên (Initial Writing)"),
        new("Writing – review & editing", "Chỉnh sửa, phản biện nội dung bản thảo trước khi nộp")
    };

    /// <summary>Danh sách tên vai trò (dùng cho UI và ánh xạ nhanh).</summary>
    public static IReadOnlyList<string> Names => _names ??= Array.ConvertAll(All, r => r.Name);
    private static string[]? _names;

    /// <summary>Mô tả tiếng Việt của một vai trò; trả về rỗng nếu không tìm thấy.</summary>
    public static string Describe(string roleName)
    {
        foreach (var r in All)
            if (string.Equals(r.Name, roleName, StringComparison.OrdinalIgnoreCase))
                return r.DescriptionVi;
        return "";
    }

    /// <summary>
    /// Chuẩn hóa danh sách vai trò tự do (nhập tay/legacy) về đúng 14 vai trò CRediT:
    /// khớp gần đúng không phân biệt hoa thường và dấu gạch ngang; vai trò lạ bị loại.
    /// </summary>
    public static List<string> Normalize(IEnumerable<string>? roles)
    {
        var result = new List<string>();
        if (roles is null) return result;
        foreach (var raw in roles)
        {
            var hit = Match(raw);
            if (hit is not null && !result.Contains(hit)) result.Add(hit);
        }
        return result;
    }

    /// <summary>Tìm vai trò chuẩn khớp gần đúng với chuỗi tự do.</summary>
    public static string? Match(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        string key = Canonical(raw);
        foreach (var r in All)
            if (Canonical(r.Name) == key) return r.Name;

        // Khớp mở rộng cho các biến thể legacy trong dữ liệu demo
        foreach (var r in All)
        {
            string rn = Canonical(r.Name);
            if (rn.Contains(key, StringComparison.Ordinal) || key.Contains(rn, StringComparison.Ordinal))
                return r.Name;
        }
        return null;
    }

    private static string Canonical(string s)
        => s.ToLowerInvariant().Replace("–", "-").Replace("—", "-").Replace("_", "-").Trim();
}

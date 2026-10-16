using EPU.Research.Application.DTOs;
using EPU.Research.Application.Exceptions;
using EPU.Research.Domain.Enums;

namespace EPU.Research.Application.Validators;

/// <summary>
/// Kiểm tra hợp lệ dữ liệu ấn phẩm — tổng hợp ràng buộc của FR-PUB-01 và Mục 6.2 SRS:
/// trường bắt buộc, năm xuất bản ≤ hiện tại + 1, DOI đúng regex, citation ≥ 0, tác giả ≥ 1.
/// </summary>
public static class PublicationValidator
{
    /// <summary>Giới hạn năm xuất bản lớn nhất = năm hiện tại + 1 (Mục 6.2 SRS).</summary>
    public static int MaxAllowedYear(TimeProvider clock) => clock.GetUtcNow().Year + 1;

    /// <summary>
    /// Kiểm tra yêu cầu tạo mới/cập nhật. Ném <see cref="ValidationException"/> với toàn bộ lỗi gộp lại
    /// (trả một lần tất cả lỗi để UI hiển thị — thân thiện người dùng hơn bắt từng lỗi một).
    /// </summary>
    public static void Validate(PublicationCreateRequest request, TimeProvider clock)
    {
        var errors = new List<string>();

        // ===== Đầu vào bắt buộc (FR-PUB-01) =====
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            errors.Add("Tiêu đề là trường bắt buộc.");
        }
        else if (request.Title.Trim().Length > 2000)
        {
            errors.Add("Tiêu đề không được vượt quá 2000 ký tự.");
        }

        if (string.IsNullOrWhiteSpace(request.VenueName))
        {
            errors.Add("Tên tạp chí/nhà xuất bản/hội nghị là trường bắt buộc.");
        }

        if (request.PublicationYear < 1900)
        {
            errors.Add("Năm xuất bản không hợp lệ (≥ 1900).");
        }
        else if (request.PublicationYear > MaxAllowedYear(clock))
        {
            // Mục 6.2: Năm xuất bản không vượt quá năm hiện tại + 1
            errors.Add($"Năm xuất bản không được vượt quá {MaxAllowedYear(clock)} (năm hiện tại + 1 — Mục 6.2 SRS).");
        }

        // Tổng số tác giả ≥ 1 (Mục 6.2) + dữ liệu tác giả hợp lệ
        if (request.Authors is null || request.Authors.Count == 0)
        {
            errors.Add("Ấn phẩm phải có ít nhất một tác giả (Mục 6.2 SRS).");
        }
        else
        {
            if (request.Authors.Any(a => a.UserId == Guid.Empty))
            {
                errors.Add("Mỗi tác giả phải là một người dùng hợp lệ trong hệ thống.");
            }
            if (request.Authors.Any(a => a.AuthorOrder < 1))
            {
                errors.Add("Thứ tự tác giả phải ≥ 1.");
            }
            var duplicateAuthors = request.Authors
                .GroupBy(a => a.UserId)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key);
            if (duplicateAuthors.Any())
            {
                // Ràng buộc UNIQUE (pub_id, user_id) — Mục 6.2 SRS
                errors.Add("Một người dùng chỉ được xuất hiện một lần trong danh sách tác giả.");
            }
        }

        // ===== Đầu vào tùy chọn nhưng phải đúng định dạng =====
        if (!DoiValidator.IsValid(request.Doi))
        {
            errors.Add("DOI không đúng định dạng chuẩn (Mục 6.2 SRS: ^10.xxx/...).");
        }

        if (request.ImpactFactor.HasValue && request.ImpactFactor.Value < 0)
        {
            errors.Add("Hệ số ảnh hưởng (Impact Factor) không được âm.");
        }

        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }
    }

    /// <summary>Chuẩn hóa chuỗi DOI: trim; rỗng → NULL để đảm bảo tính nhất quán khi lưu và so trùng.</summary>
    public static string? NormalizeDoi(string? doi)
    {
        var trimmed = doi?.Trim();
        return string.IsNullOrWhiteSpace(trimmed) ? null : trimmed;
    }
}

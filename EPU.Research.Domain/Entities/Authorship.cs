namespace EPU.Research.Domain.Entities;

/// <summary>
/// Bản ghi tác giả của một ấn phẩm — Mục 6.1 bảng authorship SRS.
/// Quan hệ nhiều-nhiều giữa Publication và User kèm dữ liệu đóng góp.
/// Ràng buộc: UNIQUE (PubId, UserId) — Mục 6.2 SRS.
/// </summary>
public class Authorship
{
    /// <summary>PK — định danh bản ghi (UUID).</summary>
    public Guid AuthorshipId { get; set; } = Guid.NewGuid();

    /// <summary>FK publications — ấn phẩm.</summary>
    public Guid PubId { get; set; }

    /// <summary>FK users — tác giả.</summary>
    public Guid UserId { get; set; }

    /// <summary>Thứ tự tác giả (≥ 1).</summary>
    public int AuthorOrder { get; set; }

    /// <summary>Là tác giả liên hệ (corresponding author).</summary>
    public bool IsCorresponding { get; set; }

    /// <summary>Vai trò theo CRediT (14 vai trò) — lưu CSDL dạng mảng JSON (map từ TEXT[] của SRS).</summary>
    public string[]? CreditRoles { get; set; }
}

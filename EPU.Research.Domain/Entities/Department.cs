namespace EPU.Research.Domain.Entities;

/// <summary>
/// Đơn vị công tác (khoa/bộ môn) — Mục 6.1 bảng departments SRS.
/// Cấu trúc cây: ParentId trỏ về đơn vị cha, Level 0=trường, 1=khoa, 2=bộ môn.
/// </summary>
public class Department
{
    /// <summary>PK — định danh đơn vị (UUID).</summary>
    public Guid DepartmentId { get; set; } = Guid.NewGuid();

    /// <summary>Tên đơn vị (NOT NULL).</summary>
    public string DepartmentName { get; set; } = string.Empty;

    /// <summary>Đơn vị cha (NULL nếu là gốc).</summary>
    public Guid? ParentId { get; set; }

    /// <summary>Cấp đơn vị: 0=trường, 1=khoa, 2=bộ môn.</summary>
    public int Level { get; set; }
}

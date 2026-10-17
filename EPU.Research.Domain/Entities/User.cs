using EPU.Research.Domain.Enums;

namespace EPU.Research.Domain.Entities;

/// <summary>
/// Người dùng hệ thống (giảng viên/sinh viên/quản trị...) — Mục 6.1 bảng users SRS.
/// Bổ sung 3 cột phục vụ nghiệp vụ bảo mật server-side theo policy.md Mục 9:
/// FailedLoginAttempts, LockedUntil (khoá 15 phút sau 5 lần sai — FR-USER-02),
/// ActivatedAt (trạng thái "Chờ xác nhận" sau đăng ký — FR-USER-01).
/// </summary>
public class User
{
    /// <summary>PK — định danh người dùng (UUID).</summary>
    public Guid UserId { get; set; } = Guid.NewGuid();

    /// <summary>Họ tên đầy đủ (NOT NULL).</summary>
    public string FullName { get; set; } = string.Empty;

    /// <summary>Email đăng nhập (UNIQUE, NOT NULL).</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Mật khẩu đã băm BCrypt cost 12 (Mục 4.2 &amp; 9 SRS) — không bao giờ trả ra ngoài tầng Application.</summary>
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>Vai trò RBAC (FR-USER-04).</summary>
    public UserRole Role { get; set; }

    /// <summary>Đơn vị công tác — FK departments.</summary>
    public Guid? DepartmentId { get; set; }

    /// <summary>Mã số CB/SV (MSCB/MSSV) — UNIQUE. Bất biến sau đăng ký trừ khi Admin sửa (FR-USER-03).</summary>
    public string? EmployeeId { get; set; }

    /// <summary>Học vị, chức danh.</summary>
    public string? AcademicTitle { get; set; }

    /// <summary>Danh sách lĩnh vực nghiên cứu — lưu CSDL dạng mảng JSON (map từ TEXT[] của SRS).</summary>
    public string[]? ResearchFields { get; set; }

    /// <summary>ORCID iD.</summary>
    public string? OrcidId { get; set; }

    /// <summary>Thời điểm tạo.</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Thời điểm cập nhật.</summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Trạng thái hoạt động. Đăng ký tự do tạo tài khoản is_active = false ("Chờ xác nhận" — FR-USER-01);
    /// Quản trị viên kích hoạt. Cột CSDL mặc định 1 để phục vụ seed tài khoản quản trị.
    /// </summary>
    public bool IsActive { get; set; } = false;

    /// <summary>Số lần đăng nhập sai liên tiếp (FR-USER-02 — lưu ở CSDL, không lưu client).</summary>
    public int FailedLoginAttempts { get; set; }

    /// <summary>Thời điểm mở khoá nếu đang bị khoá tạm thời (NULL = không bị khoá) — FR-USER-02.</summary>
    public DateTime? LockedUntil { get; set; }

    /// <summary>Thời điểm kích hoạt tài khoản (NULL = chưa kích hoạt) — FR-USER-01.</summary>
    public DateTime? ActivatedAt { get; set; }

    /// <summary>Không hiển thị mật khẩu băm khi log/debug.</summary>
    public override string ToString() => $"{FullName} <{Email}> ({Role})";
}

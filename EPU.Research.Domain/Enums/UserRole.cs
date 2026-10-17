namespace EPU.Research.Domain.Enums;

/// <summary>
/// Vai trò người dùng hệ thống (RBAC — FR-USER-04, Mục 2.3 &amp; Mục 6.1 bảng users SRS).
/// Giá trị lưu CSDL là chuỗi viết thường: 'admin','manager','lecturer','student'.
/// </summary>
public enum UserRole
{
    /// <summary>Quản trị viên — toàn quyền hệ thống.</summary>
    Admin = 0,

    /// <summary>Quản lý khoa học (phòng QLKH) — phê duyệt ấn phẩm, xem báo cáo.</summary>
    Manager = 1,

    /// <summary>Giảng viên — nhập ấn phẩm, xác nhận ấn phẩm của sinh viên.</summary>
    Lecturer = 2,

    /// <summary>Sinh viên — nhập ấn phẩm (cần xác nhận của giảng viên), xem xếp hạng.</summary>
    Student = 3
}

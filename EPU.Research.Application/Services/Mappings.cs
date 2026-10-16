using EPU.Research.Application.DTOs;
using EPU.Research.Domain.Entities;
using EPU.Research.Infrastructure.Repositories;

namespace EPU.Research.Application.Services;

/// <summary>
/// Bộ hàm ánh xạ Entity → DTO (policy.md Mục 2: entity KHÔNG binding thẳng ra UI — luôn qua DTO).
/// Tách riêng để tái sử dụng giữa các service (DRY) và dễ bảo trì khi schema thay đổi.
/// </summary>
public static class UserMapping
{
    /// <summary>Entity User → UserDto an toàn hiển thị (không có mật khẩu băm).</summary>
    public static UserDto ToDto(User user, string? departmentName = null) => new(
        UserId: user.UserId,
        FullName: user.FullName,
        Email: user.Email,
        Role: user.Role,
        DepartmentId: user.DepartmentId,
        DepartmentName: departmentName,
        EmployeeId: user.EmployeeId,
        AcademicTitle: user.AcademicTitle,
        ResearchFields: user.ResearchFields,
        OrcidId: user.OrcidId,
        IsActive: user.IsActive,
        CreatedAt: user.CreatedAt);
}

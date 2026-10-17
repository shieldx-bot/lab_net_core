using EPU.Research.Application;
using EPU.Research.Application.DTOs;
using EPU.Research.Application.Services;
using EPU.Research.Domain.Entities;
using EPU.Research.Domain.Enums;
using EPU.Research.Infrastructure;
using EPU.Research.Infrastructure.Persistence;
using EPU.Research.Infrastructure.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace EPU.Research.UI.WinForms.Data;

/// <summary>
/// Cầu nối UI → BLL cho phân hệ xác thực (FR-USER-01/02).
/// Tách interface để LoginForm không phụ thuộc việc CSDL có sẵn hay không:
///   - DatabaseAuthGateway: đi qua IAuthService / IUserService (BCrypt, khoá 5 lần/15 phút) — CSDL thật.
///   - DemoAuthGateway    : bộ nhớ demo khi không kết nối được SQL Server.
/// </summary>
public interface IAuthGateway
{
    /// <summary>true nếu đang làm việc với CSDL SQL Server thật.</summary>
    bool IsDbConnected { get; }

    string ConnectionLabel { get; }

    /// <summary>Đăng nhập FR-USER-02 — ném InvalidCredentialsException / AccountLockedException khi thất bại.</summary>
    Task<LoginResultDto> LoginAsync(string email, string password, CancellationToken ct = default);

    /// <summary>Đăng ký FR-USER-01 — trả về Guid người dùng mới (trạng thái "Chờ xác nhận").</summary>
    Task<Guid> RegisterAsync(UserRegisterRequest request, CancellationToken ct = default);

    /// <summary>Danh sách đơn vị (khoa level 1, bộ môn level 2) cho dropdown đăng ký.</summary>
    Task<IReadOnlyList<Department>> GetDepartmentsAsync(CancellationToken ct = default);
}

/// <summary>Gateway thật — mọi thao tác đi qua tầng Application (BLL) như kiến trúc 3 tầng quy định.</summary>
public sealed class DatabaseAuthGateway : IAuthGateway
{
    private readonly IAuthService _auth;
    private readonly IUserService _users;
    private readonly IDepartmentRepository _departments;

    public DatabaseAuthGateway(IServiceProvider provider)
    {
        _auth = provider.GetRequiredService<IAuthService>();
        _users = provider.GetRequiredService<IUserService>();
        _departments = provider.GetRequiredService<IDepartmentRepository>();
    }

    public bool IsDbConnected => true;
    public string ConnectionLabel => "CSDL: SQL Server — đã kết nối";

    public Task<LoginResultDto> LoginAsync(string email, string password, CancellationToken ct = default)
        => _auth.LoginAsync(new LoginRequest(email, password), ct);

    public Task<Guid> RegisterAsync(UserRegisterRequest request, CancellationToken ct = default)
        => _users.RegisterAsync(request, ct);

    public Task<IReadOnlyList<Department>> GetDepartmentsAsync(CancellationToken ct = default)
        => _departments.GetAllAsync(ct);
}

/// <summary>
/// Gateway demo (không CSDL): lưu tài khoản trong bộ nhớ, vẫn dùng BCryptPasswordHasher
/// của BLL để đi đúng luồng băm/so khớp. Tài khoản demo kích hoạt sẵn để thử nhanh.
/// </summary>
public sealed class DemoAuthGateway : IAuthGateway
{
    private readonly IPasswordHasher _hasher = new BCryptPasswordHasher();
    private readonly Dictionary<string, (User User, string Hash)> _users =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly List<Department> _departments = new();
    private int _failCount; // mô phỏng bộ đếm FR-USER-02

    public bool IsDbConnected => false;
    public string ConnectionLabel => "Chế độ DEMO — chưa kết nối SQL Server";

    public DemoAuthGateway()
    {
        // ----- Đơn vị demo (khớp thiết kế: 2 cấp khoa/bộ môn) -----
        var cntt = new Department { DepartmentName = "Khoa Công nghệ thông tin", Level = 1 };
        var httd = new Department { DepartmentName = "Khoa Hệ thống điện", Level = 1 };
        var tđh  = new Department { DepartmentName = "Khoa Tự động hóa", Level = 1 };
        _departments.Add(cntt); _departments.Add(httd); _departments.Add(tđh);
        _departments.Add(new Department { DepartmentName = "Bộ môn Khoa học máy tính", Level = 2, ParentId = cntt.DepartmentId });
        _departments.Add(new Department { DepartmentName = "Bộ môn Hệ thống thông tin", Level = 2, ParentId = cntt.DepartmentId });
        _departments.Add(new Department { DepartmentName = "Bộ môn Mạng & An toàn TT", Level = 2, ParentId = cntt.DepartmentId });
        _departments.Add(new Department { DepartmentName = "Bộ môn Công nghệ phần mềm", Level = 2, ParentId = cntt.DepartmentId });
        _departments.Add(new Department { DepartmentName = "Bộ môn Lưới điện thông minh", Level = 2, ParentId = httd.DepartmentId });
        _departments.Add(new Department { DepartmentName = "Bộ môn Điện tử công suất", Level = 2, ParentId = tđh.DepartmentId });

        // ----- Tài khoản demo (mật khẩu băm BCrypt như hệ thống thật) -----
        Seed("admin@epu.edu.vn", "Admin@2024", "Quản trị viên hệ thống", UserRole.Admin, null, "CB000000", "GS.TS");
        Seed("namnv@epu.edu.vn", "Epu@2024", "PGS.TS. Nguyễn Văn A", UserRole.Lecturer,
            cntt.DepartmentId, "CB201201", "PGS.TS");
    }

    private void Seed(string email, string password, string fullName, UserRole role,
        Guid? deptId, string employeeId, string title)
        => _users[email] = (new User
        {
            FullName = fullName, Email = email, Role = role,
            DepartmentId = deptId, EmployeeId = employeeId, AcademicTitle = title,
            IsActive = true, ActivatedAt = DateTime.UtcNow
        }, _hasher.Hash(password));

    public Task<LoginResultDto> LoginAsync(string email, string password, CancellationToken ct = default)
    {
        // Mô phỏng đúng cơ chế khoá 5 lần → 15 phút (FR-USER-02) cho trải nghiệm demo
        if (_failCount >= 5)
            throw new EPU.Research.Application.Exceptions.AccountLockedException(
                DateTime.UtcNow.AddMinutes(15)); // BLL tự sinh thông báo kèm giờ mở khoá (FR-USER-02)

        if (!_users.TryGetValue(email.Trim(), out var found) ||
            !_hasher.Verify(password, found.Hash))
        {
            _failCount++;
            throw new EPU.Research.Application.Exceptions.InvalidCredentialsException(
                "Email hoặc mật khẩu không đúng. Sai 5 lần liên tiếp tài khoản sẽ bị khoá 15 phút.");
        }

        _failCount = 0;
        return Task.FromResult(new LoginResultDto(
            Guid.NewGuid(), DateTime.UtcNow.AddHours(24),
            UserMapping.ToDto(found.User, DepartmentNameOf(found.User.DepartmentId))));
    }

    public Task<Guid> RegisterAsync(UserRegisterRequest request, CancellationToken ct = default)
    {
        if (_users.ContainsKey(request.Email.Trim()))
            throw new EPU.Research.Application.Exceptions.DuplicateUserException(
                $"Email {request.Email} đã tồn tại trong hệ thống (FR-USER-01).");

        // Demo: kích hoạt ngay để người dùng thử đăng nhập được ngay
        var user = new User
        {
            FullName = request.FullName, Email = request.Email.Trim(), PasswordHash = _hasher.Hash(request.Password),
            Role = request.Role, DepartmentId = request.DepartmentId, EmployeeId = request.EmployeeId,
            OrcidId = request.OrcidId, IsActive = true, ActivatedAt = DateTime.UtcNow
        };
        _users[user.Email] = (user, user.PasswordHash);
        return Task.FromResult(user.UserId);
    }

    public Task<IReadOnlyList<Department>> GetDepartmentsAsync(CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<Department>>(_departments.ToList());

    private string? DepartmentNameOf(Guid? id)
        => _departments.FirstOrDefault(d => d.DepartmentId == id)?.DepartmentName;
}

/// <summary>Phiên làm việc toàn cục (màn hình đăng nhập truyền sang HomeForm).</summary>
public static class AppSession
{
    public static UserDto? CurrentUser { get; set; }
    public static IAuthGateway? Gateway { get; set; }
}

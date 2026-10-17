namespace EPU.Research.Application.Services;

/// <summary>
/// Trừu tượng hóa băm mật khẩu — để dễ thay thế và unit test (Dependency Inversion — Câu 37).
/// Hiện thực chuẩn sản xuất dùng BCrypt cost 12 (Mục 4.2 &amp; 9 SRS, policy.md Mục 9).
/// </summary>
public interface IPasswordHasher
{
    /// <summary>Băm mật khẩu gốc (kèm salt tự sinh).</summary>
    string Hash(string password);

    /// <summary>Kiểm tra mật khẩu gốc khớp với chuỗi băm đã lưu.</summary>
    bool Verify(string password, string passwordHash);
}

/// <summary>BCrypt.Net-Next với cost factor = 12 đúng Mục 9 SRS.</summary>
public sealed class BCryptPasswordHasher : IPasswordHasher
{
    /// <summary>Cost factor cố định theo SRS — không cho phép giảm để giữ mức bảo mật.</summary>
    public const int CostFactor = 12;

    public string Hash(string password) =>
        BCrypt.Net.BCrypt.HashPassword(password, workFactor: CostFactor);

    public bool Verify(string password, string passwordHash) =>
        BCrypt.Net.BCrypt.Verify(password, passwordHash);
}

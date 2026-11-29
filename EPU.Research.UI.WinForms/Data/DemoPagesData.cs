using EPU.Research.Application.DTOs;
using EPU.Research.Domain.Enums;

namespace EPU.Research.UI.WinForms.Data;

/// <summary>
/// Dữ liệu mẫu cho các trang Xếp hạng, Báo cáo, Quản lý người dùng khi chạy chế độ Demo
/// (không có SQL Server → AppSession.Services == null). Có CSDL thì các trang gọi service thật.
/// </summary>
public static class DemoPagesData
{
    public static readonly string[] Departments =
    {
        "Khoa Công nghệ thông tin", "Khoa Hệ thống điện", "Khoa Tự động hóa", "Khoa Điện tử viễn thông"
    };

    // Họ tên, đơn vị, vai trò, 5 điểm thành phần (0–100): số lượng, chất lượng, trích dẫn, vai trò, gần đây
    private static readonly (string Name, int Dept, UserRole Role, decimal Qty, decimal Qual, decimal Cit, decimal RoleS, decimal Rec)[] People =
    {
        ("PGS.TS. Nguyễn Văn A",   0, UserRole.Lecturer, 92, 88, 95, 80, 85),
        ("TS. Trần Minh Chính",    1, UserRole.Lecturer, 85, 90, 78, 86, 90),
        ("PGS.TS. Lê Thị Hoa",     2, UserRole.Lecturer, 78, 94, 82, 75, 70),
        ("TS. Phạm Quốc Bảo",      0, UserRole.Lecturer, 70, 76, 88, 68, 92),
        ("ThS. Đỗ Thu Trang",      3, UserRole.Lecturer, 66, 72, 60, 90, 88),
        ("TS. Hoàng Đức Long",     1, UserRole.Lecturer, 72, 65, 70, 72, 60),
        ("ThS. Vũ Hải Nam",        2, UserRole.Lecturer, 55, 70, 52, 66, 80),
        ("Nguyễn Văn An (SV)",     0, UserRole.Student,  40, 62, 30, 85, 95),
        ("Bùi Thị Lan (SV)",       3, UserRole.Student,  35, 58, 22, 70, 98),
        ("Trịnh Công Sơn (SV)",    1, UserRole.Student,  30, 50, 18, 60, 90),
        ("PGS.TS. Bùi Quang Huy",  1, UserRole.Lecturer, 88, 91, 90, 78, 74),
        ("TS. Ngô Thanh Tùng",     0, UserRole.Lecturer, 74, 80, 66, 70, 86),
        ("ThS. Lý Mai Phương",     3, UserRole.Lecturer, 60, 68, 48, 82, 84),
        ("TS. Đặng Văn Khánh",     2, UserRole.Lecturer, 69, 74, 72, 64, 66),
        ("TS. Phan Thị Hạnh",      0, UserRole.Lecturer, 76, 83, 79, 71, 77),
        ("ThS. Cao Minh Đức",      1, UserRole.Lecturer, 52, 60, 44, 74, 82),
        ("TS. Lương Quốc Việt",    3, UserRole.Lecturer, 64, 71, 58, 69, 72),
        ("ThS. Tạ Ngọc Ánh",       2, UserRole.Lecturer, 48, 63, 41, 77, 90),
        ("PGS.TS. Dương Hữu Tài",  0, UserRole.Lecturer, 90, 86, 92, 73, 68),
        ("TS. Mai Anh Tuấn",       1, UserRole.Lecturer, 71, 78, 74, 67, 80),
        ("ThS. Hồ Thanh Thảo",     3, UserRole.Lecturer, 45, 57, 36, 79, 88),
        ("TS. Kiều Văn Hùng",      2, UserRole.Lecturer, 67, 69, 63, 65, 62),
        ("Lê Quang Vinh (SV)",     0, UserRole.Student,  28, 48, 15, 72, 96),
        ("Phạm Thu Hà (SV)",       2, UserRole.Student,  33, 55, 20, 68, 94),
        ("Võ Đình Khoa (SV)",      1, UserRole.Student,  26, 46, 12, 62, 92),
        ("Đinh Thị Mai (SV)",      3, UserRole.Student,  31, 52, 19, 66, 97)
    };

    private static readonly Guid[] Ids = People.Select((_, i) => new Guid(i + 1, 0, 0, new byte[8])).ToArray();

    /// <summary>Bảng xếp hạng mẫu (tổng điểm theo trọng số đều 20%; trang Xếp hạng tự tính lại theo thanh trượt).</summary>
    public static IReadOnlyList<RankingRowDto> Ranking() =>
        People.Select((p, i) => new RankingRowDto(0, Ids[i], p.Name, Departments[p.Dept], p.Role,
                (p.Qty + p.Qual + p.Cit + p.RoleS + p.Rec) / 5m, p.Qty, p.Qual, p.Cit, p.RoleS, p.Rec, DateTime.Now))
            .OrderByDescending(r => r.TotalScore)
            .Select((r, i) => r with { Rank = i + 1 })
            .ToList();

    /// <summary>Chi tiết điểm mẫu: vài ấn phẩm đóng góp sinh ra cố định theo người.</summary>
    public static ScoreDetailDto Detail(RankingRowDto r)
    {
        var seed = Math.Abs(r.UserId.GetHashCode());
        var titles = new[]
        {
            "Tối ưu vận hành lưới điện thông minh bằng học tăng cường",
            "Dự báo phụ tải ngắn hạn với mạng LSTM",
            "Phát hiện bất thường trong dữ liệu SCADA",
            "Điều khiển bộ nghịch lưu nối lưới cho điện mặt trời"
        };
        var list = Enumerable.Range(0, 2 + seed % 3).Select(k => new PublicationContributionDto(
            Guid.NewGuid(), titles[(seed + k) % titles.Length], 2026 - (seed + k) % 5,
            (VenueQuartile)((seed + k) % 4), 5 + (seed * (k + 3)) % 60, 1 + k % 3, k == 0,
            100 - 20 * ((seed + k) % 4), k == 0 ? 110 : 70, 100 - 20 * ((seed + k) % 5))).ToList();
        return new ScoreDetailDto(r.UserId, r.FullName, r.CalculatedAt, r.TotalScore, r.ScoreQuantity,
            r.ScoreQuality, r.ScoreCitation, r.ScoreRole, r.ScoreRecency, list.Count, list);
    }

    public static ReportOverviewDto Overview() => new(
        2310, 612,
        new[] { 2018, 2019, 2020, 2021, 2022, 2023, 2024, 2025, 2026 }.Select((y, i) => new CountByYearDto(y, new[] { 142, 171, 198, 236, 274, 312, 365, 412, 200 }[i])).ToList(),
        new List<CountByTypeDto>
        {
            new("Bài báo tạp chí", 986), new("Bài báo hội nghị", 804), new("Sách / Chương sách", 152),
            new("Báo cáo kỹ thuật", 238), new("Luận văn", 130)
        },
        Departments.Select((d, i) => new CountByDepartmentDto(null, d, new[] { 812, 694, 521, 283 }[i])).ToList(),
        Ranking().Take(10).Select((r, i) => new TopAuthorDto(r.UserId, r.FullName, r.DepartmentName, 58 - i * 4, 820 - i * 70)).ToList());

    /// <summary>Danh sách người dùng mẫu (có thể bật/tắt kích hoạt trong phiên demo).</summary>
    public static List<UserDto> Users { get; } = BuildUsers();

    private static List<UserDto> BuildUsers()
    {
        var list = new List<UserDto>
        {
            new(Guid.NewGuid(), "Quản trị viên hệ thống", "admin@epu.edu.vn", UserRole.Admin, null, null, "CB000000", "GS.TS", null, null, true, DateTime.Now.AddYears(-2)),
            new(Guid.NewGuid(), "Phòng Quản lý Khoa học", "qlkh@epu.edu.vn", UserRole.Manager, null, null, "CB000101", "TS", null, null, true, DateTime.Now.AddYears(-1))
        };
        list.AddRange(People.Select((p, i) => new UserDto(Ids[i], p.Name,
            $"user{i + 1}@epu.edu.vn", p.Role, null, Departments[p.Dept],
            p.Role == UserRole.Student ? $"SV{2100 + i}" : $"CB{2012 + i:000000}", null, null, null,
            i % 4 != 3, DateTime.Now.AddDays(-30 * i))));
        return list;
    }

    public static string RoleName(UserRole r) => r switch
    {
        UserRole.Admin => "Quản trị",
        UserRole.Manager => "Quản lý KH",
        UserRole.Lecturer => "Giảng viên",
        _ => "Sinh viên"
    };
}

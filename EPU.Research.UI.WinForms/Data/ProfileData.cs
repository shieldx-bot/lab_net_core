using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using EPU.Research.UI.WinForms.Theme;

namespace EPU.Research.UI.WinForms.Data;

// ============================================================================
//  MÔ HÌNH DỮ LIỆU — Màn hình 7 (screen_07_researcher_profile +
//  screen_07_profile_edit_modal). Hồ sơ nhà khoa học & năng lực học thuật
//  theo FR-USER-03 (lý lịch) và FR-STUD-01 (chỉ tiêu hướng dẫn SV).
//  Dữ liệu demo nhất quán với RankingData (hạng 1, 94.85 điểm, CB201201).
// ============================================================================

/// <summary>Thông tin xếp hạng &amp; chỉ tiêu hướng dẫn trên card phải hero.</summary>
public class ProfileRankInfo
{
    public int Rank = 1;
    public string TopText = "(Top 0.5%)";
    public string Cycle = "Chu kỳ MCDA 2025 - 2026";
    public double CycleScore = 94.85;
    public bool QuotaOpen = true;
    public string QuotaYear = "Năm học 2025-2026";
    public string QuotaDetail = "2 Đồ án Tốt nghiệp (Chuyên ngành Hệ thống điện / Năng lượng mới) & 1 Nhóm Sinh viên NCKH cấp Bộ.";
    public string QuotaDeadline = "30/09/2026";
}

/// <summary>Hồ sơ nhà khoa học hiển thị ở hero + modal chỉnh sửa.</summary>
public class ProfileResearcher
{
    public string FullName = "PGS.TS. NGUYỄN VĂN A";
    public string AcademicTitle = "Phó Giáo sư, Tiến sĩ (PGS.TS)";
    public string RoleBadge = "Giảng viên Cao cấp";
    public string RoleTitle = "Trưởng nhóm Nghiên cứu Lưới điện thông minh & Năng lượng mới";
    public string Department = "Khoa Hệ thống Điện & Ô tô điện";
    public string School = "Trường Đại học Điện Lực (EPU)";
    public string EmployeeCode = "CB201201";
    public string ModalCode = "EPU-10492";
    public string Email = "anv@epu.edu.vn";
    public string Phone = "(+84) 912 345 678";
    public string Orcid = "0000-0001-8842-109X";
    public string ScopusId = "57201849102";
    public string ScholarId = "profile/anv_epu";
    public string WosId = "AAH-4412-2021";
    public string LabTitle = "Giảng viên cao cấp - Trường Lab Lưới điện BES";
    public string UnitLine = "Khoa Hệ thống Điện & Ô tô điện - Bộ môn Lưới điện thông minh";
    public List<string> Keywords = new() { "Lưới điện thông minh (Smart Grid)", "Năng lượng tái tạo & Microgrid", "Deep Learning trong Chẩn đoán Sự cố", "Hệ thống lưu trữ pin BESS" };
    public bool PhoneInternalOnly = true;
    public ProfileRankInfo Rank = new();

    public ProfileEditModel ToEditModel() => new()
    {
        FullName = FullName,
        AcademicTitle = AcademicTitle,
        LabTitle = LabTitle,
        UnitLine = UnitLine,
        Orcid = Orcid,
        ScopusId = ScopusId,
        ScholarUrl = $"https://scholar.google.com/citations?user=anv_epu",
        WosId = WosId,
        Email = Email,
        Phone = "0912 345 678",
        PhoneInternalOnly = PhoneInternalOnly,
        Keywords = new List<string>(Keywords),
        QuotaThesisMax = 5, QuotaThesisTaken = 2,
        QuotaProjectMax = 4, QuotaProjectTaken = 1,
        AcceptingStudents = Rank.QuotaOpen,
        Requirements = "Ưu tiên sinh viên có điểm tích lũy CPA >= 2.8, đã hoàn thành môn Hệ thống Điện 1 & 2, hoặc có kinh nghiệm lập trình Python/MATLAB Simulink."
    };

    /// <summary>Áp dụng kết quả chỉnh sửa từ modal (FR-USER-03: cập nhật hồ sơ).</summary>
    public void ApplyEdits(ProfileEditModel m)
    {
        AcademicTitle = m.AcademicTitle;
        LabTitle = m.LabTitle;
        UnitLine = m.UnitLine;
        Orcid = m.Orcid;
        ScopusId = m.ScopusId;
        WosId = m.WosId;
        Phone = m.Phone;
        PhoneInternalOnly = m.PhoneInternalOnly;
        Keywords = new List<string>(m.Keywords);
        Rank.QuotaOpen = m.AcceptingStudents;
        Rank.QuotaDetail = $"{m.QuotaThesisMax - m.QuotaThesisTaken} Đồ án Tốt nghiệp (Chuyên ngành Hệ thống điện / Năng lượng mới) & {m.QuotaProjectMax - m.QuotaProjectTaken} Nhóm Sinh viên NCKH cấp Bộ.";
    }
}

/// <summary>Mô hình form chỉnh sửa lý lịch (screen_07_profile_edit_modal).</summary>
public class ProfileEditModel
{
    public string FullName = "";
    public string AcademicTitle = "Phó Giáo sư, Tiến sĩ (PGS.TS)";
    public string LabTitle = "";
    public string UnitLine = "";
    public string Orcid = "";
    public string ScopusId = "";
    public string ScholarUrl = "";
    public string WosId = "";
    public string Email = "";
    public string Phone = "";
    public bool PhoneInternalOnly = true;
    public List<string> Keywords = new();
    public int QuotaThesisMax = 5, QuotaThesisTaken = 2;
    public int QuotaProjectMax = 4, QuotaProjectTaken = 1;
    public bool AcceptingStudents = true;
    public string Requirements = "";
}

/// <summary>Điểm dữ liệu biểu đồ Xu hướng Công bố &amp; Trích dẫn (2020-2026).</summary>
public readonly record struct TrendPoint(int Year, int Q12Pubs, int OtherPubs, int Citations);

/// <summary>Một tiêu chí chấm điểm MCDA trên card Cơ Cấu Điểm.</summary>
public record McdaCriterion(string Label, double Score, double Max, string Note, string BarColor)
{
    public static McdaCriterion Make(string label, double score, double max, string note, string hex)
        => new(label, score, max, note, hex);
}

/// <summary>Trạng thái thẩm định của ấn phẩm trong danh sách hồ sơ.</summary>
public enum PubVerifyKind { Approved, Pending }

/// <summary>Một ấn phẩm/đề tài trong khối danh sách của hồ sơ.</summary>
public class ProfilePublication
{
    public string QuartileBadge = "";          // "Scopus Q1 (Top 5%)"
    public Color QuartileColor = EpuTheme.BadgeQ1;
    public string VenueChip = "";              // "IEEE Transactions"
    public PubVerifyKind Verify = PubVerifyKind.Approved;
    public string VerifyText = "";             // "Đã duyệt công nhận"
    public string Title = "";
    public string AuthorsMain = "";            // phần in đậm
    public string AuthorsRest = "";            // phần thường
    public string VenueLine = "";              // tạp chí + số trang + năm
    public string IdLabel = "DOI:";
    public string IdValue = "";
    public (string label, string value)[] Metrics = Array.Empty<(string, string)>();
    public int Citations = 0;
    public string QdText = "";                 // "QĐ công nhận số: 342/QĐ-ĐHL-QLKH (Ngày 18/02/2025)"
    public string PendingNote = "";            // ghi chú chờ thẩm định (chỉ Pending)
    public string PointsLabel = "Điểm MCDA";   // hoặc "Điểm dự tính"
    public string PointsValue = "0.00 pt";     // "18.40 pt" / "~ 18.00 pt"
    public string HoursLabel = "Giờ NCKH";
    public string HoursValue = "250 h";
    public Color Accent = EpuTheme.Success;

    public static ProfilePublication Approved(string badge, Color badgeColor, string venue,
        string title, string main, string rest, string venueLine, string idLabel, string idValue,
        (string, string)[] metrics, int cites, string qd, string pts, string hours)
        => new()
        {
            QuartileBadge = badge, QuartileColor = badgeColor, VenueChip = venue,
            Verify = PubVerifyKind.Approved, VerifyText = "Đã duyệt công nhận",
            Title = title, AuthorsMain = main, AuthorsRest = rest, VenueLine = venueLine,
            IdLabel = idLabel, IdValue = idValue, Metrics = metrics, Citations = cites,
            QdText = qd, PointsValue = pts, HoursValue = hours, Accent = EpuTheme.Success
        };

    public static ProfilePublication Pending(string badge, Color badgeColor, string venue,
        string title, string main, string rest, string venueLine, string idLabel, string idValue,
        (string, string)[] metrics, string note, string pts)
        => new()
        {
            QuartileBadge = badge, QuartileColor = badgeColor, VenueChip = venue,
            Verify = PubVerifyKind.Pending, VerifyText = "Đang thẩm định Cấp 2 (Phòng Quản lý NCKH)",
            Title = title, AuthorsMain = main, AuthorsRest = rest, VenueLine = venueLine,
            IdLabel = idLabel, IdValue = idValue, Metrics = metrics,
            PendingNote = note, PointsLabel = "Điểm dự tính", PointsValue = pts,
            HoursLabel = "Đề xuất giờ", HoursValue = "250 h", Accent = EpuTheme.Warning
        };
}

/// <summary>Thành viên nhóm nghiên cứu Lab.</summary>
public record TeamMember(string Initials, Color Tone, string Name, string Desc, string Role);

/// <summary>Đề tài / dự án đang chủ trì.</summary>
public record ProjectItem(string Level, string Period, string Title, string Funding, int Progress);

/// <summary>Sở hữu trí tuệ &amp; giải thưởng.</summary>
public record IpAwardItem(bool IsPatent, string Head, string Title, string Sub);

/// <summary>Tab lọc danh sách ấn phẩm.</summary>
public record ProfilePubTab(string Label, int Count);

/// <summary>
/// Kho dữ liệu demo Màn hình 7. Lưu static để modal chỉnh sửa ghi lại được
/// và hồ sơ phản ánh thay đổi ngay khi mở lại (mô phỏng lưu CSDL).
/// </summary>
public static class DemoProfileData
{
    public static ProfileResearcher Researcher { get; private set; } = BuildResearcher();

    public static ProfileEditModel EditModel => Researcher.ToEditModel();

    /// <summary>Lưu thay đổi từ modal — cập nhật store + trả về hồ sơ mới đọc.</summary>
    public static ProfileResearcher ApplyEdits(ProfileEditModel m)
    {
        Researcher.ApplyEdits(m);
        return Researcher;
    }

    public static readonly ProfilePubTab[] Tabs =
    {
        new("Tất cả ấn phẩm", 24),
        new("Scopus Q1 / Q2", 14),
        new("Đã phê duyệt", 21),
        new("Chờ phê duyệt", 2),
        new("Đề tài & Sáng chế", 3)
    };

    public static readonly string[] YearOptions = { "Năm: Tất cả (2020-2026)", "Năm: 2026", "Năm: 2025", "Năm: 2024" };
    public static readonly string[] GradeOptions = { "Hạng: Q1, Q2, Q3, Q4", "Hạng: Chỉ Q1", "Hạng: Chỉ Q2" };

    public static readonly (string label, int value)[] TrendAxes = { ("150", 150), ("100", 100), ("50", 50), ("0", 0) };
    public static readonly string[] PubAxis = { "8", "5", "2", "0" };
    public static readonly string TrendFooter = "18 Tạp chí  •  3 Hội thảo IEEE  •  2 Đề tài Bộ  •  1 Bằng sáng chế";
    public const string ChartSubtitle = "Phát triển sản lượng bài báo Scopus và số lượng trích dẫn hàng năm của tác giả.";
    public const string ChartFlag = "Tăng tốc Q1 vượt bậc";

    public static readonly McdaCriterion[] Criteria =
    {
        McdaCriterion.Make("Số lượng bài báo & Công trình (S_quant)", 19.5, 20.0, "(Vượt trội)", "#821A1A"),
        McdaCriterion.Make("Chất lượng Scopus Q1/Q2 & Impact Factor (S_qual)", 34.2, 35.0, "(Xuất sắc)", "#B52426"),
        McdaCriterion.Make("Trọng số Trích dẫn Khoa học (S_cit)", 14.5, 15.0, "", "#1E4E8C"),
        McdaCriterion.Make("Vai trò Tác giả chính / Corresponding (S_role)", 18.2, 20.0, "(78% tác giả chính)", "#0E7490"),
        McdaCriterion.Make("Chỉ số Tính mới & Cập nhật 3 năm (S_rec)", 9.8, 10.0, "", "#1C6944")
    };
    public const double McdaTotal = 94.85;
    public const string McdaRemark = "\"Năng lực nghiên cứu xuất sắc toàn diện, đóng góp cốt lõi cho chỉ số Scopus Q1 và uy tín học thuật quốc tế của Nhà trường. Đạt tỷ lệ chuyển đổi bài báo thành dự án ứng dụng công nghiệp cao.\"";
    public const string McdaCompare = "So sánh năng lực thực tế với Ngưỡng bình quân Khoa Hệ thống Điện.";

    public static readonly string[] ScopusTopicHints = { "Optimal Dispatch", "State Estimation", "Battery Thermal Runaway", "V2G Systems" };
    public const string QuotaRequirementTitle = "Yêu cầu & Tiêu chuẩn xét duyệt sinh viên vào Lab / Đồ án";
    public const string QuotaRequirementNote = "Hiển thị công khai tại Cổng SV Đăng ký";

    public static List<TrendPoint> BuildTrend() => new()
    {
        new TrendPoint(2020, 1, 2, 12),
        new TrendPoint(2021, 2, 2, 24),
        new TrendPoint(2022, 2, 3, 45),
        new TrendPoint(2023, 3, 2, 78),
        new TrendPoint(2024, 3, 1, 126),
        new TrendPoint(2025, 2, 1, 187),
        new TrendPoint(2026, 1, 1, 14)
    };

    public static List<ProfilePublication> BuildPublications() => new()
    {
        ProfilePublication.Approved("Scopus Q1 (Top 5%)", EpuTheme.BadgeQ1, "IEEE Transactions",
            "Deep Learning Framework for Power Grid Fault Diagnosis and Autonomous Self-Healing Control",
            "PGS.TS. Nguyễn Văn A", " (Tác giả chính & Liên hệ), Trần Văn B (NCS. EPU).",
            "IEEE Transactions on Power Delivery, Vol. 40, Issue 2, pp. 1102-1115 (2025).",
            "DOI:", "10.1109/TPWRD.2025.109283",
            new[] { ("IF:", "4.8"), ("SJR:", "1.62") }, 28,
            "QĐ công nhận số: 342/QĐ-ĐHL-QLKH (Ngày 18/02/2025)", "18.40 pt", "250 h"),

        ProfilePublication.Approved("Scopus Q1 (Top 2%)", EpuTheme.BadgeQ1, "Applied Energy (Elsevier)",
            "Physics-Informed Neural Networks for Real-Time State Estimation in Power Distribution Systems with High PV Penetration",
            "Trần Minh Tuấn, PGS.TS. Nguyễn Văn A", " (Đồng tác giả chính), Kenji Sato (Tokyo Institute of Technology).",
            "Applied Energy, Vol. 358, 122819 (2025).",
            "DOI:", "10.1016/j.apenergy.2024.122819",
            new[] { ("IF:", "11.2"), ("H-index Journal:", "264") }, 19,
            "QĐ công nhận số: 112/QĐ-ĐHL-QLKH (Ngày 10/01/2025)", "19.50 pt", "250 h"),

        ProfilePublication.Pending("Scopus Q1 (Dự kiến)", EpuTheme.BadgeQ1, "Journal of Energy Storage",
            "Advanced Battery Thermal Management System for Fast-Charging Electric Vehicles",
            "PGS.TS. Nguyễn Văn A", " (Chính), TS. Phạm Minh E, GS. Vũ Đình F.",
            "Journal of Energy Storage (Elsevier, Online Ahead of Print 2026).",
            "DOI:", "10.1016/j.est.2026.114502",
            new[] { ("IF:", "9.4") },
            "Hồ sơ đã qua thẩm định Khoa (12/03/2026) - Đang chờ Hội đồng Trường họp chuẩn chi.", "~ 18.00 pt"),

        ProfilePublication.Approved("Scopus Q2", EpuTheme.BadgeQ2, "Tạp chí KH&CN Năng lượng EPU",
            "Nghiên cứu tối ưu hóa điều độ nguồn năng lượng tái tạo phân tán trong lưới điện Microgrid tích hợp hệ thống pin lưu trữ BESS",
            "PGS.TS. Nguyễn Văn A", ", ThS. Hoàng Văn C (EPU).",
            "Tạp chí Khoa học & Công nghệ Năng lượng (Trường ĐH Điện Lực), Số 31(2), tr. 45-56 (2024).",
            "ISSN:", "1859-4565",
            Array.Empty<(string, string)>(), 9,
            "QĐ công nhận số: 512/QĐ-ĐHL-QLKH (Ngày 24/11/2024)", "14.50 pt", "180 h")
    };

    public static readonly string PagingText = "Hiển thị 1 – 4 trên tổng số 24 công trình nghiên cứu";
    public static readonly int[] Pages = { 1, 2, 3, 6 };

    public static readonly TeamMember[] Team =
    {
        new("TB", EpuTheme.Info,      "ThS. Trần Văn B",  "NCS Lưới điện vi mô • 4 Công bố đồng tác giả", "NCS"),
        new("HC", EpuTheme.Secondary, "ThS. Hoàng Văn C", "Giảng viên EPU • 6 Công bố đồng tác giả",      "GV Khoa"),
        new("LT", EpuTheme.Teal,      "Lê Thuỳ Dung",     "Học viên Cao học K26 • 2 Đề tài SV",           "Học viên")
    };
    public const string TeamFooter = "Xem tất cả cộng sự và mạng lưới hợp tác (18 người)";

    public static readonly ProjectItem[] Projects =
    {
        new("Cấp Bộ Công Thương", "2024 - 2026",
            "Nghiên cứu làm chủ công nghệ điều khiển phối hợp nguồn phân tán và lưu trữ năng lượng pin trong lưới điện phân phối",
            "Kinh phí: 1.85 Tỷ VNĐ", 75),
        new("Cấp Trọng điểm EPU", "2025 - 2026",
            "Xây dựng thuật toán AI nhận dạng suy hao pin xe điện theo thời gian thực tại các trạm sạc nhanh",
            "Kinh phí: 350 Triệu VNĐ", 40)
    };
    public const string ProjectFooter = "Quản lý chi tiết danh mục đề tài";

    public static readonly IpAwardItem[] IpAwards =
    {
        new(true,  "BẰNG ĐỘC QUYỀN SÁNG CHẾ SỐ: 29811/SHTT",
                   "Hệ thống lọc tích cực và bù công suất phản kháng thích nghi cho lưới điện công nghiệp",
                   "Cục Bản quyền Sở hữu Trí tuệ cấp năm 2024"),
        new(false, "GIẢI THƯỞNG KHOA HỌC EPU 2025",
                   "Giải Nhất Nhà khoa học có công bố Scopus Q1 xuất sắc nhất năm 2025",
                   "Hội đồng Khoa học & Đào tạo EPU trao tặng")
    };
    public const string IpFooter = "Xem toàn bộ hồ sơ sở hữu trí tuệ";

    private static ProfileResearcher BuildResearcher() => new();
}

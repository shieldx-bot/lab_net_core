using EPU.Research.UI.WinForms.Theme;

namespace EPU.Research.UI.WinForms.Data;

/// <summary>Loại dòng chú thích dưới số liệu của StatCard.</summary>
public enum StatFooterKind { Delta, Quartiles, Indexes, Groups }

/// <summary>Một thẻ chỉ số (stat card) hàng ngang dưới hero.</summary>
public class StatItem
{
    public string Title = "";
    public string Value = "";
    public IconId Icon = IconId.Book;
    public Color IconColor = EpuTheme.Info;
    public Color IconTint = EpuTheme.InfoTint;
    public StatFooterKind Footer = StatFooterKind.Delta;
    public string DeltaText = "";          // "+14.2% so với năm trước"
    public bool DeltaGood = true;
    public (string label, int count)[] Quartiles = Array.Empty<(string, int)>(); // Q1..Q4
    public (string label, string value)[] Indexes = Array.Empty<(string, string)>(); // H-index, i10
    public string SuffixHtml = "";         // phần in đậm nhấn mạnh của dòng Groups
}

/// <summary>Một ấn phẩm trong danh sách "Ấn phẩm Mới Công bố Gần nhất".</summary>
public class PublicationItem
{
    public string Badge = "";              // "Q1 · Scopus"
    public Color BadgeColor = EpuTheme.BadgeQ1;
    public string Category = "";           // "Hệ thống Điện & Tự động hóa"
    public string YearLabel = "";          // "Năm xuất bản: 2025" / "Kỳ yếu 2024"
    public string FlagText = "";           // "Điểm IF: 4.8"
    public IconId FlagIcon = IconId.Bolt;
    public Color FlagColor = EpuTheme.Success;
    public Color FlagTint = EpuTheme.SuccessTint;
    public Color Accent = EpuTheme.Success; // thanh màu mép trái thẻ
    public string Title = "";
    public string AuthorMain = "";         // tác giả chính (in đậm)
    public string AuthorCo = "";           // đồng tác giả
    public string Venue = "";              // tạp chí / hội nghị
    public string IdLabel = "DOI:";        // DOI: hoặc ISSN:
    public string IdValue = "";
    public int Citations = 0;              // số trích dẫn
}

/// <summary>Một dòng trong Bảng Vinh Danh NCKH (MCDA).</summary>
public class RankedPerson
{
    public int Rank;
    public string Name = "";
    public string Unit = "";
    public int Papers;
    public double Score;
}

/// <summary>Một tile liên kết CSDL học thuật mở (Crossref, OpenAlex...).</summary>
public class DataLink
{
    public string Monogram = "";   // 1-2 chữ viết tắt trong ô vuông màu
    public Color Accent = EpuTheme.Info;
    public string Name = "";
    public string Subtitle = "";
}

/// <summary>Một thông báo quản lý NCKH.</summary>
public class NoticeItem
{
    public IconId Icon = IconId.Clock;
    public Color IconColor = EpuTheme.Error;
    public Color IconTint = EpuTheme.ErrorCont;
    public string Title = "";
    public string Body = "";
    public string Tag = "";
    public Color TagBack = EpuTheme.ErrorCont;
    public Color TagFore = EpuTheme.OnErrorCont;
}

/// <summary>
/// Dữ liệu demo của Trang chủ — số liệu khớp nguyên bản thiết kế Stitch.
/// KHI CÓ SQL SERVER: thay bằng HomeDataService gọi BLL
/// (IPublicationService đếm ấn phẩm FR-PUB-01, RankingService FR-RANK-01,
///  ReportService H-index FR-REPORT-01, AuthService lấy hồ sơ người dùng FR-USER-03).
/// </summary>
public static class DemoHomeData
{
    public const string UserName  = "PGS.TS. Nguyễn Văn A";
    public const string UserUnit  = "Khoa Công nghệ Thông tin";
    public const string HeroTitle = "Cổng Thông tin Tra cứu Khoa học & Công nghệ";
    public const string HeroSub   = "Tra cứu hơn 1.800+ công trình nghiên cứu, bài báo Scopus/ISI, đề tài trọng điểm và kết nối trực tiếp với hội đồng cố vấn, giảng viên nghiên cứu.";
    public const string HeroBadge = "CƠ SỞ DỮ LIỆU KHOA HỌC MỞ – ĐẠI HỌC ĐIỆN LỰC";
    public static readonly string[] HeroTags = { "Smart Grid", "Deep Learning", "Năng lượng tái tạo", "Xe điện EV", "Microgrid Storage" };

    public static StatItem[] Stats =
    {
        new()
        {
            Title = "Tổng số công bố toàn trường", Value = "1,842",
            Icon = IconId.Book, IconColor = EpuTheme.Info, IconTint = EpuTheme.InfoTint,
            Footer = StatFooterKind.Delta, DeltaText = "+14.2% so với năm trước", DeltaGood = true
        },
        new()
        {
            Title = "Công bố ISI/Scopus Đỉnh cao", Value = "435",
            Icon = IconId.Trophy, IconColor = EpuTheme.Warning, IconTint = EpuTheme.WarningTint,
            Footer = StatFooterKind.Quartiles,
            Quartiles = new[] { ("Q1", 182), ("Q2", 154), ("Q3", 68), ("Q4", 31) }
        },
        new()
        {
            Title = "Tổng lượt trích dẫn tích lũy", Value = "12,890",
            Icon = IconId.Quote, IconColor = EpuTheme.Secondary, IconTint = EpuTheme.ErrorCont,
            Footer = StatFooterKind.Indexes,
            Indexes = new[] { ("H-index TB:", "16.4"), ("i10-index:", "42") }
        },
        new()
        {
            Title = "Cán bộ & Nhà khoa học NCKH", Value = "380",
            Icon = IconId.Group, IconColor = EpuTheme.Teal, IconTint = EpuTheme.TealTint,
            Footer = StatFooterKind.Groups, DeltaText = "Gồm 62 nhóm NC mạnh & Phòng Lab"
        }
    };

    public static PublicationItem[] Publications =
    {
        new()
        {
            Badge = "Q1 · Scopus", BadgeColor = EpuTheme.BadgeQ1,
            Category = "Hệ thống Điện & Tự động hóa", YearLabel = "Năm xuất bản: 2025",
            FlagText = "Điểm IF: 4.8", FlagIcon = IconId.Bolt, FlagColor = EpuTheme.Success, FlagTint = EpuTheme.SuccessTint,
            Accent = EpuTheme.Success,
            Title = "Deep Learning Framework for Power Grid Fault Diagnosis and Self-Healing Control",
            AuthorMain = "PGS.TS. Nguyễn Văn A (Chính)", AuthorCo = "ThS. Trần Văn B",
            Venue = "IEEE Transactions on Power Delivery", IdLabel = "DOI:", IdValue = "10.1109/TPWRD.2025.109283",
            Citations = 28
        },
        new()
        {
            Badge = "Q2 · Scopus", BadgeColor = EpuTheme.BadgeQ2,
            Category = "Năng lượng tái tạo", YearLabel = "Năm xuất bản: 2024",
            FlagText = "Đề tài Trọng điểm", FlagIcon = IconId.Shield, FlagColor = EpuTheme.Info, FlagTint = EpuTheme.InfoTint,
            Accent = EpuTheme.Info,
            Title = "Nghiên cứu tối ưu hóa điều độ nguồn năng lượng tái tạo phân tán trong lưới điện microgrid EPU",
            AuthorMain = "TS. Lê Thị C", AuthorCo = "PGS.TS. Hoàng Văn D*",
            Venue = "EPU Journal of Energy Science", IdLabel = "DOI:", IdValue = "10.5678/epu.jet.2024.019",
            Citations = 8
        },
        new()
        {
            Badge = "Q1 · Top 5% ISI", BadgeColor = EpuTheme.BadgeQ1,
            Category = "Cơ khí & Ô tô Điện", YearLabel = "Năm xuất bản: 2025",
            FlagText = "IF: 11.2 (Elsevier)", FlagIcon = IconId.Fire, FlagColor = EpuTheme.Secondary, FlagTint = EpuTheme.ErrorCont,
            Accent = EpuTheme.Secondary,
            Title = "Advanced Battery Thermal Management System for Fast-Charging Electric Vehicles",
            AuthorMain = "TS. Phạm Minh E", AuthorCo = "SV. Đinh Thị F",
            Venue = "Applied Energy (Elsevier)", IdLabel = "DOI:", IdValue = "10.1016/j.apenergy.2024.122819",
            Citations = 15
        },
        new()
        {
            Badge = "Q2 · IEEE ICEMS", BadgeColor = EpuTheme.BadgeQ3,
            Category = "IoT & Điện công suất", YearLabel = "Kỳ yếu 2024",
            FlagText = "NCKH Sinh viên & GV", FlagIcon = IconId.Grad, FlagColor = EpuTheme.Purple, FlagTint = EpuTheme.PurpleTint,
            Accent = EpuTheme.Purple,
            Title = "IoT-based Remote Monitoring System for High-Voltage Transformer Stations",
            AuthorMain = "SV. Đỗ Quang G", AuthorCo = "TS. Nguyễn Văn A",
            Venue = "IEEE ICEMS 2024", IdLabel = "ISSN:", IdValue = "2158-2668",
            Citations = 4
        }
    };

    public static string[] PubTabs = { "Tất cả (1,842)", "Scopus Q1/Q2", "Cấp Bộ / Nhà nước", "Hội nghị quốc tế" };

    public static RankedPerson[] Ranking =
    {
        new() { Rank = 1, Name = "PGS.TS. Nguyễn Văn A", Unit = "Khoa Hệ thống Điện",        Papers = 18, Score = 94.85 },
        new() { Rank = 2, Name = "TS. Trần Thị Mai",     Unit = "Khoa Điện",                Papers = 14, Score = 89.20 },
        new() { Rank = 3, Name = "PGS.TS. Lê Quốc Hưng", Unit = "Khoa Tự động hóa",         Papers = 11, Score = 82.60 },
        new() { Rank = 4, Name = "ThS. Hoàng Văn D",     Unit = "Khoa Năng lượng tái tạo",  Papers = 9,  Score = 76.40 }
    };

    public static DataLink[] Links =
    {
        new() { Monogram = "CR", Accent = EpuTheme.Info,     Name = "Crossref API",    Subtitle = "Truy vấn DOI" },
        new() { Monogram = "OA", Accent = EpuTheme.Success,  Name = "OpenAlex",        Subtitle = "Knowledge Graph" },
        new() { Monogram = "IE", Accent = EpuTheme.BadgeQ2,  Name = "IEEE Xplore",     Subtitle = "Trích dẫn chuẩn" },
        new() { Monogram = "GS", Accent = EpuTheme.Warning,  Name = "Google Scholar",  Subtitle = "Hồ sơ học thuật" }
    };

    public static NoticeItem[] Notices =
    {
        new()
        {
            Icon = IconId.Clock, IconColor = EpuTheme.Error, IconTint = EpuTheme.ErrorCont,
            Title = "Hạn nộp đề tài Cấp Trường",
            Body = "Kết quả thẩm định và hồ sơ duyệt minh chứng đề tài NCKH đợt 2 năm học 2025-2026.",
            Tag = "Còn 12 ngày", TagBack = EpuTheme.ErrorCont, TagFore = EpuTheme.OnErrorCont
        },
        new()
        {
            Icon = IconId.Doc, IconColor = EpuTheme.Info, IconTint = EpuTheme.InfoTint,
            Title = "Hạn Nộp Quốc tế EPU-IEEE 2026",
            Body = "Đăng ký hạn bài dự thảo (Full-paper submission) chuyên đề Chuyển đổi Năng lượng Xanh.",
            Tag = "Nhập bài", TagBack = EpuTheme.InfoTint, TagFore = EpuTheme.Info
        }
    };

    public static string RankingFooter = "Xem Bảng xếp hạng MCDA toàn trường";
    public static string PubViewAll    = "Xem toàn bộ 1,842 ấn phẩm khoa học";
    public static string NoticeFooter  = "Xem Tất cả thông báo khoa học";
}

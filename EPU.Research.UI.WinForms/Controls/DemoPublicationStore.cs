using System;
using System.Collections.Generic;
using System.Linq;
using EPU.Research.Application.DTOs;
using EPU.Research.Domain.Enums;
using EPU.Research.UI.WinForms.Data;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Detailed record for demo in-memory storage, holding both summary DTO and extended citation/department metadata.
/// </summary>
public sealed record DemoPublicationRecord(
    PublicationSummaryDto Summary,
    string? Volume = null,
    string? Issue = null,
    string? Pages = null,
    string? Doi = null,
    string? Department = null,
    decimal? ImpactFactor = null,
    string? MainAuthor = null,
    string? CorrespondingAuthor = null);

/// <summary>
/// High-fidelity offline and demo publication repository.
/// Seamlessly acts as fallback when SQL Server is unreachable, ensuring zero unhandled crashes.
/// </summary>
public static class DemoPublicationStore
{
    private static readonly List<DemoPublicationRecord> Records = new();

    static DemoPublicationStore()
    {
        SeedRecords();
    }

    private static void SeedRecords()
    {
        // 1. From DemoHomeData Item 1: Q1 Scopus
        Records.Add(new(
            new PublicationSummaryDto(
                PubId: Guid.Parse("11111111-1111-1111-1111-111111111111"),
                Title: "Deep Learning Framework for Power Grid Fault Diagnosis and Self-Healing Control",
                PubType: PublicationType.JournalArticle,
                VenueName: "IEEE Transactions on Power Delivery",
                VenueQuartile: VenueQuartile.Q1,
                PublicationYear: 2025,
                CitationCount: 28,
                Status: PublicationStatus.Published,
                AuthorsBrief: "PGS.TS. Nguyễn Văn A [Chính] • ThS. Trần Văn B (Corresponding)"),
            Volume: "40", Issue: "2", Pages: "112–125", Doi: "10.1109/TPWRD.2025.109283",
            Department: "Khoa Hệ thống điện", ImpactFactor: 4.8m,
            MainAuthor: "PGS.TS. Nguyễn Văn A", CorrespondingAuthor: "ThS. Trần Văn B"));

        // 2. From DemoHomeData Item 2: Q2 Scopus
        Records.Add(new(
            new PublicationSummaryDto(
                PubId: Guid.Parse("22222222-2222-2222-2222-222222222222"),
                Title: "Nghiên cứu tối ưu hóa điều độ nguồn năng lượng tái tạo phân tán trong lưới điện microgrid EPU",
                PubType: PublicationType.JournalArticle,
                VenueName: "EPU Journal of Energy Science",
                VenueQuartile: VenueQuartile.Q2,
                PublicationYear: 2024,
                CitationCount: 8,
                Status: PublicationStatus.Published,
                AuthorsBrief: "TS. Lê Thị C [Chính] • PGS.TS. Hoàng Văn D (Corresponding)"),
            Volume: "18", Issue: "1", Pages: "45–56", Doi: "10.5678/epu.jet.2024.019",
            Department: "Khoa Năng lượng", ImpactFactor: 2.1m,
            MainAuthor: "TS. Lê Thị C", CorrespondingAuthor: "PGS.TS. Hoàng Văn D"));

        // 3. From DemoHomeData Item 3: Q1 Top 5% ISI
        Records.Add(new(
            new PublicationSummaryDto(
                PubId: Guid.Parse("33333333-3333-3333-3333-333333333333"),
                Title: "Advanced Battery Thermal Management System for Fast-Charging Electric Vehicles",
                PubType: PublicationType.JournalArticle,
                VenueName: "Applied Energy (Elsevier)",
                VenueQuartile: VenueQuartile.Q1,
                PublicationYear: 2025,
                CitationCount: 15,
                Status: PublicationStatus.Published,
                AuthorsBrief: "TS. Phạm Minh E [Chính] • SV. Đinh Thị F"),
            Volume: "350", Issue: "Part A", Pages: "122819", Doi: "10.1016/j.apenergy.2024.122819",
            Department: "Khoa Kỹ thuật cơ khí", ImpactFactor: 11.2m,
            MainAuthor: "TS. Phạm Minh E", CorrespondingAuthor: null));

        // 4. From DemoHomeData Item 4: Q2 Conference
        Records.Add(new(
            new PublicationSummaryDto(
                PubId: Guid.Parse("44444444-4444-4444-4444-444444444444"),
                Title: "IoT-based Remote Monitoring System for High-Voltage Transformer Stations",
                PubType: PublicationType.ConferencePaper,
                VenueName: "IEEE ICEMS 2024",
                VenueQuartile: VenueQuartile.Q2,
                PublicationYear: 2024,
                CitationCount: 4,
                Status: PublicationStatus.Published,
                AuthorsBrief: "SV. Đỗ Quang G [Chính] • TS. Nguyễn Văn A (Corresponding)"),
            Volume: "1", Issue: "4", Pages: "201–206", Doi: "10.1109/ICEMS.2024.89123",
            Department: "Khoa Công nghệ thông tin", ImpactFactor: null,
            MainAuthor: "SV. Đỗ Quang G", CorrespondingAuthor: "TS. Nguyễn Văn A"));

        // 5. Q3 Scopus Journal
        Records.Add(new(
            new PublicationSummaryDto(
                PubId: Guid.Parse("55555555-5555-5555-5555-555555555555"),
                Title: "Blockchain-Enabled Secure Smart Metering and Peer-to-Peer Energy Trading",
                PubType: PublicationType.JournalArticle,
                VenueName: "Sensors and Actuators A: Physical",
                VenueQuartile: VenueQuartile.Q3,
                PublicationYear: 2023,
                CitationCount: 19,
                Status: PublicationStatus.Published,
                AuthorsBrief: "TS. Hoàng Văn D [Chính] • ThS. Trần Văn B"),
            Volume: "312", Issue: "3", Pages: "112040", Doi: "10.1016/j.sna.2023.112040",
            Department: "Khoa Điện tử - Viễn thông", ImpactFactor: 4.6m,
            MainAuthor: "TS. Hoàng Văn D", CorrespondingAuthor: null));

        // 6. Q4 Domestic Journal
        Records.Add(new(
            new PublicationSummaryDto(
                PubId: Guid.Parse("66666666-6666-6666-6666-666666666666"),
                Title: "Đánh giá tiềm năng và giải pháp nâng cao hiệu suất tua-bin gió ngoài khơi tại vùng biển Bình Thuận",
                PubType: PublicationType.JournalArticle,
                VenueName: "Tạp chí Khoa học & Công nghệ Đại học Điện Lực",
                VenueQuartile: VenueQuartile.Q4,
                PublicationYear: 2022,
                CitationCount: 5,
                Status: PublicationStatus.Published,
                AuthorsBrief: "ThS. Vũ Hồng H [Chính] • TS. Lê Thị C (Corresponding)"),
            Volume: "28", Issue: "2", Pages: "78–86", Doi: "10.5678/epu.jst.2022.045",
            Department: "Khoa Năng lượng", ImpactFactor: null,
            MainAuthor: "ThS. Vũ Hồng H", CorrespondingAuthor: "TS. Lê Thị C"));

        // 7. Non-indexed Book
        Records.Add(new(
            new PublicationSummaryDto(
                PubId: Guid.Parse("77777777-7777-7777-7777-777777777777"),
                Title: "Giáo trình Thiết kế và Vận hành Lưới điện Phân phối Thông minh (Smart Microgrids)",
                PubType: PublicationType.Book,
                VenueName: "Nhà xuất bản Bách Khoa Hà Nội",
                VenueQuartile: VenueQuartile.NA,
                PublicationYear: 2023,
                CitationCount: 12,
                Status: PublicationStatus.Published,
                AuthorsBrief: "PGS.TS. Nguyễn Văn A [Chính] • PGS.TS. Hoàng Văn D"),
            Volume: "Tập 1", Issue: "", Pages: "320 trang", Doi: null,
            Department: "Khoa Hệ thống điện", ImpactFactor: null,
            MainAuthor: "PGS.TS. Nguyễn Văn A", CorrespondingAuthor: null));

        // 8. Q1 Smart Grid 2026
        Records.Add(new(
            new PublicationSummaryDto(
                PubId: Guid.Parse("88888888-8888-8888-8888-888888888888"),
                Title: "Multi-Agent Reinforcement Learning for Real-Time Frequency Regulation in Isolated Island Microgrids",
                PubType: PublicationType.JournalArticle,
                VenueName: "IEEE Transactions on Smart Grid",
                VenueQuartile: VenueQuartile.Q1,
                PublicationYear: 2026,
                CitationCount: 3,
                Status: PublicationStatus.Published,
                AuthorsBrief: "TS. Nguyễn Văn A [Chính] • PGS.TS. Lê Quốc Hưng (Corresponding)"),
            Volume: "17", Issue: "1", Pages: "88–101", Doi: "10.1109/TSG.2025.321456",
            Department: "Khoa Tự động hóa", ImpactFactor: 8.9m,
            MainAuthor: "TS. Nguyễn Văn A", CorrespondingAuthor: "PGS.TS. Lê Quốc Hưng"));

        // 9. Patent / Intellectual Property
        Records.Add(new(
            new PublicationSummaryDto(
                PubId: Guid.Parse("99999999-9999-9999-9999-999999999999"),
                Title: "Thiết bị giám sát và cảnh báo sớm phóng điện cục bộ trong máy biến áp lực 110kV sử dụng cảm biến quang sợi",
                PubType: PublicationType.BookChapter,
                VenueName: "Cục Sở hữu Trí tuệ Việt Nam (Bằng độc quyền sáng chế số 32415)",
                VenueQuartile: VenueQuartile.NA,
                PublicationYear: 2024,
                CitationCount: 2,
                Status: PublicationStatus.Published,
                AuthorsBrief: "PGS.TS. Nguyễn Văn A [Chính] • TS. Phạm Minh E"),
            Volume: "Đơn số 1-2023-04912", Issue: "", Pages: "24 trang", Doi: null,
            Department: "Khoa Hệ thống điện", ImpactFactor: null,
            MainAuthor: "PGS.TS. Nguyễn Văn A", CorrespondingAuthor: null));

        // 10. Technical Report / Project
        Records.Add(new(
            new PublicationSummaryDto(
                PubId: Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
                Title: "Báo cáo Tổng kết Đề tài NCKH Cấp Bộ: Nghiên cứu tích hợp hệ thống lưu trữ năng lượng pin BESS vào trạm biến áp EPU",
                PubType: PublicationType.TechnicalReport,
                VenueName: "Bộ Công Thương & Trường Đại học Điện Lực",
                VenueQuartile: VenueQuartile.NA,
                PublicationYear: 2025,
                CitationCount: 1,
                Status: PublicationStatus.Published,
                AuthorsBrief: "TS. Lê Thị C [Chính] • ThS. Vũ Hồng H"),
            Volume: "Mã số: ĐT.04.23/NLTT", Issue: "", Pages: "185 trang", Doi: null,
            Department: "Khoa Năng lượng", ImpactFactor: null,
            MainAuthor: "TS. Lê Thị C", CorrespondingAuthor: null));

        // 11. Q2 Conference ICPEA
        Records.Add(new(
            new PublicationSummaryDto(
                PubId: Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
                Title: "Cyber-Physical Attack Detection in EPU Smart Distribution Network Using Federated Learning",
                PubType: PublicationType.ConferencePaper,
                VenueName: "IEEE ICPEA 2025",
                VenueQuartile: VenueQuartile.Q2,
                PublicationYear: 2025,
                CitationCount: 6,
                Status: PublicationStatus.Published,
                AuthorsBrief: "ThS. Trần Văn B [Chính] • PGS.TS. Nguyễn Văn A (Corresponding)"),
            Volume: "1", Issue: "1", Pages: "34–40", Doi: "10.1109/ICPEA.2025.991204",
            Department: "Khoa Công nghệ thông tin", ImpactFactor: null,
            MainAuthor: "ThS. Trần Văn B", CorrespondingAuthor: "PGS.TS. Nguyễn Văn A"));

        // 12. Q3 Automation Journal
        Records.Add(new(
            new PublicationSummaryDto(
                PubId: Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
                Title: "Model Predictive Control for High-Power Grid-Tied Inverters with Voltage Ride-Through Capability",
                PubType: PublicationType.JournalArticle,
                VenueName: "International Journal of Electrical Power & Energy Systems",
                VenueQuartile: VenueQuartile.Q3,
                PublicationYear: 2022,
                CitationCount: 14,
                Status: PublicationStatus.Published,
                AuthorsBrief: "PGS.TS. Lê Quốc Hưng [Chính] • TS. Hoàng Văn D"),
            Volume: "135", Issue: "Part B", Pages: "107521", Doi: "10.1016/j.ijepes.2021.107521",
            Department: "Khoa Tự động hóa", ImpactFactor: 5.2m,
            MainAuthor: "PGS.TS. Lê Quốc Hưng", CorrespondingAuthor: null));

        // 13. Pending Publication
        Records.Add(new(
            new PublicationSummaryDto(
                PubId: Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
                Title: "Nghiên cứu ứng dụng trí tuệ nhân tạo dự báo phụ tải đỉnh cho hệ thống điện miền Bắc mùa nắng nóng",
                PubType: PublicationType.JournalArticle,
                VenueName: "Tạp chí Năng lượng & Môi trường",
                VenueQuartile: VenueQuartile.Q4,
                PublicationYear: 2026,
                CitationCount: 0,
                Status: PublicationStatus.Pending,
                AuthorsBrief: "SV. Nguyễn Quỳnh Nga [Chính] • TS. Lê Thị C (Corresponding)"),
            Volume: "Số chuyên đề", Issue: "3", Pages: "12–19", Doi: null,
            Department: "Khoa Năng lượng", ImpactFactor: null,
            MainAuthor: "SV. Nguyễn Quỳnh Nga", CorrespondingAuthor: "TS. Lê Thị C"));

        SeedGenerated();
    }

    /// <summary>Sinh thêm ~72 ấn phẩm tất định (cùng kết quả mỗi lần chạy) để thử lọc, sắp xếp, phân trang.</summary>
    private static void SeedGenerated()
    {
        var topics = new[]
        {
            "lưới điện thông minh", "dự báo phụ tải", "điện mặt trời", "điện gió", "xe điện", "lưu trữ năng lượng pin",
            "bảo vệ rơ-le", "SCADA", "học sâu chẩn đoán sự cố", "IoT giám sát trạm biến áp", "điều khiển bộ nghịch lưu",
            "tối ưu vận hành microgrid", "an toàn thông tin hệ thống điều khiển", "nhà máy nhiệt điện", "hiệu suất năng lượng tòa nhà"
        };
        var forms = new[]
        {
            "Nghiên cứu {0} bằng phương pháp học máy", "Tối ưu hóa {0} trong điều kiện vận hành thực tế",
            "A review of {0} in modern power systems", "Mô hình mô phỏng {0} và đánh giá hiệu quả",
            "Data-driven approach for {0}", "Ứng dụng trí tuệ nhân tạo vào {0}"
        };
        var venues = new (string Name, VenueQuartile? Q, PublicationType Type, decimal? If)[]
        {
            ("IEEE Transactions on Smart Grid", VenueQuartile.Q1, PublicationType.JournalArticle, 8.6m),
            ("Applied Energy (Elsevier)", VenueQuartile.Q1, PublicationType.JournalArticle, 11.2m),
            ("Energy Reports", VenueQuartile.Q2, PublicationType.JournalArticle, 4.7m),
            ("IEEE Access", VenueQuartile.Q2, PublicationType.JournalArticle, 3.9m),
            ("Electric Power Systems Research", VenueQuartile.Q2, PublicationType.JournalArticle, 3.3m),
            ("International Journal of Electrical Power", VenueQuartile.Q3, PublicationType.JournalArticle, 1.8m),
            ("Tạp chí Khoa học & Công nghệ Điện lực", VenueQuartile.Q4, PublicationType.JournalArticle, null),
            ("Tạp chí Năng lượng & Môi trường", VenueQuartile.Q4, PublicationType.JournalArticle, null),
            ("IEEE PES Asia-Pacific Conference", VenueQuartile.Q2, PublicationType.ConferencePaper, null),
            ("Hội nghị Khoa học Công nghệ EPU", null, PublicationType.ConferencePaper, null),
            ("NXB Khoa học và Kỹ thuật", null, PublicationType.Book, null),
            ("Luận văn Thạc sĩ - ĐH Điện lực", null, PublicationType.Thesis, null)
        };
        var people = new[]
        {
            "PGS.TS. Nguyễn Văn A", "TS. Trần Minh Chính", "PGS.TS. Lê Thị Hoa", "TS. Phạm Quốc Bảo", "ThS. Đỗ Thu Trang",
            "TS. Hoàng Đức Long", "ThS. Vũ Hải Nam", "TS. Ngô Thanh Tùng", "PGS.TS. Bùi Quang Huy", "ThS. Lý Mai Phương",
            "SV. Nguyễn Văn An", "SV. Bùi Thị Lan"
        };
        var depts = new[] { "Khoa Công nghệ thông tin", "Khoa Hệ thống điện", "Khoa Tự động hóa", "Khoa Năng lượng", "Khoa Điện tử - Viễn thông", "Khoa Kỹ thuật cơ khí" };

        var rnd = new Random(20260101);
        for (int i = 0; i < 72; i++)
        {
            var v = venues[rnd.Next(venues.Length)];
            string title = string.Format(forms[rnd.Next(forms.Length)], topics[rnd.Next(topics.Length)]);
            title = char.ToUpper(title[0]) + title[1..];
            int year = 2018 + rnd.Next(9);
            int cites = v.Q == VenueQuartile.Q1 ? rnd.Next(5, 90) : v.Q == VenueQuartile.Q2 ? rnd.Next(2, 45) : rnd.Next(0, 15);
            if (year >= 2026) cites = Math.Min(cites, 4);
            var status = rnd.Next(10) switch { 0 => PublicationStatus.Pending, 1 => PublicationStatus.Pending, _ => PublicationStatus.Published };
            string main = people[rnd.Next(people.Length)], corr = people[rnd.Next(people.Length)];
            string authors = $"{main} [Chính] • {corr} (Corresponding)";
            string? doi = v.Type is PublicationType.Book or PublicationType.Thesis ? null : $"10.{1000 + rnd.Next(8999)}/epu.{year}.{rnd.Next(100000):D5}";
            int p0 = 10 + rnd.Next(300);
            Records.Add(new(
                new PublicationSummaryDto(
                    PubId: new Guid(0x7000 + i, 0, 0, new byte[8]),
                    Title: title, PubType: v.Type, VenueName: v.Name, VenueQuartile: v.Q,
                    PublicationYear: year, CitationCount: cites, Status: status, AuthorsBrief: authors),
                Volume: (1 + rnd.Next(60)).ToString(), Issue: (1 + rnd.Next(12)).ToString(),
                Pages: $"{p0}–{p0 + 6 + rnd.Next(14)}", Doi: doi,
                Department: depts[rnd.Next(depts.Length)], ImpactFactor: v.If,
                MainAuthor: main, CorrespondingAuthor: corr));
        }
    }

    /// <summary>
    /// Executes faceted search, filtering, sorting, and pagination in-memory.
    /// </summary>
    public static PagedResult<PublicationSummaryDto> Search(
        PublicationSearchFilter filter,
        HashSet<VenueQuartile>? allowedQuartiles = null,
        HashSet<PublicationType>? allowedTypes = null,
        string? department = null,
        AuthorRoleFilter authorRole = AuthorRoleFilter.All)
    {
        var query = Records.AsEnumerable();

        // 1. Keyword search
        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            var kw = filter.Keyword.Trim();
            query = query.Where(r =>
                r.Summary.Title.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                r.Summary.AuthorsBrief.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                r.Summary.VenueName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                (r.Doi != null && r.Doi.Contains(kw, StringComparison.OrdinalIgnoreCase)));
        }

        // 2. Quartile filtering
        if (allowedQuartiles is { Count: > 0 })
        {
            query = query.Where(r =>
            {
                if (r.Summary.VenueQuartile.HasValue)
                    return allowedQuartiles.Contains(r.Summary.VenueQuartile.Value);
                return allowedQuartiles.Contains(VenueQuartile.NA);
            });
        }
        else if (filter.VenueQuartile.HasValue)
        {
            query = query.Where(r => r.Summary.VenueQuartile == filter.VenueQuartile.Value);
        }

        // 3. Publication type filtering
        if (allowedTypes is { Count: > 0 })
        {
            query = query.Where(r => allowedTypes.Contains(r.Summary.PubType));
        }
        else if (filter.PubType.HasValue)
        {
            query = query.Where(r => r.Summary.PubType == filter.PubType.Value);
        }

        // 4. Year range
        if (filter.YearFrom.HasValue)
            query = query.Where(r => r.Summary.PublicationYear >= filter.YearFrom.Value);

        if (filter.YearTo.HasValue)
            query = query.Where(r => r.Summary.PublicationYear <= filter.YearTo.Value);

        // 5. Department filtering
        if (!string.IsNullOrWhiteSpace(department) &&
            !department.Contains("Tất cả", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(r => r.Department != null &&
                                     (r.Department.Contains(department, StringComparison.OrdinalIgnoreCase) ||
                                      department.Contains(r.Department, StringComparison.OrdinalIgnoreCase)));
        }

        // 6. Author role filtering
        if (authorRole == AuthorRoleFilter.FirstAuthor)
        {
            query = query.Where(r => r.Summary.AuthorsBrief.Contains("Chính", StringComparison.OrdinalIgnoreCase) ||
                                     r.MainAuthor != null);
        }
        else if (authorRole == AuthorRoleFilter.Corresponding)
        {
            query = query.Where(r => r.Summary.AuthorsBrief.Contains("Corresponding", StringComparison.OrdinalIgnoreCase) ||
                                     r.Summary.AuthorsBrief.Contains("*") ||
                                     r.CorrespondingAuthor != null);
        }

        // 7. Sorting
        query = filter.SortBy switch
        {
            PublicationSortBy.YearDesc => query.OrderByDescending(r => r.Summary.PublicationYear)
                                               .ThenByDescending(r => r.Summary.CitationCount),
            PublicationSortBy.YearAsc => query.OrderBy(r => r.Summary.PublicationYear)
                                              .ThenByDescending(r => r.Summary.CitationCount),
            _ => query.OrderBy(r => GetQuartileRank(r.Summary.VenueQuartile))
                      .ThenByDescending(r => r.Summary.CitationCount)
                      .ThenByDescending(r => r.Summary.PublicationYear)
        };

        var allItems = query.Select(r => r.Summary).ToList();
        var totalCount = allItems.Count;
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);
        var paged = allItems.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return new PagedResult<PublicationSummaryDto>(paged, page, pageSize, totalCount);
    }

    public static DemoPublicationRecord? FindRecord(Guid pubId)
    {
        return Records.FirstOrDefault(r => r.Summary.PubId == pubId);
    }

    public static IReadOnlyList<DemoPublicationRecord> GetAllRecords()
    {
        return Records;
    }

    private static int GetQuartileRank(VenueQuartile? q) => q switch
    {
        VenueQuartile.Q1 => 1,
        VenueQuartile.Q2 => 2,
        VenueQuartile.Q3 => 3,
        VenueQuartile.Q4 => 4,
        _ => 5
    };
}

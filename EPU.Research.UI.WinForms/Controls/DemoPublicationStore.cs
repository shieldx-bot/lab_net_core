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
    string? CorrespondingAuthor = null,
    decimal? McdaScore = null,      // điểm MCDA mô phỏng cho card (Màn hình 3)
    bool Verified = false,          // "✓ Đã xác thực P.QLKH"
    string? ProjectCode = null,     // "Mã đề tài: EPU-2023-B20"
    string? Credit = null);         // CRediT taxonomy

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
        // 1. Khớp thiết kế screen_03 — card 1: Q1 - Top 5%, IF 4.8, MCDA 18.40 pt
        Records.Add(new(
            new PublicationSummaryDto(
                PubId: Guid.Parse("11111111-1111-1111-1111-111111111111"),
                Title: "Deep Learning Framework for Power Grid Fault Diagnosis and Autonomous Self-Healing",
                PubType: PublicationType.JournalArticle,
                VenueName: "IEEE Transactions on Power Delivery",
                VenueQuartile: VenueQuartile.Q1,
                PublicationYear: 2025,
                CitationCount: 28,
                Status: PublicationStatus.Published,
                AuthorsBrief: "PGS.TS. Nguyễn Văn A [Chính] • ThS. Trần Văn B • David Miller (Corresponding)"),
            Volume: "40", Issue: "2", Pages: "112–125", Doi: "10.1109/TPWRD.2025.109283",
            Department: "Khoa Công nghệ thông tin", ImpactFactor: 4.8m,
            MainAuthor: "PGS.TS. Nguyễn Văn A", CorrespondingAuthor: "David Miller",
            McdaScore: 18.40m, Verified: true, Credit: "Methodology, Software, Writing"));

        // 2. Khớp thiết kế screen_03 — card 2: Q2, IF 3.2, MCDA 14.50 pt, mã đề tài EPU-2023-B20
        Records.Add(new(
            new PublicationSummaryDto(
                PubId: Guid.Parse("22222222-2222-2222-2222-222222222222"),
                Title: "Nghiên cứu tối ưu hóa điều độ nguồn năng lượng tái tạo phân tán trong lưới điện Microgrid tích hợp hệ thống pin lưu trữ BESS",
                PubType: PublicationType.JournalArticle,
                VenueName: "EPU Journal of Energy Science and Technology",
                VenueQuartile: VenueQuartile.Q2,
                PublicationYear: 2024,
                CitationCount: 9,
                Status: PublicationStatus.Published,
                AuthorsBrief: "TS. Lê Thị C [Chính] • PGS.TS. Hoàng Văn D* (Corresponding) • ThS. Vũ Văn H"),
            Volume: "18", Issue: null, Pages: "45–58", Doi: "10.5678/epu.jet.2024.019",
            Department: "Khoa Hệ thống điện", ImpactFactor: 3.2m,
            MainAuthor: "TS. Lê Thị C", CorrespondingAuthor: "PGS.TS. Hoàng Văn D",
            McdaScore: 14.50m, Verified: false, ProjectCode: "EPU-2023-B20"));

        // 3. Khớp thiết kế screen_03 — card 3: Q1 - Rank #1, Top 5% tạp chí Năng lượng, IF 11.2
        Records.Add(new(
            new PublicationSummaryDto(
                PubId: Guid.Parse("33333333-3333-3333-3333-333333333333"),
                Title: "Physics-Informed Neural Networks for Real-Time State Estimation in Power Distribution Systems with High PV Penetration",
                PubType: PublicationType.JournalArticle,
                VenueName: "Applied Energy (Elsevier)",
                VenueQuartile: VenueQuartile.Q1,
                PublicationYear: 2025,
                CitationCount: 18,
                Status: PublicationStatus.Published,
                AuthorsBrief: "TS. Trần Minh Tuấn [Chính] • PGS.TS. Nguyễn Văn A • Kenji Sato (Tokyo Institute of Technology)"),
            Volume: "ISSN 0306-2619", Issue: null, Pages: "Open Access: Green", Doi: "10.1016/j.apenergy.2025.114520",
            Department: "Khoa Năng lượng", ImpactFactor: 11.2m,
            MainAuthor: "TS. Trần Minh Tuấn", CorrespondingAuthor: "PGS.TS. Nguyễn Văn A",
            McdaScore: 22.75m, Verified: true));

        // 4. Khớp thiết kế screen_03 — card 4: Q3 Scopus, IF 1.9 (IEEE Access)
        Records.Add(new(
            new PublicationSummaryDto(
                PubId: Guid.Parse("44444444-4444-4444-4444-444444444444"),
                Title: "Smart IoT Gateway and Edge Computing Architecture for Unmanned 110kV Substation Condition Monitoring",
                PubType: PublicationType.JournalArticle,
                VenueName: "IEEE Access",
                VenueQuartile: VenueQuartile.Q3,
                PublicationYear: 2024,
                CitationCount: 6,
                Status: PublicationStatus.Published,
                AuthorsBrief: "Đỗ Quang G [Chính] • TS. Phạm Văn K (Khoa CNTT - EPU)"),
            Volume: "12", Issue: null, Pages: "8832–8845", Doi: "10.1109/ACCESS.2024.3382901",
            Department: "Khoa Công nghệ thông tin", ImpactFactor: 1.9m,
            MainAuthor: "Đỗ Quang G", CorrespondingAuthor: "TS. Phạm Văn K",
            McdaScore: 6.80m, Verified: false));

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

        GenerateSyntheticRecords();
    }

    /// <summary>
    /// Sinh thêm 47 bản ghi mô phỏng (tổng 60) — dữ liệu xác định (seed cố định) để
    /// phân trang 3 trang @20 dòng như thiết kế, đủ mọi quartile/năm/đơn vị/loại ấn phẩm.
    /// </summary>
    private static void GenerateSyntheticRecords()
    {
        string[] enTitles =
        {
            "Reinforcement Learning-Based Voltage Control in Distribution Networks with Distributed Energy Resources",
            "Federated Edge Intelligence for Privacy-Preserving Load Forecasting in Smart Grids",
            "Digital Twin Framework for Predictive Maintenance of High-Voltage Circuit Breakers",
            "Multi-Objective Optimization of Hybrid Solar-Wire-Diesel Microgrids Using NSGA-III",
            "Wide-Area Monitoring Systems for Inter-Area Oscillation Damping in Interconnected Power Systems",
            "Explainable AI Models for Dynamic Line Rating under Extreme Weather Conditions",
            "Cybersecurity Threat Landscape and Defense Strategies for Substation Automation Systems",
            "Carbon-Aware Scheduling of Flexible Loads in Industrial Parks with Rooftop Photovoltaics"
        };
        string[] viTitles =
        {
            "Ứng dụng mạng nơ-ron đồ thị dự báo công suất điện gió ngoài khơi near-real-time",
            "Hoàn thiện khung pháp lý cho mô hình điện toán đám mây trong ngành điện Việt Nam",
            "Đánh giá vòng đời kinh tế - kỹ thuật của hệ thống lưu trữ pin cho trạm biến áp trung thế",
            "Giải pháp giảm tổn thất kỹ thuật trên lưới phân phối nông thôn sử dụng tối ưu hóa lồi",
            "Mô hình hợp tác công - tư trong phát triển hạ tầng trạm sạc xe điện đô thị",
            "Nâng cao ổn định tần số hệ thống điện khi tích hợp đại trà năng lượng tái tạo biến động"
        };
        string[] venues =
        {
            "IEEE Transactions on Power Systems", "Applied Energy (Elsevier)", "Energy Conversion and Management",
            "International Journal of Electrical Power & Energy Systems", "IEEE Access", "Energies (MDPI)",
            "EPU Journal of Energy Science and Technology", "Sustainable Energy Grids & Networks",
            "Electric Power Systems Research", "Renewable Energy (Elsevier)"
        };
        string[] depts =
        {
            "Khoa Công nghệ thông tin", "Khoa Hệ thống điện", "Khoa Năng lượng",
            "Khoa Quản trị Kinh doanh", "Khoa Điện tử - Viễn thông", "Khoa Tự động hóa", "Khoa Kỹ thuật cơ khí"
        };
        string[] authors =
        {
            "PGS.TS. Nguyễn Văn A", "TS. Lê Thị C", "PGS.TS. Hoàng Văn D", "TS. Phạm Minh E",
            "ThS. Trần Văn B", "ThS. Vũ Hồng H", "TS. Trần Minh Tuấn", "SV. Đỗ Quang G",
            "PGS.TS. Lê Quốc Hưng", "TS. Phạm Văn K"
        };
        var types = new[]
        {
            PublicationType.JournalArticle, PublicationType.JournalArticle, PublicationType.JournalArticle,
            PublicationType.ConferencePaper, PublicationType.BookChapter, PublicationType.TechnicalReport
        };
        var quartiles = new[] { VenueQuartile.Q1, VenueQuartile.Q2, VenueQuartile.Q3, VenueQuartile.Q4, VenueQuartile.NA };

        var rng = new Random(20242026); // seed cố định — dữ liệu xác định giữa các lần chạy/test
        for (int i = 0; i < 47; i++)
        {
            var type = types[rng.Next(types.Length)];
            var quartile = type == PublicationType.JournalArticle
                ? quartiles[rng.Next(4)]
                : (rng.Next(3) == 0 ? VenueQuartile.NA : quartiles[rng.Next(4)]);
            int year = 2020 + rng.Next(7);
            int citations = (int)Math.Pow(rng.Next(0, 12), 2) + rng.Next(0, 9);
            decimal? if5 = quartile switch
            {
                VenueQuartile.Q1 => Math.Round(6m + (decimal)rng.NextDouble() * 9m, 1),
                VenueQuartile.Q2 => Math.Round(2.5m + (decimal)rng.NextDouble() * 3m, 1),
                VenueQuartile.Q3 => Math.Round(1.2m + (decimal)rng.NextDouble() * 1.5m, 1),
                VenueQuartile.Q4 => (decimal)Math.Round(rng.NextDouble() * 0.9, 1),
                _ => null
            };
            string main = authors[rng.Next(authors.Length)];
            string co = authors[rng.Next(authors.Length)];
            string title = (rng.Next(2) == 0 ? enTitles[rng.Next(enTitles.Length)] : viTitles[rng.Next(viTitles.Length)])
                         + $" — Phase {i + 2}";
            decimal mcda = Math.Round((if5 ?? 0.8m) * 1.6m + citations * 0.06m + (int)quartile * -0.5m + 4m, 2);

            Records.Add(new(
                new PublicationSummaryDto(
                    PubId: Guid.Parse($"e2000000-0000-0000-0000-{(i + 1):D12}"),
                    Title: title,
                    PubType: type,
                    VenueName: venues[rng.Next(venues.Length)],
                    VenueQuartile: quartile,
                    PublicationYear: year,
                    CitationCount: citations,
                    Status: PublicationStatus.Published,
                    AuthorsBrief: $"{main} [Chính] • {co}"),
                Volume: $"{10 + rng.Next(40)}",
                Issue: rng.Next(2) == 0 ? $"{1 + rng.Next(4)}" : null,
                Pages: $"{100 + rng.Next(800)}–{100 + rng.Next(800) + 12}",
                Doi: rng.Next(4) == 0 ? null : $"10.9000/epu.d{i + 1:0000}",
                Department: depts[rng.Next(depts.Length)],
                ImpactFactor: if5,
                MainAuthor: main,
                CorrespondingAuthor: rng.Next(2) == 0 ? co : null,
                McdaScore: mcda,
                Verified: rng.Next(3) != 0));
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
            PublicationSortBy.CitationsDesc => query.OrderByDescending(r => r.Summary.CitationCount)
                                                     .ThenByDescending(r => r.Summary.PublicationYear),
            PublicationSortBy.ImpactFactorDesc => query.OrderByDescending(r => r.ImpactFactor ?? 0m)
                                                        .ThenByDescending(r => r.Summary.CitationCount),
            PublicationSortBy.McdaDesc => query.OrderByDescending(r => r.McdaScore ?? EstimateMcda(r))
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

    /// <summary>
    /// Tìm bản ghi theo mã định danh dạng chuỗi (liên kết chéo giữa các màn hình):
    /// DOI (10.1109/...), mã hồ sơ (PUB-2026-...) hoặc khớp tiêu đề tương đối.
    /// Dùng cho Màn hình 7 (Hồ sơ nhà khoa học) → Màn hình 4 (Hồ sơ ấn phẩm).
    /// </summary>
    public static DemoPublicationRecord? FindRecord(string identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier)) return null;

        // 1. Khớp chính xác DOI
        var byDoi = Records.FirstOrDefault(r =>
            r.Doi is not null && r.Doi.Equals(identifier.Trim(), StringComparison.OrdinalIgnoreCase));
        if (byDoi is not null) return byDoi;

        // 2. Khớp mã hồ sơ PUB-xxxx nếu Summary có chứa (dựa trên số hồ sơ demo)
        var byCode = Records.FirstOrDefault(r =>
            r.Summary.PubId.ToString().StartsWith(identifier.Trim(), StringComparison.OrdinalIgnoreCase));
        if (byCode is not null) return byCode;

        // 3. Khớp tương đối theo tiêu đề (nhiều từ trùng nhau nhất)
        var words = identifier.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0) return null;
        return Records.OrderByDescending(r =>
                words.Count(w => r.Summary.Title.Contains(w, StringComparison.OrdinalIgnoreCase)))
            .FirstOrDefault(r => words.Count(w => r.Summary.Title.Contains(w, StringComparison.OrdinalIgnoreCase)) >= Math.Max(2, words.Length / 2));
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

    /// <summary>Ước tính MCDA khi bản ghi không có sẵn điểm (cùng công thức với bộ sinh dữ liệu).</summary>
    private static decimal EstimateMcda(DemoPublicationRecord r)
        => Math.Round((r.ImpactFactor ?? 0.8m) * 1.6m + r.Summary.CitationCount * 0.06m
                      + (int)(r.Summary.VenueQuartile ?? VenueQuartile.NA) * -0.5m + 4m, 2);
}

using System;
using System.Collections.Generic;
using System.Linq;
using EPU.Research.Domain.Enums;
using EPU.Research.UI.WinForms.Controls;

namespace EPU.Research.UI.WinForms.Data;

/// <summary>Một tác giả trong Hội đồng Tác giả (bento card) của Màn hình 4.</summary>
public sealed record DetailAuthor(
    string Name,
    string Role,            // "First & Corresponding Author", "Nghiên cứu sinh EPU"...
    string Unit,            // "Khoa Hệ thống Điện & Ô tô điện, EPU"
    string Initials,        // "TB", "KS"... (avatar chữ khi không có ảnh)
    string Badge,           // "TÁC GIẢ CHÍNH 60%"
    bool BadgePrimary,      // true: badge đỏ Secondary; false: navy/gray
    string Orcid,
    string ScopusId,
    IReadOnlyList<string> CreditTags,
    bool IsCorresponding);  // icon thư ↔ tác giả liên hệ

/// <summary>Một dòng trong Bảng Phân bổ CRediT &amp; Quyền lợi giờ chuẩn.</summary>
public sealed record CreditRow(
    string Name,
    string Unit,
    string Initiation,      // Khởi xướng & Ý tưởng
    string Algorithm,       // Thuật toán & DL
    string Writing,         // Viết & Biên tập
    string Share,           // "60%"
    string Reward,          // "150 Giờ • 24.000.000 đ"
    bool IsLead,            // dòng đầu: tên in đậm màu navy + badge màu
    bool International);    // true → cột quyền lợi "Học thuật Quốc tế (0 đ)" màu muted

/// <summary>Một cột trong biểu đồ tăng trưởng trích dẫn theo quý.</summary>
public sealed record QuarterBar(string Label, int Value, bool Highlight);

/// <summary>Một dòng liên kết học thuật ở khối Chỉ số Tác động.</summary>
public sealed record AcademicLink(string Title, string? RightBadge, bool External);

/// <summary>Vị trí node vệ tinh trong đồ thị Mạng lưới Viện - Trường - Doanh nghiệp.</summary>
public enum NodeSpot { TopLeft, TopRight, BottomCenter }

public sealed record NetworkNode(string Code, string Label, NodeSpot Spot);

/// <summary>
/// Toàn bộ dữ liệu hiển thị của Màn hình 4 — Hồ sơ Ấn phẩm chi tiết
/// (screen_04_publication_detail). Tách model khỏi view để test được logic
/// dựng dữ liệu mà không cần Windows (UI tests chạy được trên CI cross-platform).
/// </summary>
public sealed class PublicationDetailModel
{
    // ----- Lệnh điều hướng phía trên (Command Ribbon) -----
    public string ProfileCode { get; init; } = "PUB-2026-0412";   // breadcrumb cuối + mã hồ sơ thẩm định
    public string FeatureBadge1 { get; init; } = "FR-PUB-05";
    public string FeatureBadge2 { get; init; } = "FR-PUB-06";
    public string CrossrefStatus { get; init; } = "Đồng bộ Crossref: 100% Khớp dữ liệu";

    // ----- Hero: dải badge + tiêu đề song ngữ + dòng tạp chí -----
    public string QuartileBadge { get; init; } = "Q1 - TOP 5% SCOPUS / WOS";
    public string IndexedBadge { get; init; } = "ISI / SCOPUS INDEXED";
    public string MetricsBadge { get; init; } = "IF: 4.8 / SJR: 1.62 / CiteScore: 8.4";
    public string PublishedBadge { get; init; } = "ĐÃ XUẤT BẢN CHÍNH THỨC (VOL. 40, ISSUE 2)";
    public string ReviewedBadge { get; init; } = "Đã thẩm định 2 cấp EPU (QĐ 412/QĐ-ĐHĐL)";
    public string TitleEn { get; init; } = "";
    public string TitleVi { get; init; } = "";
    public string Venue { get; init; } = "";
    public string Publisher { get; init; } = "";
    public string? Doi { get; init; }
    public bool OpenAccess { get; init; }

    // ----- Hội đồng tác giả & CRediT -----
    public IReadOnlyList<DetailAuthor> Authors { get; init; } = Array.Empty<DetailAuthor>();
    public string CreditSummary { get; init; } = "Tổng định mức giờ chuẩn: 250 Giờ • Quỹ thưởng: 40.000.000 VNĐ";
    public IReadOnlyList<CreditRow> CreditMatrix { get; init; } = Array.Empty<CreditRow>();

    // ----- Tóm tắt học thuật -----
    public string AbstractEn { get; init; } = "";
    public string AbstractVi { get; init; } = "";
    public string KeyInnovations { get; init; } = "";
    public string KeyInnovationsVi { get; init; } = "";
    public IReadOnlyList<string> Keywords { get; init; } = Array.Empty<string>();

    // ----- Xem trước bản thảo -----
    public string PreviewHeaderLeft { get; init; } = "IEEE TRANSACTIONS ON POWER DELIVERY, VOL. 40, NO. 2";
    public string PreviewHeaderRight { get; init; } = "PAGES 1102–1115";
    public string PreviewAuthorsLine { get; init; } = "";
    public string PreviewIntro { get; init; } = "";
    public string PreviewLabNote { get; init; } = "";
    public string PreviewFigCaption { get; init; } = "Fig 1. Multi-tier Microgrid Telemetry Architecture";
    public string PreviewFooterLeft { get; init; } = "Bản in minh chứng lưu trữ Kho lưu trữ EPU";
    public string TotalPages { get; init; } = "14";
    public string DatasetLabel { get; init; } = "Bộ dữ liệu HIL (.csv - 14.2 MB)";
    public string PdfDownloadLabel { get; init; } = "Tải toàn văn PDF (1.8 MB)";

    // ----- Metadata thư mục -----
    public IReadOnlyList<(string Label, string Value)> MetadataRows { get; init; } =
        Array.Empty<(string, string)>();

    // ----- Chỉ số tác động -----
    public int TotalCitations { get; init; }
    public string CitationDelta { get; init; } = "+6 quý này";
    public int AltmetricScore { get; init; }
    public string AltmetricNote { get; init; } = "Top 5%";
    public IReadOnlyList<QuarterBar> Quarters { get; init; } = Array.Empty<QuarterBar>();
    public IReadOnlyList<AcademicLink> Links { get; init; } = Array.Empty<AcademicLink>();

    // ----- Quy đổi định mức & khen thưởng -----
    public string GovDecision { get; init; } = "QĐ 412/QĐ-ĐHĐL";
    public string GovHours { get; init; } = "+250 Giờ";
    public string GovHoursNote { get; init; } = "Đạt 100% định mức NCKH năm học";
    public string GovHoursBadge { get; init; } = "Đã duyệt định mức";
    public string GovReward { get; init; } = "40.000.000 đ";
    public string GovRewardNote { get; init; } = "Theo Nghị quyết Hội đồng Trường";
    public string GovRewardBadge { get; init; } = "Mức A1 (Tạp chí Top 5%)";
    public string GovMcda { get; init; } = "+18.40 pt";
    public string GovMcdaNote { get; init; } = "Trọng số W1: Bài ISI Q1 Lead (0.45)";
    public string GovMcdaBadge { get; init; } = "Top 3 Bảng vàng EPU";
    public string DisbursementTitle { get; init; } = "Trạng thái Giải ngân Tài chính:";
    public string DisbursementText { get; init; } =
        "Đã duyệt thẩm định 2 cấp. Lệnh chi số 118/LTC-KHTC đã chuyển sang Phòng Tài chính - Kế toán.";

    // ----- Mạng lưới Viện - Trường - Doanh nghiệp -----
    public string NetworkHubCode { get; init; } = "EPU LAB";
    public string NetworkHubLabel { get; init; } = "Smart Grid Hub";
    public string NetworkSideNote { get; init; } = "Lab Lưới điện EPU";
    public IReadOnlyList<NetworkNode> Network { get; init; } = Array.Empty<NetworkNode>();
    public string NetworkFooter { get; init; } = "Dự án phối hợp thực địa: Hợp phần tối ưu lưới điện phân phối miền Bắc";
}

/// <summary>
/// Dựng PublicationDetailModel từ bản ghi demo:
/// • Bản ghi hero (seed 11111111) trả về đúng 100% nội dung thiết kế screen_04.
/// • Các bản ghi khác sinh tất định (không Random) từ chính dữ liệu store —
///   cùng một PubId luôn cho cùng một hồ sơ, phục vụ test và demo ổn định.
/// </summary>
public static class PublicationDetailBuilder
{
    public static readonly Guid HeroPubId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static PublicationDetailModel Build(DemoPublicationRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        return record.Summary.PubId == HeroPubId ? BuildHero(record) : BuildSynthetic(record);
    }

    // ------------------------------------------------------------------
    // 1. Hồ sơ hero — khớp từng chữ với sample_interface screen_04
    // ------------------------------------------------------------------
    private static PublicationDetailModel BuildHero(DemoPublicationRecord rec)
    {
        var s = rec.Summary;
        return new PublicationDetailModel
        {
            ProfileCode = "PUB-2026-0412",
            TitleEn = "Deep Learning Framework for Power Grid Fault Diagnosis and Autonomous Self-Healing Control in Smart Microgrids",
            TitleVi = "Khung học sâu chẩn đoán sự cố lưới điện và điều khiển tự phục hồi độc lập trong lưới điện vi mô thông minh",
            Venue = "IEEE Transactions on Power Delivery",
            Publisher = "IEEE Power & Energy Society",
            Doi = rec.Doi,
            OpenAccess = true,
            PublishedBadge = "ĐÃ XUẤT BẢN CHÍNH THỨC (VOL. 40, ISSUE 2)",

            Authors = new DetailAuthor[]
            {
                new("PGS.TS. Nguyễn Văn A", "First & Corresponding Author",
                    "Khoa Hệ thống Điện & Ô tô điện, EPU", "NV", "TÁC GIẢ CHÍNH 60%", true,
                    "0000-0001-8842-109X", "57201849102",
                    new[] { "Conceptualization", "Methodology", "Writing - Lead" }, true),
                new("ThS. Trần Văn B", "Nghiên cứu sinh EPU",
                    "Bộ môn Thiết bị Điện, EPU", "TB", "ĐỒNG TÁC GIẢ 20%", false,
                    "0000-0002-4190-7731", "57410293811",
                    new[] { "Deep Learning", "Software Code", "Data Validation" }, false),
                new("Prof. Kenji Sato", "International Advisor",
                    "Tokyo Institute of Technology, JP", "KS", "TÁC GIẢ QT 10%", false,
                    "0000-0003-1192-540X", "35789123049",
                    new[] { "Supervision", "Methodology Audit", "Review & Editing" }, false),
                new("TS. Bùi Văn Tuấn", "Đồng tác giả EPU",
                    "Phòng Quản lý NCKH & HTQT", "BT", "ĐỒNG TÁC GIẢ 10%", false,
                    "0000-0002-8902-1255", "56901844290",
                    new[] { "Funding", "Project Admin", "Data Curation" }, false)
            },
            CreditMatrix = new CreditRow[]
            {
                new("PGS.TS. Nguyễn Văn A", "Khoa Hệ thống Điện & Ô tô điện, EPU",
                    "Lead", "Lead Arch", "Draft Lead", "60%", "150 Giờ • 24.000.000 đ", true, false),
                new("ThS. Trần Văn B", "Khoa Hệ thống Điện, EPU",
                    "Supporting", "Implementation", "Review", "20%", "50 Giờ • 8.000.000 đ", false, false),
                new("Prof. Kenji Sato", "Tokyo Institute of Technology, Japan",
                    "Advisor", "Theoretical Validation", "Critical Review", "10%", "Học thuật Quốc tế (0 đ)", false, true),
                new("TS. Bùi Văn Tuấn", "Phòng QL NCKH & HTQT, EPU",
                    "Supporting", "Data Processing", "Proofreading", "10%", "50 Giờ • 8.000.000 đ", false, false)
            },

            AbstractEn =
                "**Abstract:** The growing integration of distributed energy resources (DERs) within autonomous smart microgrids introduces unprecedented spatial-temporal fluctuations, rendering conventional threshold-based protective relay schemes prone to maloperation and cascading outages. This research proposes an end-to-end Physics-Informed Deep Spatio-Temporal Convolutional Network (PI-DSTCN) for ultra-fast fault diagnosis, automated branch isolation, and autonomous dynamic self-healing reconfiguration.\n" +
                "Synchronized sub-cycle measurements collected from high-frequency Phasor Measurement Units (PMUs) are fed into a dual-branch neural architecture capable of pinpointing line-to-ground, line-to-line, and three-phase symmetrical faults within **4.8 milliseconds**. Extensive real-time hardware-in-the-loop (HIL) experimental validations conducted on an adapted IEEE 33-bus industrial benchmark microgrid demonstrated an exceptional fault classification accuracy of **99.42%**, under noisy sensor environments and high DER penetration.",
            AbstractVi =
                "**Tóm tắt:** Sự gia tăng tích hợp nguồn năng lượng phân tán (DER) trong lưới điện vi mô thông minh tự chủ gây ra các biến động không gian - thời gian chưa từng có, làm cho các sơ đồ rơ le bảo vệ ngưỡng truyền thống dễ hoạt động sai và mất điện lan truyền. Nghiên cứu này đề xuất mạng nơ-ron tích hợp tri thức vật lý (PI-DSTCN) cho chẩn đoán sự cố siêu tốc, cô lập nhánh tự động và tự phục hồi động độc lập.",
            KeyInnovations =
                "**Key Innovations:** Multi-agent autonomous microgrid restoration; BESS (Battery Energy Storage System) dynamic active/reactive power ramping; Sub-cycle transient classification.",
            KeyInnovationsVi =
                "**Điểm mới:** Tự phục hồi lưới vi mô đa tác nhân; điều khiển công suất tác dụng/phản động của BESS; phân loại quá độ dưới chu kỳ.",
            Keywords = new[] { "Smart Microgrids", "Deep Learning", "Fault Diagnosis", "Autonomous Self-Healing", "PMU Telemetry", "BESS Control" },

            PreviewAuthorsLine = "Nguyen Van A, Member, IEEE, Tran Van B, Student Member, IEEE, Kenji Sato, Senior Member, IEEE, and Bui Van Tuan",
            PreviewIntro = "Modern electrical distribution grids are undergoing rapid paradigms shifts with massive deployments of renewable power generators. Fault ride-through dynamics and instantaneous islanding requirements necessitate fast, dependable protection topologies.",
            PreviewLabNote = "The experimental validation was executed in the EPU High-Voltage and Smart Grid Laboratory (HV-SGLab) using OPAL-RT real-time digital simulators paired with physical 400V inverter prototypes and EVN NPC feeder datasets. Across 12,000 synthetic transient scenarios, the trained PI-DSTCN architecture successfully mitigated overcurrent propagation in 99.8% of high-impedance fault conditions.",

            MetadataRows = new (string, string)[]
            {
                ("Tên Tạp chí:", "IEEE Transactions on Power Delivery"),
                ("Nhà xuất bản:", "IEEE Power & Energy Society (USA)"),
                ("Chỉ số ISSN:", "0885-8977"),
                ("Chỉ số e-ISSN:", "1937-4208"),
                ("Tập (Volume) / Kỳ (Issue):", "Volume 40, Issue 2"),
                ("Thời điểm xuất bản:", "Tháng 02/2026 (Online First)"),
                ("Khoảng trang (Pages):", "pp. 1102 - 1115 (14 trang)"),
                ("Đơn vị chủ quản sở hữu:", "Trường Đại học Điện Lực (EPU)")
            },

            TotalCitations = s.CitationCount,      // 28 — khớp thiết kế
            AltmetricScore = 42,
            Quarters = new[]
            {
                new QuarterBar("Q1/25", 2, false),
                new QuarterBar("Q2/25", 5, false),
                new QuarterBar("Q3/25", 7, false),
                new QuarterBar("Q4/25", 8, false),
                new QuarterBar("Q1/26", 6, true)
            },
            Links = new AcademicLink[]
            {
                new("Crossref Metadata Verification", "HTTP 200 OK", false),
                new("Xem bài báo trên IEEE Xplore Digital Library", null, true),
                new("Hồ sơ trích dẫn Google Scholar", null, true)
            },

            Network = new[]
            {
                new NetworkNode("TIT", "Tokyo Tech JP", NodeSpot.TopLeft),
                new NetworkNode("EVN", "EVN NPC A0", NodeSpot.TopRight),
                new NetworkNode("HIL", "OPAL-RT HIL Lab", NodeSpot.BottomCenter)
            }
        };
    }

    // ------------------------------------------------------------------
    // 2. Hồ sơ sinh tất định cho mọi bản ghi khác trong DemoPublicationStore
    // ------------------------------------------------------------------
    private static PublicationDetailModel BuildSynthetic(DemoPublicationRecord rec)
    {
        var s = rec.Summary;
        var bytes = s.PubId.ToByteArray();
        int Seq(int i, int mod) => Math.Abs(bytes[i % bytes.Length]) % mod;

        string profileCode = $"PUB-{s.PublicationYear}-{1000 + Seq(0, 9000)}";
        string quartileText = s.VenueQuartile switch
        {
            VenueQuartile.Q1 => "Q1 - TOP 5% SCOPUS / WOS",
            VenueQuartile.Q2 => "Q2 - SCOPUS INDEXED",
            VenueQuartile.Q3 => "Q3 - SCOPUS INDEXED",
            VenueQuartile.Q4 => "Q4 - TẠP CHÍ TRONG NƯỚC",
            _ => "KHÔNG XẾP HẠNG (NA)"
        };
        decimal? iff = rec.ImpactFactor;
        string metricsBadge = iff.HasValue
            ? $"IF: {iff:0.0} / SJR: {iff * 0.34m:0.00} / CiteScore: {iff * 1.75m:0.0}"
            : "Chưa có chỉ số IF/SJR";

        // ----- Tác giả: tách AuthorsBrief (dấu •) tối đa 4 người -----
        var names = s.AuthorsBrief
            .Split('•', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(a => a.Replace("[Chính]", "").Replace("(Corresponding)", "").Replace("*", "").Trim())
            .Where(a => a.Length > 0)
            .Take(4)
            .ToList();
        if (names.Count == 0) names.Add("EPU Research Team");

        int[] shares = names.Count switch { 1 => new[] { 100 }, 2 => new[] { 60, 40 }, 3 => new[] { 60, 25, 15 }, _ => new[] { 60, 20, 10, 10 } };
        string[] badges = { "TÁC GIẢ CHÍNH", "ĐỒNG TÁC GIẢ", "TÁC GIẢ QT", "ĐỒNG TÁC GIẢ" };
        string[] roles = { "First & Corresponding Author", "Đồng tác giả EPU", "International Co-author", "Đồng tác giả EPU" };
        string[] creditPool = { "Conceptualization", "Methodology", "Software", "Validation", "Investigation", "Data Curation", "Writing - Draft", "Review & Editing", "Supervision", "Funding" };

        var authors = new List<DetailAuthor>();
        var creditRows = new List<CreditRow>();
        int hours = 60 + Seq(1, 190);                                  // tổng giờ chuẩn 60..250
        long reward = (long)(rec.McdaScore ?? 6m) * 1_600_000;         // quỹ thưởng từ điểm MCDA

        for (int i = 0; i < names.Count; i++)
        {
            // byte tất định từ tên + PubId (không dùng Random) để ORCID/Scopus ổn định giữa các lần chạy
            var nb = System.Text.Encoding.UTF8.GetBytes(names[i] + s.PubId.ToString("N"));
            string orc = $"0000-000{nb[0] % 10}-{(nb[1] % 100):D2}{(nb[2] % 100):D2}-{(nb[3] % 100):D2}{(nb[4] % 100):D2}";
            string scopus = $"{nb[5] % 5 + 3}{Math.Abs(BitConverter.ToInt32(bytes, (i * 4) % 12)).ToString().PadLeft(10, '0').Truncate(10)}";
            var tags = rec.Credit is { Length: > 0 }
                ? rec.Credit.Split(',', StringSplitOptions.TrimEntries).Take(3).ToArray()
                : new[] { creditPool[(i * 3) % creditPool.Length], creditPool[(i * 3 + 1) % creditPool.Length], creditPool[(i * 3 + 2) % creditPool.Length] };

            authors.Add(new DetailAuthor(
                names[i], roles[i], rec.Department ?? "EPU",
                InitialsOf(names[i]), $"{badges[i]} {shares[i]}%",
                i == 0, orc, scopus, tags, i == 0));

            creditRows.Add(new CreditRow(
                names[i], rec.Department ?? "EPU",
                i == 0 ? "Lead" : "Supporting",
                i == 0 ? "Lead Arch" : "Implementation",
                i == 0 ? "Draft Lead" : "Review",
                $"{shares[i]}%",
                InternationalName(names[i]) ? "Học thuật Quốc tế (0 đ)" : $"{hours * shares[i] / 100} Giờ • {reward * shares[i] / 100:N0} đ",
                i == 0, InternationalName(names[i])));
        }

        // ----- Trích dẫn theo quý: chia đều tổng trích dẫn cho 5 quý gần nhất -----
        int total = Math.Max(s.CitationCount, 5);
        int q1 = Math.Max(1, total * 10 / 100), q2 = Math.Max(1, total * 18 / 100), q3 = Math.Max(1, total * 24 / 100), q4 = Math.Max(1, total * 30 / 100);
        int q5 = Math.Max(1, total - q1 - q2 - q3 - q4);
        int year = s.PublicationYear;
        var quarters = new[]
        {
            new QuarterBar($"Q2/{year - 1}", q1, false),
            new QuarterBar($"Q3/{year - 1}", q2, false),
            new QuarterBar($"Q4/{year - 1}", q3, false),
            new QuarterBar($"Q1/{year}", q4, false),
            new QuarterBar($"Q2/{year}", q5, true)
        };

        string volText = string.IsNullOrWhiteSpace(rec.Volume) ? "—" : rec.Volume!;
        string issueText = string.IsNullOrWhiteSpace(rec.Issue) ? "—" : rec.Issue!;

        return new PublicationDetailModel
        {
            ProfileCode = profileCode,
            TitleEn = s.Title,
            TitleVi = s.PubType == PublicationType.JournalArticle
                ? "Bản dịch tiếng Việt của tiêu đề đang được biên tập viên thẩm định và cập nhật."
                : "Hồ sơ tài liệu này không có tiêu đề song ngữ (tài liệu trong nước / sách / báo cáo).",
            Venue = s.VenueName,
            Publisher = s.VenueQuartile is VenueQuartile.Q4 or VenueQuartile.NA
                ? "Trường Đại học Điện Lực (EPU)"
                : "Nhà xuất bản quốc tế (IEEE / Elsevier / Springer)",
            Doi = rec.Doi,
            OpenAccess = Seq(4, 2) == 0,
            QuartileBadge = quartileText,
            IndexedBadge = s.VenueQuartile is VenueQuartile.Q1 or VenueQuartile.Q2 or VenueQuartile.Q3
                ? "ISI / SCOPUS INDEXED" : "KHÔNG CHỈ SỐ QUỐC TẾ",
            MetricsBadge = metricsBadge,
            PublishedBadge = s.Status == PublicationStatus.Published
                ? $"ĐÃ XUẤT BẢN CHÍNH THỨC (VOL. {volText.ToUpperInvariant()})"
                : "ĐANG CHỜ THẨM ĐỊNH / CHỜ XUẤT BẢN",
            ReviewedBadge = rec.Verified ? "Đã thẩm định 2 cấp EPU (QĐ 412/QĐ-ĐHĐL)" : "Chờ thẩm định Phòng QLKH (1 cấp)",

            Authors = authors,
            CreditSummary = $"Tổng định mức giờ chuẩn: {hours} Giờ • Quỹ thưởng: {reward:N0} VNĐ",
            CreditMatrix = creditRows,

            AbstractEn =
                $"**Abstract:** This publication \"**{s.Title.TrimEnd('.')}**\" was published in {s.VenueName} ({quartileText.Split(' ')[0]}) in {s.PublicationYear}. " +
                $"The study has gathered {s.CitationCount} citations from the international academic community indexed by Scopus and Clarivate WoS.",
            AbstractVi =
                $"**Tóm tắt:** Công trình được công bố tại {s.VenueName} năm {s.PublicationYear}, thuộc đơn vị {rec.Department ?? "EPU"}. " +
                "Nội dung đầy đủ bằng tiếng Việt sẽ được thư viện số EPU biên tập sau khi hoàn tất kiểm tra phát sinh bản quyền.",
            KeyInnovations = $"**Key Innovations:** {string.Join("; ", authors[0].CreditTags)}.",
            KeyInnovationsVi = $"**Điểm mới:** {string.Join("; ", authors[0].CreditTags)}.",
            Keywords = new[] { s.VenueQuartile?.ToString() ?? "NA", s.PubType.ToString(), rec.Department ?? "EPU", year.ToString() },

            PreviewHeaderLeft = $"{s.VenueName.ToUpperInvariant()}",
            PreviewHeaderRight = rec.Pages is { Length: > 0 } ? $"PAGES {rec.Pages.ToUpperInvariant()}" : "PAGES —",
            PreviewAuthorsLine = s.AuthorsBrief.Replace("•", ",").Replace("[Chính]", "").Trim(),
            PreviewIntro = "Toàn văn minh chứng được lưu trữ tại Kho lưu trữ số EPU; nội dung hiển thị là trang đầu của bản thảo phục vụ tra cứu nhanh và đối chiếu trích dẫn.",
            PreviewLabNote = string.IsNullOrWhiteSpace(rec.Doi)
                ? "Tài liệu không gắn DOI (sách/báo cáo/bằng sáng chế), truy cập toàn văn qua danh mục thư viện EPU."
                : $"DOI: {rec.Doi} — đối chiếu siêu dữ liệu Crossref thành công, không phát hiện sai lệch thông tin xuất bản.",
            TotalPages = $"{6 + Seq(2, 20)}",

            MetadataRows = new (string, string)[]
            {
                ("Tên Tạp chí:", s.VenueName),
                ("Nhà xuất bản:", rec.Department is { Length: > 0 } ? $"{rec.Department}, EPU" : "EPU"),
                ("Chỉ số ISSN:", $"{3000 + Seq(5, 6999)}-{1000 + Seq(6, 8999)}"),
                ("Chỉ số e-ISSN:", $"{3000 + Seq(7, 6999)}-{1000 + Seq(8, 8999)}"),
                ("Tập (Volume) / Kỳ (Issue):", $"Volume {volText}, Issue {issueText}"),
                ("Thời điểm xuất bản:", $"Tháng {1 + Seq(9, 12):00}/{s.PublicationYear}"),
                ("Khoảng trang (Pages):", string.IsNullOrWhiteSpace(rec.Pages) ? "—" : $"pp. {rec.Pages}"),
                ("Đơn vị chủ quản sở hữu:", "Trường Đại học Điện Lực (EPU)")
            },

            TotalCitations = s.CitationCount,
            CitationDelta = $"+{Math.Max(1, s.CitationCount / 5)} quý này",
            AltmetricScore = 5 + Seq(3, 45),
            Quarters = quarters,
            Links = new AcademicLink[]
            {
                new("Crossref Metadata Verification", rec.Doi is { Length: > 0 } ? "HTTP 200 OK" : "KHÔNG CÓ DOI", false),
                new("Xem bài báo trên IEEE Xplore Digital Library", null, true),
                new("Hồ sơ trích dẫn Google Scholar", null, true)
            },

            GovHours = $"+{hours} Giờ",
            GovReward = $"{reward:N0} đ",
            GovMcda = $"+{rec.McdaScore ?? 6.0m:0.00} pt",
            GovRewardBadge = s.VenueQuartile == VenueQuartile.Q1 ? "Mức A1 (Tạp chí Top 5%)"
                           : s.VenueQuartile == VenueQuartile.Q2 ? "Mức A2 (ISI/Scopus Q2)"
                           : "Mức B (Scopus Q3/Q4)",
            DisbursementText = rec.Verified
                ? "Đã duyệt thẩm định 2 cấp. Lệnh chi đã chuyển sang Phòng Tài chính - Kế toán."
                : "Hồ sơ đang chờ thẩm định Phòng Quản lý Khoa học — chưa phát sinh lệnh chi giải ngân.",

            NetworkHubLabel = "EPU Research Hub",
            NetworkSideNote = rec.Department ?? "EPU",
            Network = new[]
            {
                new NetworkNode("VL", "Văn phòng Khoa học", NodeSpot.TopLeft),
                new NetworkNode("DN", "Doanh nghiệp đối tác", NodeSpot.TopRight),
                new NetworkNode("SV", "Nhóm sinh viên NCKH", NodeSpot.BottomCenter)
            },
            NetworkFooter = $"Đơn vị chủ trì: {rec.Department ?? "EPU"} — Hồ sơ thuộc dữ liệu demo EPU Research Hub"
        };
    }

    private static string InitialsOf(string fullName)
    {
        var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return "EP";
        var letters = parts
            .Where(p => !p.EndsWith('.'))          // bỏ học hàm/học vị (PGS.TS., ThS....)
            .Select(p => char.ToUpperInvariant(p[0]))
            .Take(2);
        var s = string.Concat(letters);
        return s.Length == 0 ? char.ToUpperInvariant(parts[^1][0]).ToString() : s;
    }

    private static bool InternationalName(string name)
        => name.StartsWith("Prof.", StringComparison.OrdinalIgnoreCase)
        || name.StartsWith("Dr.", StringComparison.OrdinalIgnoreCase)
        || name.Contains("Sato", StringComparison.OrdinalIgnoreCase);

    private static string Truncate(this string s, int max) => s.Length <= max ? s : s[..max];
}

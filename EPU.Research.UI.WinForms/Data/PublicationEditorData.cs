using System;
using System.Collections.Generic;
using System.Linq;

namespace EPU.Research.UI.WinForms.Data;

/// <summary>
/// Một dòng tác giả trong bảng CRediT Taxonomy của Màn hình 5.
/// Trường IsExternal = true nghĩa là tác giả ngoài trường (không tính giờ NCKH,
/// không tính tiền thưởng — quy định QĐ 412/ĐHĐL).
/// </summary>
public class AuthorRowModel
{
    public string FullName { get; set; } = "";
    public string? Badge { get; set; }              // "FIRST AUTHOR" | "QUỐC TẾ" | null
    public ColorKind BadgeKind { get; set; } = ColorKind.Primary;
    public string? IdLine { get; set; }             // ORCID / Scopus ID
    public string Affiliation { get; set; } = "";   // Đơn vị công tác
    public string? AffiliationSub { get; set; }     // Khoa đồng hồ / dòng phụ
    public string? StaffCode { get; set; }          // Mã CB / Mã NCS
    public bool Corresponding { get; set; }         // Tác giả liên hệ
    public List<string> CreditRoles { get; set; } = new();
    public double Percent { get; set; }             // Tỷ lệ đóng góp (%)
    public double Hours { get; set; }               // Giờ NCKH quy đổi
    public double Money { get; set; }               // Tiền thưởng phân bổ (VNĐ)
    public bool IsExternal { get; set; }            // Tác giả ngoài EPU

    public string HoursLabel => IsExternal ? "Tác giả ngoài EPU" : $"{Hours:0.0} giờ NCKH";
    public string MoneyLabel => IsExternal ? "Không tính giờ" : $"{Money:N0} đ";
}

/// <summary>Bộ màu badge của tác giả / trạng thái tệp đính kèm.</summary>
public enum ColorKind { Primary, Secondary, Success, Warning, Info }

/// <summary>Tệp minh chứng trong Hồ sơ Verification Dossier.</summary>
public class AttachmentModel
{
    public IconKind Icon { get; set; } = IconKind.Mail;
    public string FileName { get; set; } = "";
    public string MetaLine { get; set; } = "";      // "850 KB • Thư chấp nhận chính thức"
    public string StatusLabel { get; set; } = "";
    public ColorKind StatusKind { get; set; } = ColorKind.Success;
}

/// <summary>Loại icon tệp đính kèm (map sang IconId tại lớp vẽ).</summary>
public enum IconKind { Mail, Book, Draw }

/// <summary>
/// Toàn bộ bản nháp biên soạn ấn phẩm của Màn hình 5 — cấu trúc phẳng, dễ kiểm thử.
/// CompletionRatio được tính từ 4 cụm bắt buộc (Ingestion, Metadata, CRediT, Dossier).
/// </summary>
public class EditorDraftModel
{
    public const string FormVersion = "v3.2.4";

    // ----- Trạng thái hệ thống -----
    public string AutoSavedAt { get; set; } = "10:28:15";
    public int DuplicateTotal { get; set; } = 1842;
    public bool DuplicateOk { get; set; } = true;

    // ----- Dự báo quyền lợi -----
    public string BenefitTier { get; set; } = "Scopus Q1";
    public string BenefitHours { get; set; } = "+250 h";
    public string BenefitMoney { get; set; } = "40.0 Tr";
    public string BenefitMcda { get; set; } = "+18.40";

    // ----- Section 2: Bibliographic Metadata -----
    public string TitleEn { get; set; } = "";
    public string TitleVi { get; set; } = "";
    public string PubType { get; set; } = "Bài báo Tạp chí Quốc tế (Journal Article)";
    public string Journal { get; set; } = "";
    public string Publisher { get; set; } = "";
    public string Indexed { get; set; } = "⯁ Q1 - Scopus / ISI (Top 5% Chuyên ngành)";
    public string Year { get; set; } = "2025";
    public string VolumeIssue { get; set; } = "Vol.4 / No.2";
    public string Pages { get; set; } = "1102 - 1115";
    public string ImpactFactor { get; set; } = "4.8";
    public string CiteScore { get; set; } = "8.4";
    public string Issn { get; set; } = "8885-8977 / 1937-4208";
    public string Doi { get; set; } = "";
    public string Url { get; set; } = "";
    public string Access { get; set; } = "Open Access (CC-BY 4.0)";
    public string AbstractEn { get; set; } = "";
    public string AbstractVi { get; set; } = "";
    public List<string> Keywords { get; set; } = new();

    // ----- Section 3 & 4 -----
    public List<AuthorRowModel> Authors { get; set; } = new();
    public List<AttachmentModel> Attachments { get; set; } = new();

    /// <summary>Tổng tỷ lệ phần trăm đóng góp của mọi tác giả.</summary>
    public double TotalPercent => Authors.Sum(a => a.Percent);

    /// <summary>Tổng giờ NCKH tính nhận (chỉ tác giả trong trường).</summary>
    public double TotalHours => Authors.Where(a => !a.IsExternal).Sum(a => a.Hours);

    /// <summary>Tổng tiền thưởng phân bổ (ngoại trừ tác giả ngoài).</summary>
    public double TotalMoney => Authors.Where(a => !a.IsExternal).Sum(a => a.Money);

    /// <summary>Số cụm bắt buộc đã hoàn chỉnh (4/4 = sẵn sàng nộp).</summary>
    public int CompletedGroups =>
        (DoiFetched ? 1 : 0) +
        (string.IsNullOrWhiteSpace(TitleEn) || string.IsNullOrWhiteSpace(Journal) ? 0 : 1) +
        (Authors.Count > 0 && Math.Abs(TotalPercent - 100.0) < 0.001 ? 1 : 0) +
        (Attachments.Count >= 3 ? 1 : 0);

    /// <summary>DOI đã được trích nạp thành công chưa (cụm bắt buộc số 1).</summary>
    public bool DoiFetched { get; set; }

    public int CompletionPercent => CompletedGroups * 100 / 4;
}

/// <summary>
/// Khởi tạo dữ liệu Màn hình 5 — 100% tất định (không Random) để kiểm thử lặp lại
/// cùng kết quả: tiêu đề/tác giả/bảng CRediT khớp nguyên xi thiết kế Stitch.
/// </summary>
public static class EditorDraftBuilder
{
    public const string DefaultDoi = "10.1199/TPWRD.2025.109283";
    public const string DefaultUrl = "https://ieeexplore.ieee.org/document/10928352";
    public const string DefaultFile = "IEEE_TPWRD_Microgrid_Draft_v2.pdf";

    /// <summary>Mẫu BibTeX demo hiển thị trong vùng dán của nguồn BibTeX/RIS.</summary>
    public const string SampleBibTeX =
        "@article{nguyen2025deep,\n" +
        "  title   = {Deep Learning Framework for Power Grid Fault Diagnosis},\n" +
        "  author  = {Nguyen, Van A. and Tran, Van B. and Sato, Kenji},\n" +
        "  journal = {IEEE Transactions on Power Delivery},\n" +
        "  volume  = {4},\n" +
        "  number  = {2},\n" +
        "  pages   = {1102--1115},\n" +
        "  year    = {2025},\n" +
        "  doi     = {10.1199/TPWRD.2025.109283}\n" +
        "}";

    /// <summary>Bản nháp đầy đủ khớp thiết kế (trạng thái sau khi nạp DOI thành công).</summary>
    public static EditorDraftModel BuildDefault()
    {
        var d = new EditorDraftModel
        {
            TitleEn = "Deep Learning Framework for Power Grid Fault Diagnosis and Autonomous Self-Healing Control in Smart Microgrids",
            TitleVi = "Khung học sâu chẩn đoán sự cố lưới điện và điều khiển tự phục hồi độc lập trong lưới điện vi mô thông minh",
            Journal = "IEEE Transactions on Power Delivery",
            Publisher = "IEEE Power & Energy Society (USA)",
            ImpactFactor = "4.8",
            CiteScore = "8.4",
            Doi = DefaultDoi,
            Url = DefaultUrl,
            DoiFetched = true,
            AbstractEn =
                "This paper presents an integrated fault localization, isolation, and service restoration (FLISR) " +
                "framework powered by deep recurrent spatial-temporal graphs for modern smart microgrids with " +
                "high-penetration distributed energy resources (DERs). Utilizing high-frequency PMU stream data, " +
                "the proposed architecture guarantees autonomous sub-second fault detection under asymmetric " +
                "topology changes. Empirical validations on the IEEE 33-bus benchmark and an experimental " +
                "hardware-in-the-loop microgrid demonstrate a 99.4% fault identification accuracy and a 42% " +
                "reduction in downtime compared to conventional distance relaying algorithms.",
            AbstractVi =
                "Bài báo đề xuất khung FLISR tích hợp (định vị - cô lập - phục hồi sự cố) dựa trên đồ thị không gian - " +
                "thời gian truy hồi sâu cho lưới điện vi mô thông minh với tỷ lệ năng lượng phân tán (DER) cao. " +
                "Khai thác dữ liệu dòng PMU tần số cao, kiến trúc đề xuất bảo đảm phát hiện sự cố tự chủ dưới một giây " +
                "khi topology thay đổi bất đối xứng. Thực nghiệm trên mô hình chuẩn IEEE 33 nút và hệ microgrid " +
                "hardware-in-the-loop cho thấy độ chính xác nhận dạng sự cố 99,4% và giảm 42% thời gian mất điện " +
                "so với rơ-le khoảng cách truyền thống.",
            Keywords = new List<string>
            {
                "Smart Microgrids", "Deep Learning", "Fault Diagnosis",
                "Autonomous Self-Healing", "PMU Telemetry", "BESS Control"
            },
            Authors = new List<AuthorRowModel>
            {
                new()
                {
                    FullName = "PGS.TS. Nguyễn Văn A", Badge = "FIRST AUTHOR", BadgeKind = ColorKind.Primary,
                    IdLine = "ORCID: 0000-0001-8842-109X",
                    Affiliation = "Khoa Hệ thống Điện & Ô tô điện, EPU", StaffCode = "Mã CB: CB201201",
                    Corresponding = true,
                    CreditRoles = new List<string> { "Conceptualization", "Methodology", "Writing - Draft" },
                    Percent = 60, Hours = 150.0, Money = 24_000_000
                },
                new()
                {
                    FullName = "ThS. Trần Văn B",
                    IdLine = "ORCID: 0000-0002-4190-7731",
                    Affiliation = "Bộ môn Thiết bị Điện, Khoa HTĐ, EPU", StaffCode = "Mã CB: NCS2024-05",
                    Corresponding = false,
                    CreditRoles = new List<string> { "Deep Learning Model", "Software Code", "Validation" },
                    Percent = 20, Hours = 50.0, Money = 8_000_000
                },
                new()
                {
                    FullName = "Prof. Kenji Sato", Badge = "QUỐC TẾ", BadgeKind = ColorKind.Info,
                    IdLine = "Scopus ID: 35789123049",
                    Affiliation = "Tokyo Institute of Technology, Japan", AffiliationSub = "Khoa Điện - Điện tử",
                    Corresponding = false,
                    CreditRoles = new List<string> { "Supervision", "Review & Editing" },
                    Percent = 10, IsExternal = true
                },
                new()
                {
                    FullName = "TS. Bùi Văn Tuấn",
                    IdLine = "Scopus ID: 56901844290",
                    Affiliation = "Phòng Quản lý Khoa học & HTQT, EPU", StaffCode = "Mã CB: CB201608",
                    Corresponding = false,
                    CreditRoles = new List<string> { "Funding Acquisition", "Project Admin" },
                    Percent = 10, Hours = 25.0, Money = 4_000_000
                }
            },
            Attachments = new List<AttachmentModel>
            {
                new()
                {
                    Icon = IconKind.Mail, FileName = "Acceptance_Letter_IEEE_TPWRD.pdf",
                    MetaLine = "850 KB • Thư chấp nhận chính thức",
                    StatusLabel = "Đã ký điện tử", StatusKind = ColorKind.Success
                },
                new()
                {
                    Icon = IconKind.Book, FileName = "Fulltext_TPWRD_Microgrid.pdf",
                    MetaLine = "3.4 MB • Bản in chính thức (Published)",
                    StatusLabel = "Bản toàn văn xuất bản", StatusKind = ColorKind.Info
                },
                new()
                {
                    Icon = IconKind.Draw, FileName = "Bien_ban_phan_chia_CRediT_signed.pdf",
                    MetaLine = "1.2 MB • Đầy đủ 4 chữ ký tác giả",
                    StatusLabel = "Biên bản phân bổ", StatusKind = ColorKind.Primary
                }
            }
        };
        return d;
    }

    /// <summary>
    /// Nạp bản nháp từ siêu dữ liệu DOI (Crossref thật hoặc Local Cache — FR-PUB-01):
    /// điền metadata, chia đều tỷ lệ tác giả 100% và chuẩn hóa vai trò CRediT theo 14 vai trò chuẩn.
    /// </summary>
    public static EditorDraftModel FromDoiMetadata(Services.DoiMetadata meta)
    {
        var d = BuildEmpty();
        d.DoiFetched = true;
        d.Doi = meta.Doi;
        d.Url = $"https://doi.org/{meta.Doi}";
        d.TitleEn = meta.Title;
        d.Journal = meta.Journal;
        d.Publisher = meta.Publisher;
        d.Year = meta.Year > 1900 ? meta.Year.ToString() : DateTime.Now.Year.ToString();
        d.VolumeIssue = $"{(string.IsNullOrEmpty(meta.Volume) ? "—" : "Vol." + meta.Volume)} / {(string.IsNullOrEmpty(meta.Issue) ? "—" : "No." + meta.Issue)}";
        d.Pages = string.IsNullOrEmpty(meta.Pages) ? "—" : meta.Pages.Replace("-", " - ");
        d.AbstractEn = meta.Source == "Crossref"
            ? "(Abstract được trích từ Crossref — bấm vào đây để hiệu đính trước khi nộp.)"
            : "";
        d.Keywords = new List<string>();

        var authors = meta.Authors.Length > 0
            ? meta.Authors
            : new[] { "PGS.TS. Nguyễn Văn A" };
        int pct = 100 / authors.Length;
        int rem = 100 - pct * authors.Length;
        var firstRoles = new[] { "Conceptualization", "Methodology", "Writing – original draft" };
        var otherRoles = new[] { "Investigation", "Validation" };
        for (int i = 0; i < authors.Length; i++)
        {
            int p = pct + (i == 0 ? rem : 0);
            d.Authors.Add(new AuthorRowModel
            {
                FullName = authors[i],
                Badge = i == 0 ? "FIRST AUTHOR" : null,
                Percent = p,
                Hours = Math.Round(p * 2.5, 1),
                Money = p * 400_000,
                CreditRoles = (i == 0 ? firstRoles : otherRoles).ToList()
            });
        }
        d.Attachments = BuildDefault().Attachments;
        return d;
    }

    /// <summary>Bản nháp "chưa nạp" — trạng thái ban đầu khi mở form (chưa fetch DOI,
    /// chưa có tiêu đề/tác giả) để mô phỏng luồng người dùng nhập liệu.</summary>
    public static EditorDraftModel BuildEmpty() => new()
    {
        DoiFetched = false,
        TitleEn = "", TitleVi = "", Journal = "", Publisher = "",
        ImpactFactor = "", CiteScore = "", Doi = "", Url = "",
        Keywords = new List<string>(),
        Authors = new List<AuthorRowModel>(),
        Attachments = new List<AttachmentModel>()
    };

    /// <summary>
    /// Bóc tách BibTeX demo (thật) — trả về bản nháp rỗng có điền dữ liệu đọc được
    /// từ chuỗi BibTeX đầu vào. Dùng cho nút "Bóc tách từ BibTeX".
    /// </summary>
    public static EditorDraftModel ParseBibTeX(string bib)
    {
        var d = BuildEmpty();
        if (string.IsNullOrWhiteSpace(bib)) return d;
        d.DoiFetched = true;

        d.TitleEn = Pick(bib, "title") ?? "";
        d.Journal = Pick(bib, "journal") ?? "";
        d.VolumeIssue = $"{(Pick(bib, "volume") is { } v ? "Vol." + v : "—")} / {(Pick(bib, "number") is { } n ? "No." + n : "—")}";
        d.Pages = (Pick(bib, "pages") ?? "—").Replace("--", " - ");
        d.Year = Pick(bib, "year") ?? "";
        d.Doi = Pick(bib, "doi") ?? "";

        // Tác giả: tách dấu " and ", sinh hàng CRediT chia đều 100%
        var authors = (Pick(bib, "author") ?? "")
            .Split(" and ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();
        if (authors.Count == 0) return d;

        int pct = 100 / authors.Count;
        int rem = 100 - pct * authors.Count;
        for (int i = 0; i < authors.Count; i++)
        {
            var parts = authors[i].Split(',', StringSplitOptions.TrimEntries);
            string name = parts.Length > 1 ? $"{parts[1]} {parts[0]}" : authors[i];
            d.Authors.Add(new AuthorRowModel
            {
                FullName = name,
                Badge = i == 0 ? "FIRST AUTHOR" : null,
                Percent = pct + (i == 0 ? rem : 0),
                Hours = (pct + (i == 0 ? rem : 0)) * 2.5,
                Money = (pct + (i == 0 ? rem : 0)) * 400_000,
                CreditRoles = new List<string> { i == 0 ? "Conceptualization" : "Software Code" }
            });
        }
        d.Attachments = BuildDefault().Attachments; // dossier giữ nguyên minh chứng mẫu
        return d;
    }

    /// <summary>Đọc giá trị `key = {...}` đầu tiên tìm thấy trong chuỗi BibTeX.</summary>
    private static string? Pick(string bib, string key)
    {
        int i = bib.IndexOf(key + " ", StringComparison.OrdinalIgnoreCase);
        if (i < 0) i = bib.IndexOf(key + "=", StringComparison.OrdinalIgnoreCase);
        if (i < 0) return null;
        int open = bib.IndexOf('{', i);
        int close = bib.IndexOf('}', open);
        if (open < 0 || close < 0) return null;
        return bib[(open + 1)..close].Trim();
    }
}

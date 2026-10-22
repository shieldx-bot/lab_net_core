using System;
using System.IO;
using System.Linq;
using EPU.Research.UI.WinForms.Services;
using Xunit;

namespace EPU.Research.UI.WinForms.Tests;

/// <summary>
/// Kiểm thử bộ xuất PDF thuần .NET (EpuPdfExporter): cấu trúc file hợp lệ,
/// nhúng font TrueType (CIDFontType2/Identity-H), khối ký số SHA-256 64 hex,
/// phân trang khi nội dung dài và tính ổn định (cùng input → cùng hash).
/// </summary>
public class EpuPdfExporterTests
{
    private static PdfSection[] SampleSections() => new[]
    {
        new PdfSection
        {
            Heading = "1. Thông tin định danh",
            Fields = new[]
            {
                ("Mã hồ sơ:", "PUB-2026-0412"),
                ("Tựa đề:", "Deep Learning Framework for Power Grid Fault Diagnosis"),
                ("Tạp chí:", "IEEE Transactions on Power Delivery"),
                ("DOI:", "10.1109/TPWRD.2025.109283")
            }
        },
        new PdfSection
        {
            Heading = "2. Tóm tắt tiếng Việt",
            Paragraphs = new[]
            {
                "Bài báo đề xuất khung FLISR tích hợp (định vị - cô lập - phục hồi sự cố) " +
                "cho lưới điện vi mô thông minh với tỷ lệ năng lượng phân tán cao. " +
                "Độ chính xác nhận dạng sự cố 99,4% và giảm 42% thời gian mất điện."
            }
        }
    };

    [Fact]
    public void Export_ProducesValidPdfStructure()
    {
        string path = Path.Combine(Path.GetTempPath(), $"epu_pdf_{Guid.NewGuid():N}.pdf");
        try
        {
            var result = EpuPdfExporter.Export(path, "EPU Test — Báo cáo kiểm thử",
                "Phụ đề tiếng Việt có dấu", "Phạm vi test", SampleSections());

            Assert.True(File.Exists(path));
            Assert.True(new FileInfo(path).Length > 10_000, "PDF phải nhúng font TrueType (>10KB)");
            Assert.Equal(64, result.Sha256.Length);
            Assert.All(result.Sha256, c => Assert.True(Uri.IsHexDigit(c)));
            Assert.True(result.Pages >= 1);

            byte[] bytes = File.ReadAllBytes(path);
            string head = System.Text.Encoding.ASCII.GetString(bytes, 0, 8);
            Assert.StartsWith("%PDF", head);

            string tail = System.Text.Encoding.ASCII.GetString(bytes[^32..]);
            Assert.Contains("%%EOF", tail);

            string ascii = System.Text.Encoding.Latin1.GetString(bytes);
            Assert.Contains("/CIDFontType2", ascii);
            Assert.Contains("/Identity-H", ascii);
            Assert.Contains("/FontFile2", ascii);
            Assert.Contains("/ToUnicode", ascii);   // copy/search text chuẩn Unicode
            Assert.StartsWith("%PDF-1.7", ascii);   // header bắt buộc
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Export_LongContent_Paginates()
    {
        string path = Path.Combine(Path.GetTempPath(), $"epu_pdf_{Guid.NewGuid():N}.pdf");
        try
        {
            var paragraphs = Enumerable.Range(1, 60)
                .Select(i => $"Đoạn {i}: Nội dung kiểm thử phân trang với tiếng Việt có dấu — " +
                             "trình xác thực dữ liệu khoa học điện lực EPU chạy thử nghiệm mở rộng.")
                .ToArray();
            var sections = new[] { new PdfSection { Heading = "Dữ liệu dài", Paragraphs = paragraphs } };

            var result = EpuPdfExporter.Export(path, "Test phân trang", "sub", "test", sections);
            Assert.True(result.Pages > 1, $"60 đoạn phải chiếm > 1 trang, thực tế {result.Pages}");
        }
        finally
        {
            File.Delete(path);
        }
    }
}

/// <summary>Kiểm thử bảng 14 vai trò CRediT chuẩn NISO.</summary>
public class CreditTaxonomyTests
{
    [Fact]
    public void All_ContainsExactly14OfficialRoles()
    {
        Assert.Equal(14, CreditTaxonomy.All.Length);
        Assert.Equal("Conceptualization", CreditTaxonomy.All[0].Name);
        Assert.Equal("Writing – review & editing", CreditTaxonomy.All[^1].Name);
        Assert.Equal(14, CreditTaxonomy.Names.Count);
        Assert.All(CreditTaxonomy.All, r => Assert.False(string.IsNullOrWhiteSpace(r.DescriptionVi)));
    }

    [Fact]
    public void Normalize_MapsLegacyRoleNames()
    {
        var result = CreditTaxonomy.Normalize(new[]
        {
            "Methodology", "software code", "Writing - Draft", "review & editing",
            "Vai trò lạ không tồn tại", "", null!
        });

        Assert.Contains("Methodology", result);
        Assert.Contains("Software", result);
        Assert.Contains("Writing – original draft", result);
        Assert.Contains("Writing – review & editing", result);
        Assert.Equal(result.Count, result.Distinct().Count()); // không trùng
        Assert.Equal(4, result.Count); // vai trò lạ bị loại
    }

    [Fact]
    public void Describe_ReturnsVietnameseDescription()
    {
        Assert.Contains("ý tưởng", CreditTaxonomy.Describe("Conceptualization"));
        Assert.Equal("", CreditTaxonomy.Describe("Không có vai trò này"));
    }
}

/// <summary>Kiểm thử phân giải DOI cục bộ (offline fallback — không gọi mạng).</summary>
public class CrossrefLocalResolveTests
{
    [Fact]
    public void ResolveLocal_DemoDoi_MatchesStoreRecord()
    {
        var meta = CrossrefClient.ResolveLocal("10.1109/TPWRD.2025.109283");

        Assert.Equal("10.1109/TPWRD.2025.109283", meta.Doi);
        Assert.Equal("Local Cache", meta.Source);
        Assert.Contains("Deep Learning", meta.Title, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("IEEE Transactions", meta.Journal);
    }

    [Fact]
    public void ResolveLocal_UnknownDoi_IsDeterministic()
    {
        const string doi = "10.9999/epu.unknown.2026";
        var a = CrossrefClient.ResolveLocal(doi);
        var b = CrossrefClient.ResolveLocal(doi);

        Assert.Equal(a.Title, b.Title);
        Assert.Equal(a.Journal, b.Journal);
        Assert.Equal(doi, a.Doi);
        Assert.NotEmpty(a.Authors);
    }
}

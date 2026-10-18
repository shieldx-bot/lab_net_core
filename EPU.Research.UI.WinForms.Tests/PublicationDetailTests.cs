using System;
using System.Linq;
using EPU.Research.UI.WinForms.Controls;
using EPU.Research.UI.WinForms.Data;
using Xunit;

namespace EPU.Research.UI.WinForms.Tests;

/// <summary>
/// Test cho Màn hình 4 — Hồ sơ Ấn phẩm chi tiết:
/// builder dữ liệu chi tiết ( PublicationDetailBuilder) và 3 chuẩn trích dẫn
/// mới bổ sung cho thanh "Trích dẫn nhanh" (IEEE, MLA 9, RIS/EndNote).
/// Các test này thuần logic (không đụng Control) nên chạy được cả trên Windows.
/// </summary>
public class PublicationDetailTests
{
    private static DemoPublicationRecord HeroRecord()
        => DemoPublicationStore.FindRecord(PublicationDetailBuilder.HeroPubId)
        ?? throw new InvalidOperationException("Seed hero record (11111111) phải luôn tồn tại trong DemoPublicationStore");

    // ----------------------------------------------------------------------
    // 1. PublicationDetailBuilder — hồ sơ hero khớp thiết kế screen_04
    // ----------------------------------------------------------------------
    [Fact]
    public void Build_HeroRecord_MatchesDesignContent()
    {
        var model = PublicationDetailBuilder.Build(HeroRecord());

        Assert.Equal("PUB-2026-0412", model.ProfileCode);
        Assert.Equal("IEEE Transactions on Power Delivery", model.Venue);
        Assert.Equal("10.1109/TPWRD.2025.109283", model.Doi);
        Assert.True(model.OpenAccess);
        Assert.Equal(28, model.TotalCitations);
        Assert.Equal(42, model.AltmetricScore);
        Assert.Equal(4, model.Authors.Count);
        Assert.Equal(4, model.CreditMatrix.Count);
        Assert.Equal(5, model.Quarters.Count);

        // Tác giả chính 60% + tác giả liên hệ
        var lead = model.Authors[0];
        Assert.Contains("60%", lead.Badge);
        Assert.True(lead.IsCorresponding);
        Assert.Matches(@"^\d{4}-\d{4}-\d{4}-\d{4}$", lead.Orcid);

        // Bảng CRediT: dòng Lead có 150 giờ, dòng quốc tế 0 đ
        Assert.Contains("Lead", model.CreditMatrix[0].Initiation);
        Assert.Equal("60%", model.CreditMatrix[0].Share);
        Assert.Contains("Học thuật Quốc tế", model.CreditMatrix[2].Reward);

        // Tóm tắt có nhấn mạnh **bold** và từ khóa
        Assert.Contains("**Abstract:**", model.AbstractEn);
        Assert.Contains("99.42%", model.AbstractEn);
        Assert.Equal(6, model.Keywords.Count);
    }

    // ----------------------------------------------------------------------
    // 2. Builder cho bản ghi thường — tất định & đầy đủ trường
    // ----------------------------------------------------------------------
    [Fact]
    public void Build_SecondaryRecord_IsDeterministicAndComplete()
    {
        var rec = DemoPublicationStore.GetAllRecords().First(r => r.Summary.PubId != PublicationDetailBuilder.HeroPubId);

        var a = PublicationDetailBuilder.Build(rec);
        var b = PublicationDetailBuilder.Build(rec);

        // Cùng một PubId → cùng hồ sơ (dựng tất định, không Random)
        Assert.Equal(a.ProfileCode, b.ProfileCode);
        Assert.Equal(a.Authors[0].Orcid, b.Authors[0].Orcid);
        Assert.Equal(a.GovHours, b.GovHours);

        // Đủ dữ liệu hiển thị
        Assert.False(string.IsNullOrWhiteSpace(a.TitleEn));
        Assert.True(a.Authors.Count > 0);
        Assert.Equal(a.Authors.Count, a.CreditMatrix.Count);
        Assert.Equal(8, a.MetadataRows.Count);
        Assert.Equal(5, a.Quarters.Count);
        Assert.Equal(3, a.Links.Count);

        // Tổng tỷ lệ chia thưởng = 100%
        int totalShare = a.CreditMatrix
            .Sum(r => int.Parse(r.Share.TrimEnd('%')));
        Assert.Equal(100, totalShare);
    }

    [Fact]
    public void Build_NullRecord_ThrowsArgumentNullException()
        => Assert.Throws<ArgumentNullException>(() => PublicationDetailBuilder.Build(null!));

    // ----------------------------------------------------------------------
    // 3. Trích dẫn IEEE / MLA 9 / RIS
    // ----------------------------------------------------------------------
    [Fact]
    public void FormatIeee_AbbreviatesGivenNamesAndIncludesVolIssuePages()
    {
        var ieee = CitationFormatter.FormatIeee(
            "Deep Learning Framework for Fault Diagnosis",
            "IEEE Transactions on Power Delivery",
            2026,
            "PGS.TS. Nguyễn Văn A [Chính] • ThS. Trần Văn B",
            volume: "40", issue: "2", pages: "1102–1115",
            doi: "10.1109/TPWRD.2025.109283");

        Assert.StartsWith("V. A. Nguyen, V. B. Tran,", ieee);
        Assert.Contains("\"Deep Learning Framework for Fault Diagnosis,'", ieee);
        Assert.Contains("vol. 40, no. 2, pp. 1102–1115, 2026.", ieee);
        Assert.Contains("doi: 10.1109/TPWRD.2025.109283.", ieee);
    }

    [Fact]
    public void FormatMla_FirstAuthorInvertedThenEtAl()
    {
        var mla = CitationFormatter.FormatMla(
            "Smart Grid Stability Analysis",
            "Applied Energy",
            2025,
            "TS. Trần Minh Tuấn [Chính] • Prof. Kenji Sato",
            volume: "380", pages: "114520");

        Assert.StartsWith("Tran, Minh Tuan, et al.", mla);
        Assert.Contains("\"Smart Grid Stability Analysis.\"", mla);
        Assert.Contains("Applied Energy, vol. 380, 2025, pp. 114520.", mla);
    }

    [Fact]
    public void FormatRis_ContainsCoreTagsAndPageRange()
    {
        var id = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var ris = CitationFormatter.FormatRis(
            id, "Fault Diagnosis", "IEEE Trans Power Deliv", 2026,
            "PGS.TS. Nguyễn Văn A • ThS. Trần Văn B",
            volume: "40", pages: "1102-1115", doi: "10.1109/x");

        Assert.StartsWith("TY  - JOUR", ris);
        Assert.Contains("AU  - Nguyen Van A", ris);
        Assert.Contains("AU  - Tran Van B", ris);
        Assert.Contains("SP  - 1102", ris);
        Assert.Contains("EP  - 1115", ris);
        Assert.Contains("DO  - 10.1109/x", ris);
        Assert.EndsWith("ER  - ", ris);
    }

    // ----------------------------------------------------------------------
    // 4. NavView mở rộng cho Màn hình 4
    // ----------------------------------------------------------------------
    [Fact]
    public void NavView_Detail_HasDedicatedValue()
    {
        Assert.Equal(4, (int)NavView.Detail);
        Assert.NotEqual(NavView.Editor, NavView.Detail);
    }
}

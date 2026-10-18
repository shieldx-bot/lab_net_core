using System;
using System.Linq;
using EPU.Research.UI.WinForms.Data;
using Xunit;

namespace EPU.Research.UI.WinForms.Tests;

/// <summary>
/// Test cho Màn hình 5 — Trình biên soạn Ấn phẩm Khoa học Thông minh
/// (screen_05_publication_smart_editor). Toàn bộ test thuần logic trên
/// EditorDraftModel/EditorDraftBuilder (không đụng Control) nên chạy được
/// cả trên Linux lẫn Windows.
/// </summary>
public class PublicationEditorTests
{
    // ----------------------------------------------------------------------
    // 1. BuildDefault — bản nháp mẫu khớp thiết kế screen_05
    // ----------------------------------------------------------------------
    [Fact]
    public void BuildDefault_MatchesDesignContent()
    {
        var d = EditorDraftBuilder.BuildDefault();

        // Tiêu đề EN nguyên xi thiết kế
        Assert.StartsWith("Deep Learning Framework for Power Grid Fault Diagnosis", d.TitleEn);
        Assert.Equal("IEEE Transactions on Power Delivery", d.Journal);
        Assert.Equal("IEEE Power & Energy Society (USA)", d.Publisher);
        Assert.Equal(EditorDraftBuilder.DefaultDoi, d.Doi);
        Assert.Equal("4.8", d.ImpactFactor);
        Assert.Equal("8.4", d.CiteScore);
        Assert.Equal("2025", d.Year);
        Assert.Equal("8885-8977 / 1937-4208", d.Issn);

        // 6 từ khóa đúng thứ tự
        Assert.Equal(6, d.Keywords.Count);
        Assert.Equal("Smart Microgrids", d.Keywords[0]);
        Assert.Equal("BESS Control", d.Keywords[^1]);

        // 4 tác giả với vai trò CRediT khớp mockup
        Assert.Equal(4, d.Authors.Count);
        Assert.Equal("PGS.TS. Nguyễn Văn A", d.Authors[0].FullName);
        Assert.Equal("FIRST AUTHOR", d.Authors[0].Badge);
        Assert.True(d.Authors[0].Corresponding);
        Assert.Contains("Conceptualization", d.Authors[0].CreditRoles);
        Assert.Equal(60, d.Authors[0].Percent);
        Assert.True(d.Authors[2].IsExternal); // Prof. Kenji Sato — tác giả ngoài EPU

        // 3 tệp minh chứng
        Assert.Equal(3, d.Attachments.Count);
        Assert.Equal("Acceptance_Letter_IEEE_TPWRD.pdf", d.Attachments[0].FileName);
    }

    // ----------------------------------------------------------------------
    // 2. Quy tắc nghiệp vụ QĐ 412 — tổng tỷ lệ, giờ, tiền thưởng
    // ----------------------------------------------------------------------
    [Fact]
    public void Totals_Percent100_Hours225_Money36M()
    {
        var d = EditorDraftBuilder.BuildDefault();

        Assert.Equal(100.0, d.TotalPercent, 1);      // tổng tỷ lệ = 100%
        Assert.Equal(225.0, d.TotalHours, 1);        // 150 + 50 + 25 (ngoại trừ tác giả ngoài)
        Assert.Equal(36_000_000, d.TotalMoney, 0);   // 24 + 8 + 4 triệu
    }

    [Fact]
    public void CompletedGroups_FullDraft_Is4_And_Percent100()
    {
        var d = EditorDraftBuilder.BuildDefault();

        Assert.Equal(4, d.CompletedGroups);
        Assert.Equal(100, d.CompletionPercent);
        Assert.True(d.DoiFetched);
    }

    [Fact]
    public void CompletedGroups_EmptyDraft_Is0()
    {
        var d = EditorDraftBuilder.BuildEmpty();

        Assert.Equal(0, d.CompletedGroups);
        Assert.Equal(0, d.CompletionPercent);
        Assert.False(d.DoiFetched);
        Assert.Empty(d.Authors);
    }

    // ----------------------------------------------------------------------
    // 3. Tác giả ngoài EPU — không tính giờ/thưởng
    // ----------------------------------------------------------------------
    [Fact]
    public void ExternalAuthor_NoHoursNoMoney()
    {
        var external = EditorDraftBuilder.BuildDefault().Authors.First(a => a.IsExternal);

        Assert.Equal("Tác giả ngoài EPU", external.HoursLabel);
        Assert.Equal("Không tính giờ", external.MoneyLabel);
        Assert.Equal(0, external.Hours);
        Assert.Equal(0, external.Money);
    }

    // ----------------------------------------------------------------------
    // 4. ParseBibTeX — bóc tách thật từ chuỗi BibTeX
    // ----------------------------------------------------------------------
    [Fact]
    public void ParseBibTeX_ExtractsMetadata_And_SplitsPercent()
    {
        var d = EditorDraftBuilder.ParseBibTeX(EditorDraftBuilder.SampleBibTeX);

        Assert.True(d.DoiFetched);
        Assert.Contains("Deep Learning Framework", d.TitleEn);
        Assert.Equal("IEEE Transactions on Power Delivery", d.Journal);
        Assert.Equal("10.1199/TPWRD.2025.109283", d.Doi);
        Assert.Equal("2025", d.Year);
        Assert.Equal("1102 - 1115", d.Pages);
        Assert.Contains("Vol.4", d.VolumeIssue);

        // 3 tác giả: 34/33/33 (dư 1 cho First Author)
        Assert.Equal(3, d.Authors.Count);
        Assert.Equal(34, d.Authors[0].Percent);
        Assert.Equal(33, d.Authors[1].Percent);
        Assert.Equal(33, d.Authors[2].Percent);
        Assert.Equal("FIRST AUTHOR", d.Authors[0].Badge);
        Assert.Equal(100, d.Authors.Sum(a => a.Percent));

        // Tên "Nguyen, Van A." → "Van A. Nguyen"
        Assert.Contains("Van A. Nguyen", d.Authors[0].FullName);
    }

    [Fact]
    public void ParseBibTeX_EmptyInput_ReturnsEmptyDraft()
    {
        var d = EditorDraftBuilder.ParseBibTeX("   ");

        Assert.False(d.DoiFetched);
        Assert.Empty(d.Authors);
        Assert.Equal("", d.TitleEn);
    }

    // ----------------------------------------------------------------------
    // 5. Tất định (determinism) — 2 lần build ra cùng kết quả
    // ----------------------------------------------------------------------
    [Fact]
    public void BuildDefault_IsDeterministic()
    {
        var a = EditorDraftBuilder.BuildDefault();
        var b = EditorDraftBuilder.BuildDefault();

        Assert.Equal(a.TitleEn, b.TitleEn);
        Assert.Equal(a.TotalHours, b.TotalHours);
        Assert.Equal(a.TotalMoney, b.TotalMoney);
        Assert.Equal(
            string.Join("|", a.Authors.Select(x => $"{x.FullName}#{x.Percent}#{x.Hours}")),
            string.Join("|", b.Authors.Select(x => $"{x.FullName}#{x.Percent}#{x.Hours}")));
    }

    // ----------------------------------------------------------------------
    // 6. Tương tác bảng CRediT — gỡ/tác giả ngoài giữ nguyên tính toàn vẹn
    // ----------------------------------------------------------------------
    [Fact]
    public void RemoveExternal_KeepsInternalsUnchanged()
    {
        var d = EditorDraftBuilder.BuildDefault();
        var beforeHours = d.TotalHours;
        var beforeMoney = d.TotalMoney;

        var external = d.Authors.First(a => a.IsExternal);
        d.Authors.Remove(external);

        Assert.Equal(90.0, d.TotalPercent, 1);           // mất 10% của tác giả ngoài
        Assert.Equal(beforeHours, d.TotalHours, 1);      // giờ EPU không đổi
        Assert.Equal(beforeMoney, d.TotalMoney, 0);      // thưởng không đổi
        Assert.Equal(3, d.Authors.Count);
    }
}

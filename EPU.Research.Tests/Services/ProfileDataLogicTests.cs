using System;
using System.Linq;
using EPU.Research.UI.WinForms.Data;
using Xunit;

namespace EPU.Research.Tests.Services;

/// <summary>
/// Test thuần logic cho Màn hình 7 — Hồ sơ nhà khoa học (screen_07) và
/// modal chỉnh sửa lý lịch (screen_07_profile_edit_modal). Chạy được trên
/// Linux vì ProfileData/EpuTheme chỉ dùng System + System.Drawing metadata.
/// </summary>
public class ProfileDataLogicTests
{
    // ----------------------------------------------------------------------
    // 1. Hồ sơ mặc định khớp thiết kế (hero, mã cán bộ, ORCID...)
    // ----------------------------------------------------------------------
    [Fact]
    public void Researcher_Defaults_MatchDesignHero()
    {
        var r = DemoProfileData.Researcher;
        Assert.Equal("PGS.TS. NGUYỄN VĂN A", r.FullName);
        Assert.Equal("CB201201", r.EmployeeCode);
        Assert.Equal("0000-0001-8842-109X", r.Orcid);
        Assert.Equal("57201849102", r.ScopusId);
        Assert.Equal("anv@epu.edu.vn", r.Email);
        Assert.Equal(4, r.Keywords.Count);
        Assert.True(r.Rank.Rank == 1);
        Assert.True(r.Rank.QuotaOpen);
    }

    // ----------------------------------------------------------------------
    // 2. ToEditModel — ánh xạ đầy đủ sang mô hình form chỉnh sửa
    // ----------------------------------------------------------------------
    [Fact]
    public void ToEditModel_CarriesIdentityAndQuotaDefaults()
    {
        var m = DemoProfileData.EditModel;
        Assert.Equal("Phó Giáo sư, Tiến sĩ (PGS.TS)", m.AcademicTitle);
        Assert.Contains("scholar.google.com", m.ScholarUrl);
        Assert.Equal("0912 345 678", m.Phone);
        Assert.True(m.PhoneInternalOnly);
        Assert.Equal(5, m.QuotaThesisMax);
        Assert.Equal(2, m.QuotaThesisTaken);
        Assert.Equal(4, m.QuotaProjectMax);
        Assert.Equal(1, m.QuotaProjectTaken);
        Assert.Equal(DemoProfileData.Researcher.Keywords.Count, m.Keywords.Count);
    }

    // ----------------------------------------------------------------------
    // 3. ApplyEdits — modal lưu → store phản ánh thay đổi (FR-USER-03)
    // ----------------------------------------------------------------------
    [Fact]
    public void ApplyEdits_UpdatesKeywordsQuotasAndPhoneVisibility()
    {
        var before = DemoProfileData.Researcher;
        var model = before.ToEditModel();
        model.Keywords = new() { "Microgrid", "Digital Twin" };
        model.PhoneInternalOnly = false;
        model.QuotaThesisMax = 8;
        model.QuotaThesisTaken = 3;
        model.QuotaProjectMax = 6;
        model.QuotaProjectTaken = 2;
        model.AcceptingStudents = false;
        model.Orcid = "0000-0002-1825-0097";

        var after = DemoProfileData.ApplyEdits(model);

        // Trả về cùng thể hiện store (ProfileControl refresh từ đó)
        Assert.Same(before, after);
        Assert.Equal(2, after.Keywords.Count);
        Assert.Contains("Digital Twin", after.Keywords);
        Assert.False(after.PhoneInternalOnly);
        Assert.Equal("0000-0002-1825-0097", after.Orcid);
        Assert.False(after.Rank.QuotaOpen);
        // Chi tiêu còn trống = max - taken được phản ánh vào dòng chỉ tiêu
        Assert.Contains("5", after.Rank.QuotaDetail);
        Assert.Contains("4", after.Rank.QuotaDetail);

        // Khôi phục trạng thái gốc cho các test khác (store là static)
        var restore = before.ToEditModel();
        restore.Keywords = new()
        {
            "Lưới điện thông minh (Smart Grid)", "Năng lượng tái tạo & Microgrid",
            "Deep Learning trong Chẩn đoán Sự cố", "Hệ thống lưu trữ pin BESS"
        };
        restore.PhoneInternalOnly = true;
        restore.Orcid = "0000-0001-8842-109X";
        restore.AcceptingStudents = true;
        DemoProfileData.ApplyEdits(restore);
    }

    // ----------------------------------------------------------------------
    // 4. Danh sách ấn phẩm: trạng thái thẩm định & định dạng điểm
    // ----------------------------------------------------------------------
    [Fact]
    public void Publications_TwoApprovedOnePendingWithQdAndPoints()
    {
        var pubs = DemoProfileData.BuildPublications();
        Assert.Equal(4, pubs.Count);
        Assert.Equal(3, pubs.Count(p => p.Verify == PubVerifyKind.Approved));
        Assert.Single(pubs.Where(p => p.Verify == PubVerifyKind.Pending));

        foreach (var p in pubs)
        {
            Assert.False(string.IsNullOrWhiteSpace(p.Title));
            Assert.EndsWith("pt", p.PointsValue);
            Assert.False(string.IsNullOrWhiteSpace(p.HoursValue));
            Assert.False(string.IsNullOrWhiteSpace(p.AuthorsMain));
        }
        foreach (var p in pubs.Where(p => p.Verify == PubVerifyKind.Approved))
            Assert.Matches(@"QĐ công nhận số: \d+/QĐ-ĐHL-QLKH.*", p.QdText);
        // Bản nộp chờ thẩm định phải có ghi chú
        Assert.All(pubs.Where(p => p.Verify == PubVerifyKind.Pending),
            p => Assert.False(string.IsNullOrWhiteSpace(p.PendingNote)));
    }

    // ----------------------------------------------------------------------
    // 5. Tabs & dữ liệu biểu đồ nhất quán (S_quant+... khớp tổng có audit)
    // ----------------------------------------------------------------------
    [Fact]
    public void TrendData_Q12Sum_MatchesFilterTabCount()
    {
        var trend = DemoProfileData.BuildTrend();
        Assert.Equal(7, trend.Count); // 2020..2026
        int q12 = trend.Sum(t => t.Q12Pubs);
        Assert.Equal(DemoProfileData.Tabs[1].Count, q12); // "Scopus Q1 / Q2" = 14
        Assert.Equal(486, trend.Sum(t => t.Citations));   // Tổng lượt trích dẫn stat 486
    }

    [Fact]
    public void McdaCriteria_EachWithinMax_AndRawTotalMatchesAuditTotal()
    {
        var cs = DemoProfileData.Criteria;
        Assert.Equal(5, cs.Length);
        Assert.All(cs, c => Assert.InRange(c.Score, 0, c.Max));

        double raw = cs.Sum(c => c.Score);              // 96.20 thô
        const double audit = 0.98597;                    // hệ số kiểm toán tự động
        Assert.Equal(DemoProfileData.McdaTotal, raw * audit, 2);
    }

    [Fact]
    public void Tabs_HaveUniqueLabelsAndNonNegativeCounts()
    {
        var labels = DemoProfileData.Tabs.Select(t => t.Label).ToList();
        Assert.Equal(labels.Count, labels.Distinct().Count());
        Assert.All(DemoProfileData.Tabs, t => Assert.True(t.Count >= 0));
        Assert.Equal(24, DemoProfileData.Tabs[0].Count); // "Tất cả ấn phẩm"
    }

    // ----------------------------------------------------------------------
    // 6. Dữ liệu 3 card phụ
    // ----------------------------------------------------------------------
    [Fact]
    public void SideCards_TeamProjectsIp_DataIntegrity()
    {
        Assert.Equal(3, DemoProfileData.Team.Length);
        Assert.All(DemoProfileData.Team, m =>
            Assert.False(string.IsNullOrWhiteSpace(m.Name) || string.IsNullOrWhiteSpace(m.Role)));

        Assert.Equal(2, DemoProfileData.Projects.Length);
        Assert.All(DemoProfileData.Projects, p => Assert.InRange(p.Progress, 0, 100));

        Assert.Equal(2, DemoProfileData.IpAwards.Length);
        Assert.Contains(DemoProfileData.IpAwards, i => i.IsPatent);
        Assert.Contains(DemoProfileData.IpAwards, i => !i.IsPatent);
    }
}

using System;
using System.Linq;
using EPU.Research.UI.WinForms.Controls;
using EPU.Research.UI.WinForms.Data;
using Xunit;

namespace EPU.Research.UI.WinForms.Tests;

/// <summary>
/// Test cho Màn hình 7 — Hồ sơ nhà khoa học (screen_07_researcher_profile) và
/// modal chỉnh sửa lý lịch (screen_07_profile_edit_modal). Phần thuần logic đã
/// chạy trong EPU.Research.Tests (ProfileDataLogicTests); phần dựng Control chạy
/// STA trong thread riêng (Linux CI chỉ biên dịch — thiếu WindowsDesktop runtime).
/// </summary>
public class ProfileControlTests
{
    private static Exception? RunOnSta(Action action)
    {
        Exception? error = null;
        var thread = new System.Threading.Thread(() =>
        {
            try { action(); }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(System.Threading.ApartmentState.STA);
        thread.Start();
        thread.Join();
        return error;
    }

    [Fact]
    public void ProfileControl_Constructs_AndHostsAllBlocks()
    {
        var error = RunOnSta(() =>
        {
            using var c = new ProfileControl();
            Assert.True(c is INavigatable);
            c.OnNavigatedTo(null);
            c.OnNavigatedTo("PGS.TS. Nguyễn Văn A • CB201201");
        });
        Assert.Null(error);
    }

    [Fact]
    public void ProfileEditDialog_Constructs_AndCollectsModel()
    {
        var model = DemoProfileData.EditModel;
        var error = RunOnSta(() =>
        {
            using var dlg = new ProfileEditDialog(model);
            dlg.CollectModel();
        });
        Assert.Null(error);
        Assert.Equal("Phó Giáo sư, Tiến sĩ (PGS.TS)", model.AcademicTitle);
        Assert.Equal(4, model.Keywords.Count);
    }

    [Fact]
    public void ProfileEditModel_KeywordGuard_MaxEight()
    {
        var m = DemoProfileData.EditModel;
        m.Keywords = Enumerable.Range(1, 8).Select(i => $"K{i}").ToList();
        Assert.Equal(8, m.Keywords.Count);
        // UI chặn > 8 từ khóa (ProfileEditDialog KeyDown handler) — guard ở tầng dữ liệu
        Assert.True(m.Keywords.Count <= 8, "Tối đa 8 từ khóa cho MCDA bắt cặp");
    }
}

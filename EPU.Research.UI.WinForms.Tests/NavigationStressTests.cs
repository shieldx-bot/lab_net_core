using System;
using System.Drawing;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows.Forms;
using EPU.Research.UI.WinForms;
using EPU.Research.UI.WinForms.Controls;
using EPU.Research.UI.WinForms.Data;
using EPU.Research.UI.WinForms.Forms;
using Xunit;

namespace EPU.Research.UI.WinForms.Tests;

[Collection("NavigationStressSequential")]
public class NavigationStressTests : IDisposable
{
    public NavigationStressTests()
    {
        AppSession.Services = null;
        AppSession.CurrentUser = null;
        AppSession.Gateway = null;
    }

    public void Dispose()
    {
        AppSession.Services = null;
        AppSession.CurrentUser = null;
        AppSession.Gateway = null;
    }

    private static void RunOnSta(Action action)
    {
        Exception? caught = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                caught = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (caught is not null)
        {
            ExceptionDispatchInfo.Capture(caught).Throw();
        }
    }

    // =========================================================================
    // 1. CRITICAL BUG DEMONSTRATION: PublicationCard / HomeForm Construction
    // =========================================================================

    [Fact]
    public void HomeForm_Constructor_Succeeds_WithoutNullReferenceException()
    {
        RunOnSta(() =>
        {
            using var home = new HomeForm();
            Assert.NotNull(home);
            _ = home.Handle; // Guarantees complete layout and OnResize pass
        });
    }

    [Fact]
    public void PublicationCard_ConstructorAndResize_DoesNotThrowNullReferenceException()
    {
        RunOnSta(() =>
        {
            var item = DemoHomeData.Publications[0];
            using var card = new PublicationCard(item);
            _ = card.Handle;
            card.Size = new Size(600, 220);
            Assert.Equal(220, card.Height);
        });
    }

    // =========================================================================
    // 2. BOUNDARY PARAMETERS TO INavigatable VIEWS
    // =========================================================================

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("<script>alert('xss')</script>")]
    [InlineData("<>&\"'\r\n\t\0")]
    [InlineData("!@#$%^&*()_+=-`~[]{}|;:,./?")]
    public void PublicationSearchControl_OnNavigatedTo_BoundaryStrings_HandlesSafely(string? parameter)
    {
        RunOnSta(() =>
        {
            using var control = new PublicationSearchControl();
            _ = control.Handle;

            control.OnNavigatedTo(parameter);
            control.OnNavigatedFrom();

            var lblField = typeof(PublicationSearchControl).GetField("_lblParam", BindingFlags.NonPublic | BindingFlags.Instance);
            var lblParam = lblField?.GetValue(control) as Label;
            Assert.NotNull(lblParam);
            Assert.NotNull(lblParam.Text);
        });
    }

    [Fact]
    public void PublicationSearchControl_OnNavigatedTo_VeryLongString_HandlesWithoutCrash()
    {
        RunOnSta(() =>
        {
            using var control = new PublicationSearchControl();
            _ = control.Handle;

            string longParam = new string('Z', 10000);
            control.OnNavigatedTo(longParam);

            var lblField = typeof(PublicationSearchControl).GetField("_lblParam", BindingFlags.NonPublic | BindingFlags.Instance);
            var lblParam = lblField?.GetValue(control) as Label;
            Assert.NotNull(lblParam);
            Assert.Contains(longParam, lblParam.Text);
        });
    }

    [Fact]
    public void RankingControl_OnNavigatedTo_BoundaryParameters_HandlesSafely()
    {
        RunOnSta(() =>
        {
            using var control = new RankingControl();
            _ = control.Handle;

            control.OnNavigatedTo(null);
            control.OnNavigatedTo("");
            control.OnNavigatedTo(new string('Q', 5000));
            control.OnNavigatedTo(Guid.NewGuid());
            control.OnNavigatedFrom();
        });
    }

    [Fact]
    public void PublicationEditorControl_OnNavigatedTo_BoundaryParameters_HandlesSafely()
    {
        RunOnSta(() =>
        {
            using var control = new PublicationEditorControl();
            _ = control.Handle;

            control.OnNavigatedTo(null);
            control.OnNavigatedTo("");
            control.OnNavigatedTo("10.1109/TPWRS.2024.123456");
            control.OnNavigatedTo("<script>test</script>");
            control.OnNavigatedTo(new object());
            control.OnNavigatedFrom();
        });
    }

    // =========================================================================
    // 3. SIDENAV OUT-OF-RANGE INDEX SELECTION
    // =========================================================================

    [Theory]
    [InlineData(-1)]
    [InlineData(-999)]
    [InlineData(6)] // SideNav.Items có tối đa 6 mục (0..5)
    [InlineData(14)]
    [InlineData(100)]
    public void SideNav_SelectIndex_OutOfRange_DoesNotCrashAndLeavesSelectedUnchanged(int outOfRangeIndex)
    {
        RunOnSta(() =>
        {
            SideNav.ConfigureForRole(true); // menu đầy đủ, không phụ thuộc test HomeForm chạy trước
            var nav = new SideNav();
            _ = nav.Handle;

            int initialSelected = nav.Selected; // defaults to 0

            // 1. triggerEvent = false
            nav.SelectIndex(outOfRangeIndex, triggerEvent: false);
            Assert.Equal(initialSelected, nav.Selected);

            // 2. triggerEvent = true
            bool eventFired = false;
            nav.Navigate += _ => eventFired = true;
            nav.SelectIndex(outOfRangeIndex, triggerEvent: true);
            Assert.Equal(initialSelected, nav.Selected);
            Assert.False(eventFired, "Navigate event must NOT fire for out-of-range index");

            // 3. SelectItem shortcut
            nav.SelectItem(outOfRangeIndex);
            Assert.Equal(initialSelected, nav.Selected);
        });
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void SideNav_SelectIndex_ValidRange_UpdatesSelectedAndFiresEvent(int validIndex)
    {
        RunOnSta(() =>
        {
            SideNav.ConfigureForRole(true); // menu đầy đủ, không phụ thuộc test HomeForm chạy trước
            var nav = new SideNav();
            _ = nav.Handle;

            // First select a different index to ensure transition
            nav.SelectIndex(validIndex == 0 ? 1 : 0, triggerEvent: false);

            int receivedIndex = -1;
            nav.Navigate += idx => receivedIndex = idx;

            nav.SelectIndex(validIndex, triggerEvent: true);
            Assert.Equal(validIndex, nav.Selected);
            Assert.Equal(validIndex, receivedIndex);
        });
    }

    [Fact]
    public void SideNav_Items_IsStaticArray_MutatesGlobalStateAcrossInstances()
    {
        RunOnSta(() =>
        {
            var nav1 = new SideNav();
            var nav2 = new SideNav();
            _ = nav1.Handle;
            _ = nav2.Handle;

            // Select index 2 on nav1
            nav1.SelectIndex(2, triggerEvent: false);
            Assert.True(SideNav.Items[2].Active);

            // Now nav2's shared Items[2] is marked active even though nav2.Selected is still 0!
            Assert.Equal(0, nav2.Selected);
            Assert.True(SideNav.Items[2].Active, "Static array Items is mutated globally across instances");

            // Reset back to 0
            nav1.SelectIndex(0, triggerEvent: false);
        });
    }

    // =========================================================================
    // 4. TOPBAR EVENT WIRING & SEARCH SUBMITTED
    // =========================================================================

    [Fact]
    public void TopBar_SearchSubmitted_FiresWithTrimmedQuery()
    {
        RunOnSta(() =>
        {
            var topBar = new TopBar();
            _ = topBar.Handle;

            string? submittedQuery = null;
            topBar.SearchSubmitted += q => submittedQuery = q;

            // Find internal _searchBox
            var searchBoxField = typeof(TopBar).GetField("_searchBox", BindingFlags.NonPublic | BindingFlags.Instance);
            var searchBox = searchBoxField?.GetValue(topBar) as TextBox;
            Assert.NotNull(searchBox);

            searchBox.Text = "  AI Machine Learning  ";

            // Trigger Enter KeyDown
            var onKeyDownMethod = typeof(Control).GetMethod("OnKeyDown", BindingFlags.NonPublic | BindingFlags.Instance);
            onKeyDownMethod?.Invoke(searchBox, new object[] { new KeyEventArgs(Keys.Enter) });

            Assert.Equal("AI Machine Learning", submittedQuery);
        });
    }

    [Fact]
    public void HeroBanner_SearchSubmitted_FiresWithTrimmedQuery()
    {
        RunOnSta(() =>
        {
            var hero = new HeroBanner();
            _ = hero.Handle;

            string? submittedQuery = null;
            hero.SearchSubmitted += q => submittedQuery = q;

            var searchBoxField = typeof(HeroBanner).GetField("_searchBox", BindingFlags.NonPublic | BindingFlags.Instance);
            var searchBox = searchBoxField?.GetValue(hero) as TextBox;
            Assert.NotNull(searchBox);

            searchBox.Text = "  Power System Optimization  ";

            var onKeyDownMethod = typeof(Control).GetMethod("OnKeyDown", BindingFlags.NonPublic | BindingFlags.Instance);
            onKeyDownMethod?.Invoke(searchBox, new object[] { new KeyEventArgs(Keys.Enter) });

            Assert.Equal("Power System Optimization", submittedQuery);
        });
    }

    [Fact]
    public void HomeForm_DockingOrder_ContentHostHasBoundedViewportNotZeroZero()
    {
        RunOnSta(() =>
        {
            using var home = new HomeForm();
            home.ClientSize = new Size(1200, 800);
            home.PerformLayout();

            var contentHostField = typeof(HomeForm).GetField("_contentHost", BindingFlags.NonPublic | BindingFlags.Instance);
            var contentHost = contentHostField?.GetValue(home) as Control;
            Assert.NotNull(contentHost);

            var topBarField = typeof(HomeForm).GetField("_topBar", BindingFlags.NonPublic | BindingFlags.Instance);
            var topBar = topBarField?.GetValue(home) as Control;
            Assert.NotNull(topBar);

            var statusField = typeof(HomeForm).GetField("_status", BindingFlags.NonPublic | BindingFlags.Instance);
            var status = statusField?.GetValue(home) as Control;
            Assert.NotNull(status);

            // Verify contentHost does not take (0, 0)
            Assert.Equal(248, contentHost.Left);
            Assert.Equal(topBar.Height, contentHost.Top);
            Assert.Equal(1200 - 248, contentHost.Width);
            Assert.Equal(800 - topBar.Height - status.Height, contentHost.Height);
        });
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-100)]
    [InlineData(13)]
    [InlineData(999)]
    public void HomeForm_SideNavNavigate_OutOfRange_DoesNotThrowIndexOutOfRangeException(int invalidIndex)
    {
        RunOnSta(() =>
        {
            using var home = new HomeForm();
            _ = home.Handle;
            var navField = typeof(HomeForm).GetField("_nav", BindingFlags.NonPublic | BindingFlags.Instance);
            var nav = navField?.GetValue(home) as SideNav;
            Assert.NotNull(nav);

            var eventField = typeof(SideNav).GetField("Navigate", BindingFlags.NonPublic | BindingFlags.Instance);
            var action = eventField?.GetValue(nav) as Action<int>;
            Assert.NotNull(action);

            // Invoking out-of-range index must not throw IndexOutOfRangeException
            action(invalidIndex);
        });
    }

    [Fact]
    public void SideNav_SectionHeaders_MaintainAtLeast28pxSeparation_WithoutOverlap()
    {
        RunOnSta(() =>
        {
            SideNav.ConfigureForRole(true); // menu đầy đủ, không phụ thuộc test HomeForm chạy trước
            var nav = new SideNav();
            _ = nav.Handle;

            var item3 = GetPrivateItemRect(nav, 3);
            var item4 = GetPrivateItemRect(nav, 4);
            var item5 = GetPrivateItemRect(nav, 5);

            // Section 2 Header is placed at item4.Y - 24 with height 16
            var headerSection2 = new Rectangle(item4.X + 10, item4.Y - 24, item4.Width, 16);
            // Section 3 Header is placed at item5.Y - 24 with height 16
            var headerSection3 = new Rectangle(item5.X + 10, item5.Y - 24, item5.Width, 16);

            // 1. Assert NO overlap between headers and items
            Assert.False(item3.IntersectsWith(headerSection2), "Section 2 Header must not overlap Item 3");
            Assert.False(item4.IntersectsWith(headerSection2), "Section 2 Header must not overlap Item 4");
            Assert.False(item4.IntersectsWith(headerSection3), "Section 3 Header must not overlap Item 4");
            Assert.False(item5.IntersectsWith(headerSection3), "Section 3 Header must not overlap Item 5");

            // 2. Assert vertical separation >= 28px from preceding items
            int separation1 = headerSection2.Top - item3.Bottom;
            int separation2 = headerSection3.Top - item4.Bottom;

            Assert.True(separation1 >= 28, $"Separation above Section 2 must be >= 28px (actual: {separation1}px)");
            Assert.True(separation2 >= 28, $"Separation above Section 3 must be >= 28px (actual: {separation2}px)");

            // 3. Assert vertical separation >= 8px to succeeding items
            Assert.True(item4.Top - headerSection2.Bottom >= 8, "Margin below Section 2 must be >= 8px");
            Assert.True(item5.Top - headerSection3.Bottom >= 8, "Margin below Section 3 must be >= 8px");
        });
    }

    [Fact]
    public void HomeForm_SwitchView_SameViewDifferentParameter_UpdatesStatusHint()
    {
        RunOnSta(() =>
        {
            using var home = new HomeForm();
            _ = home.Handle;

            home.SwitchView(NavView.Search, "Query1");
            var statusField = typeof(HomeForm).GetField("_status", BindingFlags.NonPublic | BindingFlags.Instance);
            var status = statusField?.GetValue(home) as StatusBar;
            Assert.NotNull(status);

            var hintField = typeof(StatusBar).GetField("_hint", BindingFlags.NonPublic | BindingFlags.Instance);
            string? hint1 = hintField?.GetValue(status) as string;
            Assert.Contains("Query1", hint1);

            home.SwitchView(NavView.Search, "Query2");
            string? hint2 = hintField?.GetValue(status) as string;
            Assert.Contains("Query2", hint2);
        });
    }

    private static Rectangle GetPrivateItemRect(SideNav nav, int index)
    {
        var method = typeof(SideNav).GetMethod("ItemRect", BindingFlags.NonPublic | BindingFlags.Instance);
        return (Rectangle)method!.Invoke(nav, new object[] { index })!;
    }
}

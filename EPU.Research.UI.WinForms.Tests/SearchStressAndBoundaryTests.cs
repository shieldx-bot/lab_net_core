using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using EPU.Research.Application.DTOs;
using EPU.Research.Application.Services;
using EPU.Research.Domain.Enums;
using EPU.Research.UI.WinForms.Controls;
using EPU.Research.UI.WinForms.Theme;
using Moq;
using Xunit;

namespace EPU.Research.UI.WinForms.Tests;

[Collection("NavigationStressSequential")]
public class SearchStressAndBoundaryTests : IDisposable
{
    public SearchStressAndBoundaryTests()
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
            var ctx = new WindowsFormsSynchronizationContext();
            SynchronizationContext.SetSynchronizationContext(ctx);
            try
            {
                action();
            }
            catch (Exception ex)
            {
                caught = ex;
            }
            finally
            {
                SynchronizationContext.SetSynchronizationContext(null);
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

    private static void PumpUntil(Task task, int timeoutMs = 5000)
    {
        var sw = Stopwatch.StartNew();
        while (!task.IsCompleted && sw.ElapsedMilliseconds < timeoutMs)
        {
            System.Windows.Forms.Application.DoEvents();
            Thread.Sleep(5);
        }
        if (!task.IsCompleted)
            throw new TimeoutException($"Task did not complete within {timeoutMs}ms");
        task.GetAwaiter().GetResult();
    }

    // =========================================================================
    // 1. Rapid search triggering and cancellation
    // =========================================================================

    [Fact]
    public void RapidSearchTriggering_HammeringEnter_DoesNotThrowOrCorruptState()
    {
        RunOnSta(() =>
        {
            using var control = new PublicationSearchControl();

            // Simulate rapid triggering (hammering search / Enter 30 times)
            for (int i = 0; i < 30; i++)
            {
                control.FilterRail.Keyword = $"Query_{i}";
                var task = control.ExecuteSearchAsync(1);
                Assert.NotNull(task);
            }

            // Finally execute search and pump
            var finalTask = control.ExecuteSearchAsync(1);
            PumpUntil(finalTask);

            Assert.False(control.IsLoading);
            Assert.True(control.TotalCount >= 0);
        });
    }

    [Fact]
    public void RapidSearchTriggering_WithSlowAsyncService_CancelsInFlightAndCompletesLast()
    {
        RunOnSta(() =>
        {
            var mockService = new Mock<IPublicationService>();
            var cancelCount = 0;

            mockService.Setup(s => s.SearchAsync(
                It.IsAny<Guid?>(),
                It.IsAny<PublicationSearchFilter>(),
                It.IsAny<CancellationToken>()))
                .Returns<Guid?, PublicationSearchFilter, CancellationToken>(async (actorId, filter, ct) =>
                {
                    try
                    {
                        await Task.Delay(50, ct);
                        return new PagedResult<PublicationSummaryDto>(new List<PublicationSummaryDto>(), 1, 20, 0);
                    }
                    catch (OperationCanceledException)
                    {
                        Interlocked.Increment(ref cancelCount);
                        throw;
                    }
                });

            using var control = new PublicationSearchControl(mockService.Object);

            // Fire rapid requests
            var tasks = new List<Task>();
            for (int i = 0; i < 4; i++)
            {
                control.FilterRail.Keyword = $"Query_{i}";
                tasks.Add(control.ExecuteSearchAsync(1));
            }

            // Pump messages until all tasks settle
            foreach (var t in tasks)
            {
                try { PumpUntil(t, 2000); } catch { }
            }

            // Assert that earlier requests were cancelled
            Assert.True(cancelCount >= 1, $"Expected at least 1 cancellation, got {cancelCount}");
            Assert.False(control.IsLoading);
        });
    }

    // =========================================================================
    // 2. Edge case keywords
    // =========================================================================

    [Theory]
    [InlineData("")]
    [InlineData("   \t\r\n   ")]
    [InlineData("<script>alert('xss')</script>")]
    [InlineData("' OR 1=1 --")]
    [InlineData("&%#@!/?[]{}()^~$*+=\\|:;\"'<>,.")]
    [InlineData("Nghiên cứu khoa học & công nghệ 100% ⚡ Đại học Điện Lực")]
    public void EdgeCaseKeywords_DemoPublicationStore_HandlesSafely(string keyword)
    {
        var filter = new PublicationSearchFilter(Keyword: keyword);
        var result = DemoPublicationStore.Search(filter);

        Assert.NotNull(result);
        Assert.True(result.TotalCount >= 0);
        Assert.NotNull(result.Items);
    }

    [Fact]
    public void EdgeCaseKeywords_VeryLongString_1500Chars_DoesNotCrashStoreOrControl()
    {
        string longKeyword = new string('A', 1500);

        var filter = new PublicationSearchFilter(Keyword: longKeyword);
        var result = DemoPublicationStore.Search(filter);

        Assert.NotNull(result);
        Assert.Equal(0, result.TotalCount);

        RunOnSta(() =>
        {
            using var control = new PublicationSearchControl();
            control.FilterRail.Keyword = longKeyword;
            var task = control.ExecuteSearchAsync(1);
            PumpUntil(task);

            Assert.Equal(0, control.TotalCount);
            Assert.False(control.IsLoading);
        });
    }

    // =========================================================================
    // 3. Year range boundaries
    // =========================================================================

    [Fact]
    public void YearRange_YearFromGreaterThanYearTo_ReturnsZeroResultsWithoutCrashing()
    {
        var filter = new PublicationSearchFilter(YearFrom: 2026, YearTo: 2020);
        var result = DemoPublicationStore.Search(filter);

        Assert.NotNull(result);
        Assert.Equal(0, result.TotalCount);
        Assert.Empty(result.Items);
    }

    [Fact]
    public void YearRange_NegativeOrFarFutureYear_FiltersSafely()
    {
        // Far future year (2050-2060) -> 0 results
        var futureFilter = new PublicationSearchFilter(YearFrom: 2050, YearTo: 2060);
        var futureResult = DemoPublicationStore.Search(futureFilter);
        Assert.Equal(0, futureResult.TotalCount);

        // Negative year (-100 to 0) -> 0 results
        var negativeFilter = new PublicationSearchFilter(YearFrom: -100, YearTo: 0);
        var negativeResult = DemoPublicationStore.Search(negativeFilter);
        Assert.Equal(0, negativeResult.TotalCount);

        // Far past to far future (1800 to 2100) -> returns all records
        var broadFilter = new PublicationSearchFilter(YearFrom: 1800, YearTo: 2100);
        var broadResult = DemoPublicationStore.Search(broadFilter);
        Assert.Equal(DemoPublicationStore.GetAllRecords().Count, broadResult.TotalCount);
    }

    [Fact]
    public void YearRange_RemoveFacet_DiscrepancyBetweenActiveFilterCountAndChips()
    {
        RunOnSta(() =>
        {
            using var rail = new FacetedFilterRail();

            // Default state: YearFrom=2020, YearTo=2026.
            // ActiveFilterCount ignores 2020-2026 (treats as default). ActiveCount = 4.
            Assert.Equal(4, rail.GetCriteria().ActiveFilterCount);

            // When user removes the Year filter chip, RemoveFacet("year") sets years to 1990 - 2026
            rail.RemoveFacet("year");
            var criteria = rail.GetCriteria();
            Assert.Equal(1990, criteria.YearFrom);
            Assert.Equal(2026, criteria.YearTo);

            // BUG IDENTIFIED: Removing a facet INCREASES ActiveFilterCount from 4 to 5
            // because ActiveFilterCount expects (2020, 2026) as baseline, while RemoveFacet resets to (1990, 2026)!
            Assert.Equal(5, criteria.ActiveFilterCount);
        });
    }

    // =========================================================================
    // 4. Pagination edge cases
    // =========================================================================

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public void Pagination_NegativeOrZeroPage_ClampedToOne(int invalidPage)
    {
        var filter = new PublicationSearchFilter(Page: invalidPage, PageSize: 20);
        var result = DemoPublicationStore.Search(filter);

        Assert.Equal(1, result.Page);
        Assert.True(result.Items.Count > 0);
    }

    [Fact]
    public void Pagination_PageGreaterThanTotalPages_ReturnsEmptyItems()
    {
        // Tổng số bản ghi demo (13 gốc + 72 sinh tự động), pageSize = 20 -> 5 trang.
        // Requesting page 999
        var filter = new PublicationSearchFilter(Page: 999, PageSize: 20);
        var result = DemoPublicationStore.Search(filter);

        Assert.Equal(999, result.Page);
        Assert.Equal(DemoPublicationStore.GetAllRecords().Count, result.TotalCount);
        Assert.Empty(result.Items);
    }

    [Fact]
    public void PaginationStripControl_TotalCountZero_InitializesProperly()
    {
        RunOnSta(() =>
        {
            using var pagination = new PaginationStripControl();

            // Update to empty state
            pagination.UpdateState(currentPage: 1, totalPages: 0, totalCount: 0, pageSize: 20);

            // Record label
            var lblInfo = pagination.Controls.OfType<Label>().FirstOrDefault(l => l.Text.Contains("Hiển thị"));
            Assert.NotNull(lblInfo);
            Assert.Equal("Hiển thị 0 - 0 trong tổng số 0 kết quả (Trang 1/1)", lblInfo.Text);
        });
    }

    [Fact]
    public void PaginationStripControl_CurrentPageExceedsTotalPages_ProducesInvertedRecordRange()
    {
        RunOnSta(() =>
        {
            using var pagination = new PaginationStripControl();

            // Calling UpdateState where currentPage (5) > totalPages (2)
            pagination.UpdateState(currentPage: 5, totalPages: 2, totalCount: 30, pageSize: 20);

            var lblInfo = pagination.Controls.OfType<Label>().FirstOrDefault(l => l.Text.Contains("Hiển thị"));
            Assert.NotNull(lblInfo);

            // BUG IDENTIFIED: "Hiển thị 81 - 30 trong tổng số 30 kết quả (Trang 5/2)"
            // from (81) is greater than to (30)!
            Assert.Contains("Hiển thị 81 - 30", lblInfo.Text);
            Assert.Contains("Trang 5/2", lblInfo.Text);
        });
    }

    // =========================================================================
    // 5. Jump to page boundary conditions
    // =========================================================================

    [Fact]
    public void JumpToPage_NonNumericOrOutOfRange_IgnoredSafely()
    {
        RunOnSta(() =>
        {
            using var pagination = new PaginationStripControl();
            pagination.UpdateState(currentPage: 1, totalPages: 3, totalCount: 50, pageSize: 20);

            int pageEventFired = 0;
            pagination.PageChanged += (s, p) => pageEventFired = p;

            var txtJump = pagination.Controls.OfType<TextBox>().FirstOrDefault();
            Assert.NotNull(txtJump);

            var doJumpMethod = typeof(PaginationStripControl).GetMethod("DoJump", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(doJumpMethod);

            // Non-numeric jump
            txtJump.Text = "abc";
            doJumpMethod.Invoke(pagination, null);
            Assert.Equal(0, pageEventFired);

            // Out-of-bounds jump (9999)
            txtJump.Text = "9999";
            doJumpMethod.Invoke(pagination, null);
            Assert.Equal(0, pageEventFired);
            Assert.Equal("1", txtJump.Text); // resets to current page

            // Negative jump (-5)
            txtJump.Text = "-5";
            doJumpMethod.Invoke(pagination, null);
            Assert.Equal(0, pageEventFired);
            Assert.Equal("1", txtJump.Text);

            // Valid jump to page 2
            txtJump.Text = "2";
            doJumpMethod.Invoke(pagination, null);
            Assert.Equal(2, pageEventFired);
        });
    }
}

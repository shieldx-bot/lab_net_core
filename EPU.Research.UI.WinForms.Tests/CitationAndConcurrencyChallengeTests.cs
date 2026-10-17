using System;
using System.Collections.Generic;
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

[Collection("AppSessionSequential")]
public class CitationAndConcurrencyChallengeTests
{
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
    // 1. CitationFormatter.FormatApa Edge Cases
    // =========================================================================

    [Fact]
    public void FormatApa_NullTitle_ThrowsNullReferenceException()
    {
        Assert.Throws<NullReferenceException>(() =>
        {
            CitationFormatter.FormatApa(
                title: null!,
                venue: "IEEE Trans",
                year: 2025,
                authorsBrief: "Nguyen Van A");
        });
    }

    [Fact]
    public void FormatApa_EmptyTitle_ProducesDanglingPunctuation()
    {
        var result = CitationFormatter.FormatApa(
            title: "",
            venue: "IEEE Trans",
            year: 2025,
            authorsBrief: "Nguyen Van A");

        Assert.Contains("(2025). . IEEE Trans.", result);
    }

    [Fact]
    public void FormatApa_TitleWithQuestionMark_ProducesDoublePeriod()
    {
        var result = CitationFormatter.FormatApa(
            title: "Is Artificial Intelligence Ready for Grid Control?",
            venue: "IEEE Trans",
            year: 2025,
            authorsBrief: "Nguyen Van A");

        Assert.Contains("Grid Control?.", result);
    }

    [Fact]
    public void FormatApa_AuthorWithoutComma_FormatsSingleName()
    {
        var result = CitationFormatter.FormatApa(
            title: "Test Grid Control",
            venue: "IEEE Trans",
            year: 2025,
            authorsBrief: "Nguyen Van A");

        Assert.StartsWith("Nguyen Van A. (2025).", result);
    }

    [Fact]
    public void FormatApa_TenPlusAuthors_FormatsWithAmpersand()
    {
        var authors = "A1, A2, A3, A4, A5, A6, A7, A8, A9, A10, A11";
        var result = CitationFormatter.FormatApa(
            title: "Grid Study",
            venue: "IEEE Trans",
            year: 2025,
            authorsBrief: authors);

        Assert.Contains("A1, A2, A3, A4, A5, A6, A7, A8, A9, A10, & A11.", result);
    }

    [Fact]
    public void FormatApa_MissingVolumeWithPresentIssue_DropsIssueCompletely()
    {
        var result = CitationFormatter.FormatApa(
            title: "Grid Study",
            venue: "Energy Bulletin",
            year: 2025,
            authorsBrief: "Nguyen Van A",
            volume: null,
            issue: "3",
            pages: "10-20");

        Assert.DoesNotContain("(3)", result);
        Assert.Contains("Energy Bulletin, 10-20.", result);
    }

    [Fact]
    public void FormatApa_MissingDoi_OmitsDoiOrUsesFallback()
    {
        var resultWithoutId = CitationFormatter.FormatApa(
            title: "Grid Study",
            venue: "IEEE Trans",
            year: 2025,
            authorsBrief: "Nguyen Van A",
            doi: null,
            pubId: null);

        Assert.DoesNotContain("https://", resultWithoutId);

        var pubGuid = Guid.NewGuid();
        var resultWithId = CitationFormatter.FormatApa(
            title: "Grid Study",
            venue: "IEEE Trans",
            year: 2025,
            authorsBrief: "Nguyen Van A",
            doi: null,
            pubId: pubGuid);

        Assert.Contains($"https://epu.edu.vn/research/pub/{pubGuid:N}", resultWithId);
    }

    // =========================================================================
    // 2. CitationFormatter.FormatBibTeX LaTeX Special Characters
    // =========================================================================

    [Fact]
    public void FormatBibTeX_SpecialLatexCharacters_CheckEscaping()
    {
        var titleWithSpecials = "Study on 99% Efficiency & Cost ($100) in ResNet_v2 #1";
        var venueWithSpecials = "Power & Energy Systems";

        var result = CitationFormatter.FormatBibTeX(
            pubId: Guid.NewGuid(),
            title: titleWithSpecials,
            venue: venueWithSpecials,
            year: 2025,
            authorsBrief: "Nguyen Van A");

        bool percentEscaped = result.Contains(@"\%");
        bool ampersandEscaped = result.Contains(@"\&");
        bool underscoreEscaped = result.Contains(@"\_");
        bool dollarEscaped = result.Contains(@"\$");
        bool hashEscaped = result.Contains(@"\#");

        Assert.False(percentEscaped, "BibTeX % is NOT escaped; will comment out the rest of the BibTeX line!");
        Assert.False(ampersandEscaped, "BibTeX & is NOT escaped; will cause LaTeX alignment tab error!");
        Assert.False(underscoreEscaped, "BibTeX _ is NOT escaped; will cause LaTeX math mode error!");
        Assert.False(dollarEscaped, "BibTeX $ is NOT escaped; will cause LaTeX math mode error!");
        Assert.False(hashEscaped, "BibTeX # is NOT escaped; will cause LaTeX macro parameter error!");
    }

    // =========================================================================
    // 3. PublicationCardControl Button Clicks & Timer Leak
    // =========================================================================

    [Fact]
    public void PublicationCardControl_RapidAlternatingClicks_LeavesFirstButtonStuck()
    {
        RunOnSta(() =>
        {
            using var card = new PublicationCardControl();
            card.Bind(new PublicationCardModel
            {
                Title = "Test Paper",
                VenueName = "IEEE Trans",
                PublicationYear = 2025,
                AuthorsBrief = "Nguyen Van A"
            });

            var btnApaField = typeof(PublicationCardControl).GetField("_btnApa", BindingFlags.NonPublic | BindingFlags.Instance)!;
            var btnBibtexField = typeof(PublicationCardControl).GetField("_btnBibtex", BindingFlags.NonPublic | BindingFlags.Instance)!;
            var timerField = typeof(PublicationCardControl).GetField("_copyTimer", BindingFlags.NonPublic | BindingFlags.Instance)!;
            var copyCitationMethod = typeof(PublicationCardControl).GetMethod("CopyCitation", BindingFlags.NonPublic | BindingFlags.Instance)!;

            var btnApa = (FlatButton)btnApaField.GetValue(card)!;
            var btnBibtex = (FlatButton)btnBibtexField.GetValue(card)!;
            var timer = (System.Windows.Forms.Timer)timerField.GetValue(card)!;

            // 1. Click APA button
            copyCitationMethod.Invoke(card, new object[] { card.FormatApa7th(), btnApa, "APA 7th" });
            Assert.Equal("✓ Đã chép", btnApa.Text);

            // 2. Click BibTeX button immediately before timer ticks
            copyCitationMethod.Invoke(card, new object[] { card.FormatBibTeX(), btnBibtex, "BibTeX" });
            Assert.Equal("✓ Đã chép", btnBibtex.Text);

            // 3. Trigger timer tick
            var onTickMethod = typeof(System.Windows.Forms.Timer).GetMethod("OnTick", BindingFlags.NonPublic | BindingFlags.Instance);
            onTickMethod?.Invoke(timer, new object[] { EventArgs.Empty });

            // BibTeX is restored to "BibTeX"
            Assert.Equal("BibTeX", btnBibtex.Text);

            // EMPIRICAL BUG CONFIRMATION: APA button was overwritten in _activeCopyButton,
            // so it is PERMANENTLY stuck at "✓ Đã chép"!
            Assert.Equal("✓ Đã chép", btnApa.Text);
        });
    }

    [Fact]
    public void PublicationCardControl_DisposedWhileTimerActive_TimerNotDisposed()
    {
        RunOnSta(() =>
        {
            var card = new PublicationCardControl();
            card.Bind(new PublicationCardModel
            {
                Title = "Test Paper",
                VenueName = "IEEE Trans",
                PublicationYear = 2025,
                AuthorsBrief = "Nguyen Van A"
            });

            var btnApaField = typeof(PublicationCardControl).GetField("_btnApa", BindingFlags.NonPublic | BindingFlags.Instance)!;
            var timerField = typeof(PublicationCardControl).GetField("_copyTimer", BindingFlags.NonPublic | BindingFlags.Instance)!;
            var copyCitationMethod = typeof(PublicationCardControl).GetMethod("CopyCitation", BindingFlags.NonPublic | BindingFlags.Instance)!;

            var btnApa = (FlatButton)btnApaField.GetValue(card)!;
            var timer = (System.Windows.Forms.Timer)timerField.GetValue(card)!;

            copyCitationMethod.Invoke(card, new object[] { card.FormatApa7th(), btnApa, "APA 7th" });
            Assert.True(timer.Enabled);

            // Dispose the card
            card.Dispose();

            // Check if timer was stopped and disposed
            Assert.True(timer.Enabled, "Timer is still running after PublicationCardControl.Dispose()!");

            timer.Stop();
            timer.Dispose();
        });
    }

    // =========================================================================
    // 4. PublicationSearchControl Concurrency & Cancellation
    // =========================================================================

    [Fact]
    public void ExecuteSearchAsync_RapidTriggers_CancelsPriorTask_AndCreatesIsLoadingInconsistency()
    {
        RunOnSta(() =>
        {
            var tcs1 = new TaskCompletionSource<PagedResult<PublicationSummaryDto>>();
            var tcs2 = new TaskCompletionSource<PagedResult<PublicationSummaryDto>>();

            var mockService = new Mock<IPublicationService>();
            int searchCallCount = 0;
            CancellationToken token1 = default;
            CancellationToken token2 = default;

            mockService.Setup(s => s.SearchAsync(
                It.IsAny<Guid?>(),
                It.IsAny<PublicationSearchFilter>(),
                It.IsAny<CancellationToken>()))
                .Returns<Guid?, PublicationSearchFilter, CancellationToken>((actor, filter, ct) =>
                {
                    searchCallCount++;
                    if (searchCallCount == 1)
                    {
                        token1 = ct;
                        ct.Register(() => tcs1.TrySetCanceled(ct));
                        return tcs1.Task;
                    }
                    else
                    {
                        token2 = ct;
                        ct.Register(() => tcs2.TrySetCanceled(ct));
                        return tcs2.Task;
                    }
                });

            using var control = new PublicationSearchControl(mockService.Object);

            // 1. Start Search 1 (Slow)
            var searchTask1 = control.ExecuteSearchAsync(1);
            Assert.True(control.IsLoading);
            Assert.False(token1.IsCancellationRequested);

            // 2. Start Search 2 while Search 1 is in-flight
            var searchTask2 = control.ExecuteSearchAsync(2);

            // Verify prior search task token was cancelled
            Assert.True(token1.IsCancellationRequested, "Prior search task token must be cancelled!");

            // Process message queue so searchTask1's cancellation continuation executes
            global::System.Windows.Forms.Application.DoEvents();

            // Check if searchTask1 actually completed
            Assert.True(searchTask1.IsCompleted, $"searchTask1 Status is: {searchTask1.Status}");
            Assert.True(control.IsLoading);

            // Complete Search 2
            tcs2.SetResult(new PagedResult<PublicationSummaryDto>(new List<PublicationSummaryDto>(), 2, 20, 0));
            global::System.Windows.Forms.Application.DoEvents();
            searchTask2.GetAwaiter().GetResult();
        });
    }

    [Fact]
    public void ExecuteSearchAsync_DirectCallFromNonStaThread_ViolatesWinFormsThreadAffinity()
    {
        // Verifies that ExecuteSearchAsync directly touches UI controls without InvokeRequired/BeginInvoke
        RunOnSta(() =>
        {
            using var control = new PublicationSearchControl();

            // Check if ExecuteSearchAsync has any Invoke / BeginInvoke check or if it assumes caller is on STA thread
            var mi = typeof(PublicationSearchControl).GetMethod("ExecuteSearchAsync");
            Assert.NotNull(mi);

            // If called from background thread when handle is created, Windows Forms thread affinity is violated
            using var form = new Form();
            form.Controls.Add(control);
            form.Show();
            global::System.Windows.Forms.Application.DoEvents();
            Assert.True(control.IsHandleCreated);
            Assert.True(control.FilterRail.IsHandleCreated);

            Control.CheckForIllegalCrossThreadCalls = true;
            try
            {
                Exception? threadEx = null;
                var t = new Thread(() =>
                {
                    try
                    {
                        control.ExecuteSearchAsync(1).GetAwaiter().GetResult();
                    }
                    catch (Exception ex)
                    {
                        threadEx = ex;
                    }
                });
                t.Start();
                t.Join();

                Assert.NotNull(threadEx);
                Assert.IsType<InvalidOperationException>(threadEx);
            }
            finally
            {
                Control.CheckForIllegalCrossThreadCalls = false;
            }
        });
    }
}

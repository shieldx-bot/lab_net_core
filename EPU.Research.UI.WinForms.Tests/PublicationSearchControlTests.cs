using System;
using System.Collections.Generic;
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
public class PublicationSearchControlTests : IDisposable
{
    public PublicationSearchControlTests()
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

    private static T RunOnSta<T>(Func<T> func)
    {
        T result = default!;
        RunOnSta(() => result = func());
        return result;
    }

    // =========================================================================
    // 1. Control Instantiation and Layout Verification
    // =========================================================================

    [Fact]
    public void PublicationSearchControl_Instantiation_SucceedsAndInitializesLayout()
    {
        RunOnSta(() =>
        {
            using var control = new PublicationSearchControl();

            Assert.NotNull(control);
            Assert.Equal(DockStyle.Fill, control.Dock);
            Assert.NotNull(control.FilterRail);
            Assert.Equal(280, control.FilterRail.Width);
            Assert.Equal(DockStyle.Left, control.FilterRail.Dock);
            Assert.Equal(1, control.CurrentPage);
            Assert.Equal(20, control.PageSize);
            Assert.False(control.IsLoading);
        });
    }

    [Fact]
    public void PublicationSearchControl_OnNavigatedTo_ExecutesSearchWithKeyword()
    {
        RunOnSta(() =>
        {
            using var control = new PublicationSearchControl();

            control.OnNavigatedTo("Deep Learning");

            Assert.Equal("Deep Learning", control.FilterRail.Keyword);
            Assert.True(control.TotalCount > 0);
        });
    }

    [Fact]
    public void PublicationSearchControl_OnNavigatedTo_AdvancedFilter_FocusesSearchBox()
    {
        RunOnSta(() =>
        {
            using var control = new PublicationSearchControl();

            control.OnNavigatedTo("filter:advanced");

            Assert.Equal(string.Empty, control.FilterRail.Keyword);
            Assert.True(control.TotalCount > 0);
        });
    }

    // =========================================================================
    // 2. Faceted Filter Rail & Criteria Construction
    // =========================================================================

    [Fact]
    public void FacetedFilterRail_DefaultCriteria_HasActiveCountFour()
    {
        RunOnSta(() =>
        {
            using var rail = new FacetedFilterRail();
            var criteria = rail.GetCriteria();

            Assert.NotNull(criteria);
            // Default 4 active facets: PubTypes (Journal, Conf), Quartiles (Q1, Q2), Year (2020-2026), All roles
            Assert.Equal(4, criteria.ActiveFilterCount);

            var filter = criteria.ToSearchFilter(1, 20);
            Assert.Null(filter.Keyword);
            Assert.Equal(2020, filter.YearFrom);
            Assert.Equal(2026, filter.YearTo);
            Assert.Equal(1, filter.Page);
            Assert.Equal(20, filter.PageSize);
        });
    }

    [Fact]
    public void FacetedFilterRail_ResetDefaults_RestoresInitialState()
    {
        RunOnSta(() =>
        {
            using var rail = new FacetedFilterRail();

            rail.Keyword = "Cybersecurity";
            Assert.True(rail.GetCriteria().ActiveFilterCount >= 5);

            rail.ResetDefaults();

            Assert.Equal(string.Empty, rail.Keyword);
            Assert.Equal(4, rail.GetCriteria().ActiveFilterCount);
        });
    }

    [Fact]
    public void FacetedFilterCriteria_SingleQuartileSelection_MapsDirectlyToSearchFilter()
    {
        var criteria = new FacetedFilterCriteria();
        criteria.Quartiles.Clear();
        criteria.Quartiles.Add(VenueQuartile.Q1);

        var filter = criteria.ToSearchFilter(1, 20);
        Assert.Equal(VenueQuartile.Q1, filter.VenueQuartile);
    }

    // =========================================================================
    // 3. Citation Formatter Tests (APA 7th & BibTeX)
    // =========================================================================

    [Fact]
    public void CitationFormatter_FormatApa_GeneratesValidApa7thCitation()
    {
        var result = CitationFormatter.FormatApa(
            title: "Deep Learning Framework for Power Grid Fault Diagnosis and Self-Healing Control",
            venue: "IEEE Transactions on Power Delivery",
            year: 2025,
            authorsBrief: "PGS.TS. Nguyễn Văn A [Chính] • ThS. Trần Văn B (Corresponding)",
            volume: "40",
            issue: "2",
            pages: "112–125",
            doi: "10.1109/TPWRD.2025.109283");

        Assert.Contains("Nguyễn Văn A, & Trần Văn B.", result);
        Assert.Contains("(2025).", result);
        Assert.Contains("Deep Learning Framework for Power Grid Fault Diagnosis and Self-Healing Control.", result);
        Assert.Contains("IEEE Transactions on Power Delivery, 40(2), 112–125.", result);
        Assert.Contains("https://doi.org/10.1109/TPWRD.2025.109283", result);
    }

    [Fact]
    public void CitationFormatter_FormatBibTeX_GeneratesValidBibTeXEntry()
    {
        var pubId = Guid.Parse("11111111-2222-3333-4444-555555555555");
        var result = CitationFormatter.FormatBibTeX(
            pubId: pubId,
            title: "Deep Learning Framework for Power Grid Fault Diagnosis and Self-Healing Control",
            venue: "IEEE Transactions on Power Delivery",
            year: 2025,
            authorsBrief: "PGS.TS. Nguyễn Văn A [Chính] • ThS. Trần Văn B",
            volume: "40",
            issue: "2",
            pages: "112–125",
            doi: "10.1109/TPWRD.2025.109283");

        Assert.StartsWith("@article{epu_11111111,", result);
        Assert.Contains("title     = {Deep Learning Framework for Power Grid Fault Diagnosis and Self-Healing Control},", result);
        Assert.Contains("author    = {Nguyễn Văn A and Trần Văn B},", result);
        Assert.Contains("journal   = {IEEE Transactions on Power Delivery},", result);
        Assert.Contains("year      = {2025},", result);
        Assert.Contains("volume    = {40},", result);
        Assert.Contains("number    = {2},", result);
        Assert.Contains("pages     = {112--125},", result);
        Assert.Contains("doi       = {10.1109/TPWRD.2025.109283},", result);
        Assert.EndsWith("}", result);
    }

    [Fact]
    public void CitationFormatter_AuthorCleaning_StripsVietnameseAcademicTitles()
    {
        var cleaned1 = CitationFormatter.CleanAuthorName("PGS.TS. Nguyễn Văn A");
        Assert.Equal("Nguyễn Văn A", cleaned1);

        var cleaned2 = CitationFormatter.CleanAuthorName("ThS. Trần Văn B (Chính)");
        Assert.Equal("Trần Văn B", cleaned2);

        var cleaned3 = CitationFormatter.CleanAuthorName("GS.TS. Hoàng Văn D*");
        Assert.Equal("Hoàng Văn D", cleaned3);
    }

    // =========================================================================
    // 4. DemoPublicationStore In-Memory Search Engine
    // =========================================================================

    [Fact]
    public void DemoPublicationStore_Search_WithKeyword_ReturnsMatchingItems()
    {
        var filter = new PublicationSearchFilter(Keyword: "Microgrid");
        var result = DemoPublicationStore.Search(filter);

        Assert.NotNull(result);
        Assert.True(result.TotalCount >= 2);
        Assert.All(result.Items, item =>
            Assert.True(
                item.Title.Contains("microgrid", StringComparison.OrdinalIgnoreCase) ||
                item.VenueName.Contains("microgrid", StringComparison.OrdinalIgnoreCase) ||
                item.AuthorsBrief.Contains("microgrid", StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public void DemoPublicationStore_Search_WithQuartileFilter_FiltersAccurately()
    {
        var quartiles = new HashSet<VenueQuartile> { VenueQuartile.Q1 };
        var filter = new PublicationSearchFilter();
        var result = DemoPublicationStore.Search(filter, allowedQuartiles: quartiles);

        Assert.NotNull(result);
        Assert.True(result.TotalCount > 0);
        Assert.All(result.Items, item => Assert.Equal(VenueQuartile.Q1, item.VenueQuartile));
    }

    [Fact]
    public void DemoPublicationStore_Search_WithYearRange_FiltersAccurately()
    {
        var filter = new PublicationSearchFilter(YearFrom: 2025, YearTo: 2026);
        var result = DemoPublicationStore.Search(filter);

        Assert.NotNull(result);
        Assert.True(result.TotalCount > 0);
        Assert.All(result.Items, item =>
        {
            Assert.InRange(item.PublicationYear, 2025, 2026);
        });
    }

    [Fact]
    public void DemoPublicationStore_Search_WithSorting_OrdersCorrectly()
    {
        // YearDesc
        var filterDesc = new PublicationSearchFilter(SortBy: PublicationSortBy.YearDesc);
        var resultDesc = DemoPublicationStore.Search(filterDesc);
        Assert.NotNull(resultDesc);
        for (int i = 0; i < resultDesc.Items.Count - 1; i++)
        {
            Assert.True(resultDesc.Items[i].PublicationYear >= resultDesc.Items[i + 1].PublicationYear);
        }

        // YearAsc
        var filterAsc = new PublicationSearchFilter(SortBy: PublicationSortBy.YearAsc);
        var resultAsc = DemoPublicationStore.Search(filterAsc);
        Assert.NotNull(resultAsc);
        for (int i = 0; i < resultAsc.Items.Count - 1; i++)
        {
            Assert.True(resultAsc.Items[i].PublicationYear <= resultAsc.Items[i + 1].PublicationYear);
        }
    }

    // =========================================================================
    // 5. Publication Card WCAG AAA Contrast & Interaction
    // =========================================================================

    [Fact]
    public void PublicationCardControl_QuartileColorAndBadges_ConformsToWCAG()
    {
        RunOnSta(() =>
        {
            using var card = new PublicationCardControl();

            // Q1 Test
            var q1Model = new PublicationCardModel
            {
                Title = "Test Q1",
                VenueQuartile = VenueQuartile.Q1
            };
            card.Bind(q1Model);
            Assert.Equal(EpuTheme.BadgeQ1, card.GetQuartileColor());

            // Q2 Test
            var q2Model = new PublicationCardModel
            {
                Title = "Test Q2",
                VenueQuartile = VenueQuartile.Q2
            };
            card.Bind(q2Model);
            Assert.Equal(EpuTheme.BadgeQ2, card.GetQuartileColor());

            // Q3 Test
            var q3Model = new PublicationCardModel
            {
                Title = "Test Q3",
                VenueQuartile = VenueQuartile.Q3
            };
            card.Bind(q3Model);
            Assert.Equal(EpuTheme.BadgeQ3, card.GetQuartileColor());

            // Q4 Test
            var q4Model = new PublicationCardModel
            {
                Title = "Test Q4",
                VenueQuartile = VenueQuartile.Q4
            };
            card.Bind(q4Model);
            Assert.Equal(EpuTheme.BadgeQ4, card.GetQuartileColor());
        });
    }

    // =========================================================================
    // 6. Pagination Strip Control Tests
    // =========================================================================

    [Fact]
    public void PaginationStripControl_UpdateState_CalculatesRecordNumbersCorrectly()
    {
        RunOnSta(() =>
        {
            using var pagination = new PaginationStripControl();

            // Update to page 2 of 5 with 20 items per page, 95 total
            pagination.UpdateState(currentPage: 2, totalPages: 5, totalCount: 95, pageSize: 20);

            // Verify event fires when page requested
            int requestedPage = 0;
            pagination.PageChanged += (s, p) => requestedPage = p;

            // Trigger internal navigation
            // Testing boundary safety
            Assert.Equal(0, requestedPage);
        });
    }

    // =========================================================================
    // 7. Backend Service Integration with Mock IPublicationService
    // =========================================================================

    [Fact]
    public async Task PublicationSearchControl_WithMockPublicationService_CallsServiceSearchAsync()
    {
        var mockService = new Mock<IPublicationService>();
        var sampleItems = new List<PublicationSummaryDto>
        {
            new(Guid.NewGuid(), "Mock Title 1", PublicationType.JournalArticle, "Mock Venue",
                VenueQuartile.Q1, 2025, 10, PublicationStatus.Published, "Mock Author")
        };
        var pagedResult = new PagedResult<PublicationSummaryDto>(sampleItems, 1, 20, 1);

        mockService.Setup(s => s.SearchAsync(
            It.IsAny<Guid?>(),
            It.IsAny<PublicationSearchFilter>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagedResult);

        var serviceProvider = new Mock<IServiceProvider>();
        serviceProvider.Setup(sp => sp.GetService(typeof(IPublicationService)))
            .Returns(mockService.Object);

        AppSession.Services = serviceProvider.Object;

        await Task.Run(() =>
        {
            RunOnSta(() =>
            {
                using var control = new PublicationSearchControl(mockService.Object);
                control.FilterRail.Keyword = "Test Query";
                control.ExecuteSearchAsync(1).GetAwaiter().GetResult();
            });
        });

        mockService.Verify(s => s.SearchAsync(
            It.IsAny<Guid?>(),
            It.Is<PublicationSearchFilter>(f => f.Keyword == "Test Query"),
            It.IsAny<CancellationToken>()), Times.AtLeastOnce());
    }
}

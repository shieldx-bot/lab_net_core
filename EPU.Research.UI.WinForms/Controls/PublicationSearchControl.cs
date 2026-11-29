using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using EPU.Research.Application.DTOs;
using EPU.Research.Application.Services;
using EPU.Research.Domain.Enums;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Màn hình Tra cứu &amp; Bộ lọc Ấn phẩm NCKH Chuyên sâu (Milestone M2).
/// Features 280px Faceted Filter Rail, fluid results canvas, publication cards with WCAG AAA contrast,
/// citation export (APA 7th, BibTeX), robust pagination, and offline/demo fallback engine.
/// </summary>
public class PublicationSearchControl : UserControl, INavigatable
{
    // Left 280px Filter Rail
    private readonly FacetedFilterRail _filterRail = new();

    // Right Fluid Results Canvas Controls
    private readonly Panel _pnlResultsCanvas = new();
    private readonly ResultsHeaderStripControl _headerStrip = new();
    private readonly PaginationStripControl _paginationStrip = new();
    private readonly Panel _scrollContainer = new();
    private readonly EmptyResultsControl _emptyControl = new();
    private readonly LoadingSkeletonControl _loadingControl = new();
    private readonly Label _lblParam = new();
    private bool _isFilterVisible = true;

    // Query & State Management
    private CancellationTokenSource? _searchCts;
    private int _currentPage = 1;
    private int _pageSize = 20;
    private int _totalCount = 0;
    private PublicationSortBy _currentSort = PublicationSortBy.Relevance;
    private bool _isLoading = false;

    // Events
    public event EventHandler<Guid>? PublicationDetailRequested;

    public FacetedFilterRail FilterRail => _filterRail;
    public int CurrentPage => _currentPage;
    public int PageSize => _pageSize;
    public int TotalCount => _totalCount;
    public bool IsLoading => _isLoading;
    public bool IsFilterVisible => _isFilterVisible;
    private readonly IPublicationService? _publicationService;

    public PublicationSearchControl(IPublicationService? publicationService = null)
    {
        _publicationService = publicationService;
        Dock = DockStyle.Fill;
        BackColor = Surface;
        DoubleBuffered = true;
        Font = EpuFonts.Body;

        InitializeLayout();
    }

    private void InitializeLayout()
    {
        SuspendLayout();

        // 1. Right Canvas (Dock Fill - must be added BEFORE Left Rail so Left Rail takes its 280px docking edge)
        _pnlResultsCanvas.Dock = DockStyle.Fill;
        _pnlResultsCanvas.BackColor = Surface;

        // Header Strip (Dock Top)
        _headerStrip.SortChanged += (s, sort) =>
        {
            _currentSort = sort;
            _ = ExecuteSearchAsync(1);
        };
        _headerStrip.ResetFiltersRequested += (s, e) => _filterRail.ResetDefaults();
        _headerStrip.ChipDismissed += (s, tag) => _filterRail.RemoveFacet(tag);
        _headerStrip.FilterToggleRequested += (s, e) => ToggleFilterVisibility();
        // Tab "Nguồn ngoài": tra cứu từ khóa hiện tại trên Crossref (mở trình duyệt)
        _headerStrip.TabChanged += (s, tab) =>
        {
            if (tab != 1) return;
            var kw = _filterRail.GetCriteria().Keyword;
            OpenUrl("https://search.crossref.org/search/works?q=" + Uri.EscapeDataString(kw ?? "") + "&from_ui=yes");
        };
        _pnlResultsCanvas.Controls.Add(_headerStrip);

        // Pagination Strip (Dock Bottom)
        _paginationStrip.PageChanged += (s, page) => _ = ExecuteSearchAsync(page);
        _paginationStrip.PageSizeChanged += (s, sz) =>
        {
            _pageSize = sz;
            _ = ExecuteSearchAsync(1);
        };
        _pnlResultsCanvas.Controls.Add(_paginationStrip);

        // Empty Results State (Dock Fill)
        _emptyControl.Dock = DockStyle.Fill;
        _emptyControl.Visible = false;
        _emptyControl.ResetClicked += (s, e) => _filterRail.ResetDefaults();
        _pnlResultsCanvas.Controls.Add(_emptyControl);

        // Loading Skeleton State (Dock Fill)
        _loadingControl.Dock = DockStyle.Fill;
        _loadingControl.Visible = false;
        _pnlResultsCanvas.Controls.Add(_loadingControl);

        // Scroll Container (Center Results, Dock Fill)
        _scrollContainer.Dock = DockStyle.Fill;
        _scrollContainer.AutoScroll = true;
        _scrollContainer.BackColor = Surface;
        _scrollContainer.Padding = new Padding(16, 12, 16, 12);
        _pnlResultsCanvas.Controls.Add(_scrollContainer);

        // 2. Left Rail (Width 280px, Dock Left)
        _filterRail.Dock = DockStyle.Left;
        _filterRail.Width = 280;
        _filterRail.FilterApplied += (criteria) => _ = ExecuteSearchAsync(1);
        _filterRail.FilterReset += () => _ = ExecuteSearchAsync(1);

        // Order of adding controls in WinForms Docking:
        // Controls added earlier have lower docking precedence than controls added later.
        // Therefore, adding DockStyle.Fill first, then DockStyle.Left second guarantees
        // that DockStyle.Left claims its 280px strip on the left edge, and DockStyle.Fill
        // fluidly scales to occupy the EXACT remaining width on the right without overlapping!
        Controls.Add(_pnlResultsCanvas);
        Controls.Add(_filterRail);

        ResumeLayout(false);
    }

    /// <summary>
    /// Ẩn / hiện thanh bộ lọc FacetedFilterRail linh hoạt, tự động mở rộng vùng kết quả bên phải.
    /// </summary>
    public void ToggleFilterVisibility()
    {
        SetFilterVisibility(!_isFilterVisible);
    }

    /// <summary>
    /// Thiết lập trạng thái hiển thị của thanh bộ lọc và đồng bộ nút bấm trên ribbon.
    /// </summary>
    public void SetFilterVisibility(bool visible)
    {
        _isFilterVisible = visible;
        _filterRail.Visible = visible;
        _headerStrip.SetFilterVisibilityState(visible);
    }

    /// <summary>
    /// Executes faceted search query asynchronously with cancellation token management,
    /// stopwatch timing, and seamless fallback to DemoPublicationStore when offline.
    /// </summary>
    public async Task ExecuteSearchAsync(int page = 1)
    {
        if (_isLoading)
        {
            _searchCts?.Cancel();
        }

        _searchCts?.Dispose();
        _searchCts = new CancellationTokenSource();
        var token = _searchCts.Token;

        _currentPage = Math.Max(1, page);
        _isLoading = true;

        SetLoadingState(true);
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var criteria = _filterRail.GetCriteria();
            var filter = criteria.ToSearchFilter(_currentPage, _pageSize, _currentSort);

            PagedResult<PublicationSummaryDto>? result = null;
            bool isOffline = false;

            var service = _publicationService ?? AppSession.GetService<IPublicationService>();
            if (service != null)
            {
                try
                {
                    var actorId = AppSession.CurrentUser?.UserId;
                    result = await service.SearchAsync(actorId, filter, token);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (Exception)
                {
                    // Fall back to offline dataset on connection errors
                    isOffline = true;
                }
            }
            else
            {
                isOffline = true;
            }

            if (result == null || isOffline)
            {
                result = DemoPublicationStore.Search(
                    filter,
                    criteria.Quartiles,
                    criteria.PubTypes,
                    criteria.DepartmentName,
                    criteria.AuthorRole);
            }

            stopwatch.Stop();
            if (token.IsCancellationRequested) return;

            _totalCount = result.TotalCount;
            RenderResults(result, stopwatch.Elapsed.TotalSeconds, criteria);
        }
        finally
        {
            _isLoading = false;
            SetLoadingState(false);
        }
    }

    private void OpenUrl(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch (Exception ex) { MessageBox.Show(this, "Không mở được trình duyệt: " + ex.Message, "EPU Research Hub"); }
    }

    private void SetLoadingState(bool loading)
    {
        _loadingControl.Visible = loading;
        if (loading)
        {
            _loadingControl.BringToFront();
            _emptyControl.Visible = false;
        }
    }

    private void RenderResults(PagedResult<PublicationSummaryDto> result, double elapsedSeconds, FacetedFilterCriteria criteria)
    {
        _headerStrip.SetResponseTime(elapsedSeconds);
        _headerStrip.SetTotalCount(result.TotalCount);

        // Build active filter chips
        var chips = BuildFilterChips(criteria);
        _headerStrip.UpdateFilterChips(chips);

        _paginationStrip.UpdateState(result.Page, result.TotalPages, result.TotalCount, result.PageSize);

        if (result.TotalCount == 0 || result.Items.Count == 0)
        {
            _emptyControl.Visible = true;
            _emptyControl.BringToFront();
            _scrollContainer.Visible = false;
            return;
        }

        _emptyControl.Visible = false;
        _scrollContainer.Visible = true;
        _scrollContainer.BringToFront();

        _scrollContainer.SuspendLayout();
        _scrollContainer.Controls.Clear();

        // Stacking cards from top to bottom
        for (int i = result.Items.Count - 1; i >= 0; i--)
        {
            var summary = result.Items[i];
            var card = new PublicationCardControl();
            card.Bind(PublicationCardModel.FromSummary(summary));
            card.DetailRequested += (s, id) =>
            {
                PublicationDetailRequested?.Invoke(this, id);
            };
            card.DoiClicked += (s, doi) => OpenUrl("https://doi.org/" + doi);
            _scrollContainer.Controls.Add(card);
        }

        _scrollContainer.ResumeLayout(true);
        _scrollContainer.VerticalScroll.Value = 0;
    }

    private static FilterChipItem[] BuildFilterChips(FacetedFilterCriteria c)
    {
        var list = new List<FilterChipItem>();

        if (!string.IsNullOrWhiteSpace(c.Keyword))
        {
            list.Add(new FilterChipItem { Tag = "keyword", DisplayText = $"Từ khóa: \"{c.Keyword}\"" });
        }

        if (c.YearFrom != 1990 || c.YearTo != 2026)
        {
            list.Add(new FilterChipItem { Tag = "year", DisplayText = $"Năm: {c.YearFrom} - {c.YearTo}" });
        }

        if (c.Quartiles.Count > 0)
        {
            var qLabels = c.Quartiles.Select(q => q == VenueQuartile.NA ? "Trong nước" : q.ToString());
            list.Add(new FilterChipItem { Tag = "quartile", DisplayText = $"Phân vị: {string.Join(", ", qLabels)}" });
        }

        if (c.PubTypes.Count > 0)
        {
            var typeNames = c.PubTypes.Select(t => t switch
            {
                PublicationType.JournalArticle => "Tạp chí",
                PublicationType.ConferencePaper => "Hội nghị",
                PublicationType.Book => "Sách",
                PublicationType.BookChapter => "Chương sách",
                PublicationType.TechnicalReport => "Báo cáo NCKH",
                _ => t.ToString()
            });
            list.Add(new FilterChipItem { Tag = "type", DisplayText = $"Loại: {string.Join(", ", typeNames)}" });
        }

        if (!string.IsNullOrEmpty(c.DepartmentName) && !c.DepartmentName.Contains("Tất cả", StringComparison.OrdinalIgnoreCase))
        {
            list.Add(new FilterChipItem { Tag = "dept", DisplayText = $"Đơn vị: {c.DepartmentName}" });
        }

        if (c.AuthorRole != AuthorRoleFilter.All)
        {
            var roleText = c.AuthorRole == AuthorRoleFilter.FirstAuthor ? "Tác giả chính" : "Tác giả liên hệ";
            list.Add(new FilterChipItem { Tag = "role", DisplayText = $"Vai trò: {roleText}" });
        }

        return list.ToArray();
    }

    /// <summary>
    /// Implements INavigatable navigation reception from HomeForm (Hero search or TopBar search).
    /// </summary>
    public virtual void OnNavigatedTo(object? parameter = null)
    {
        if (parameter is string keyword && !string.IsNullOrWhiteSpace(keyword))
        {
            _lblParam.Text = $"Từ khóa tìm kiếm được kích hoạt: \"{keyword}\"";
            if (keyword.Equals("filter:advanced", StringComparison.OrdinalIgnoreCase))
            {
                _filterRail.FocusSearchBox();
                _ = ExecuteSearchAsync(1);
            }
            else
            {
                _filterRail.Keyword = keyword;
                _ = ExecuteSearchAsync(1);
            }
        }
        else if (parameter is not null)
        {
            _lblParam.Text = $"Tham số điều hướng nhận được: {parameter}";
            _ = ExecuteSearchAsync(1);
        }
        else
        {
            _lblParam.Text = "Trạng thái: Sẵn sàng tra cứu (chế độ xem danh sách mặc định)";
            _ = ExecuteSearchAsync(1);
        }
    }

    public virtual void OnNavigatedFrom()
    {
        _searchCts?.Cancel();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.F))
        {
            _filterRail.FocusSearchBox();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }
}

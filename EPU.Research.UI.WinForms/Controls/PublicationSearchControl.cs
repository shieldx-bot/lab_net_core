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
using EPU.Research.UI.WinForms.Services;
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
    // Page header (breadcrumb + tiêu đề + nút xuất — khớp thiết kế screen_03)
    private readonly SearchHeaderBlock _pageHeader = new();

    // Left 280px Filter Rail
    private readonly FacetedFilterRail _filterRail = new();

    // Right Fluid Results Canvas Controls
    private readonly Panel _pnlResultsCanvas = new();
    private readonly ResultsHeaderStripControl _headerStrip = new();
    private readonly BulkActionBar _bulkBar = new();
    private readonly PaginationStripControl _paginationStrip = new();
    private readonly Panel _scrollContainer = new();
    private readonly EmptyResultsControl _emptyControl = new();
    private readonly LoadingSkeletonControl _loadingControl = new();
    private readonly Label _lblParam = new();

    // ----- Chọn hàng loạt (bulk selection) ----- 
    private readonly HashSet<Guid> _selectedIds = new();

    /// <summary>Sự kiện gợi ý trạng thái cho StatusBar của HomeForm.</summary>
    public event EventHandler<string>? StatusHint;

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

    /// <summary>Các ấn phẩm đang được tích chọn trên trang hiện tại (thanh tác vụ hàng loạt).</summary>
    public IReadOnlyCollection<Guid> SelectedIds => _selectedIds;
    private readonly IPublicationService? _publicationService;
    private PagedResult<PublicationSummaryDto>? _lastResult;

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

        // 0. Page header (breadcrumb + tiêu đề + xuất Excel/BibTeX/làm mới)
        _pageHeader.ExportExcelRequested += (_, _) => _ = ExportFilteredCsvAsync();
        _pageHeader.ExportBibtexRequested += (_, _) => ExportBibtexBulk();
        _pageHeader.RefreshRequested += (_, _) =>
        {
            StatusHint?.Invoke(this, "Đã yêu cầu làm mới kết quả tra cứu...");
            _ = ExecuteSearchAsync(_currentPage);
        };

        // 1. Left Rail (Width 280px, Dock Left)
        _filterRail.Dock = DockStyle.Left;
        _filterRail.FilterApplied += (criteria) => _ = ExecuteSearchAsync(1);
        _filterRail.FilterReset += () => _ = ExecuteSearchAsync(1);

        // 2. Right Canvas (Dock Fill)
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
        _pnlResultsCanvas.Controls.Add(_headerStrip);

        // Bulk action bar (Dock Top — nằm dưới header strip, ẩn khi chưa chọn)
        _bulkBar.ExportApaRequested += (_, _) => ExportBulkCitations(isApa: true);
        _bulkBar.ExportBibtexRequested += (_, _) => ExportBulkCitations(isApa: false);
        _bulkBar.ExportPdfRequested += (_, _) => ExportSelectedPdf();
        _bulkBar.ClearSelectionRequested += (_, _) => ClearSelection();
        _pnlResultsCanvas.Controls.Add(_bulkBar);

        // Pagination Strip (Dock Bottom)
        _paginationStrip.PageChanged += (s, page) => _ = ExecuteSearchAsync(page);
        _paginationStrip.PageSizeChanged += (s, sz) =>
        {
            _pageSize = sz;
            _ = ExecuteSearchAsync(1);
        };
        _pnlResultsCanvas.Controls.Add(_paginationStrip);

        // Scroll Container (Center Results)
        _scrollContainer.Dock = DockStyle.Fill;
        _scrollContainer.AutoScroll = true;
        _scrollContainer.BackColor = Surface;
        _scrollContainer.Padding = new Padding(16, 12, 16, 12);
        _pnlResultsCanvas.Controls.Add(_scrollContainer);

        // Empty Results State
        _emptyControl.Visible = false;
        _emptyControl.ResetClicked += (s, e) => _filterRail.ResetDefaults();
        _pnlResultsCanvas.Controls.Add(_emptyControl);

        // Loading Skeleton State
        _loadingControl.Visible = false;
        _pnlResultsCanvas.Controls.Add(_loadingControl);

        // Thứ tự dock: canvas (fill) → rail (left) → page header (top, rộng toàn phần)
        Controls.Add(_pnlResultsCanvas);
        Controls.Add(_filterRail);
        Controls.Add(_pageHeader);

        ResumeLayout(false);
    }

    /// <summary>
    /// Xuất toàn bộ kết quả lọc hiện hành ra CSV (mở trực tiếp bằng Excel — FR-REPORT-02):
    /// ưu tiên dịch vụ BLL, lỗi mạng → kho demo; giới hạn 500 dòng bảo đảm hiệu năng.
    /// </summary>
    private async Task ExportFilteredCsvAsync()
    {
        var criteria = _filterRail.GetCriteria();
        const int exportPageSize = 100;
        const int maxRows = 500;

        var rows = new List<PublicationSummaryDto>();
        try
        {
            for (int page = 1; rows.Count < maxRows; page++)
            {
                var filter = criteria.ToSearchFilter(page, exportPageSize, _currentSort);
                PagedResult<PublicationSummaryDto>? result = null;
                bool offline = false;

                var service = _publicationService ?? AppSession.GetService<IPublicationService>();
                if (service is not null)
                {
                    try { result = await service.SearchAsync(AppSession.CurrentUser?.UserId, filter, CancellationToken.None); }
                    catch { offline = true; }
                }
                else offline = true;

                if (offline || result is null)
                    result = DemoPublicationStore.Search(filter, criteria.Quartiles, criteria.PubTypes,
                        criteria.DepartmentName, criteria.AuthorRole);

                if (result.Items.Count == 0) break;
                rows.AddRange(result.Items);
                if (rows.Count >= result.TotalCount || page * exportPageSize >= result.TotalCount) break;
            }
        }
        catch (Exception ex)
        {
            StatusHint?.Invoke(this, $"Lỗi thu thập dữ liệu xuất CSV: {ex.Message}");
            return;
        }

        if (rows.Count == 0)
        {
            StatusHint?.Invoke(this, "Không có kết quả để xuất — hãy nới bộ lọc rồi thử lại");
            return;
        }

        using var dlg = new SaveFileDialog
        {
            Filter = "CSV mở bằng Excel (*.csv)|*.csv",
            FileName = $"EPU_SearchExport_{DateTime.Now:yyyyMMdd_HHmm}.csv",
            Title = "Xuất kết quả tra cứu (.csv — Excel mở trực tiếp được)"
        };
        if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;

        try
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("Ma ho so;Tua de;Loai;Tap chi/Hoi thao;Hang;Nam;Trich dan;Tac gia");
            foreach (var r in rows)
            {
                sb.Append(r.PubId).Append(';')
                  .Append(EscapeCsv(r.Title)).Append(';')
                  .Append(EscapeCsv(r.PubType.ToString())).Append(';')
                  .Append(EscapeCsv(r.VenueName)).Append(';')
                  .Append(r.VenueQuartile?.ToString() ?? "N/A").Append(';')
                  .Append(r.PublicationYear).Append(';')
                  .Append(r.CitationCount).Append(';')
                  .Append(EscapeCsv(r.AuthorsBrief)).AppendLine();
            }
            // UTF-8 BOM để Excel nhận dấu tiếng Việt
            System.IO.File.WriteAllText(dlg.FileName, sb.ToString(), new System.Text.UTF8Encoding(true));
            StatusHint?.Invoke(this, $"Đã xuất {rows.Count} ấn phẩm ra {dlg.FileName} — FR-REPORT-02");
        }
        catch (Exception ex)
        {
            StatusHint?.Invoke(this, $"Lỗi ghi file CSV: {ex.Message}");
        }
    }

    /// <summary>Ẩn ký tự đặc biệt CSV (dấu ; và xuống dòng).</summary>
    private static string EscapeCsv(string s) =>
        s.Contains(';') || s.Contains('"') || s.Contains('\n') ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;

    /// <summary>
    /// Xuất PDF tổng quan cho các ấn phẩm đang tích chọn (FR-REPORT-02) —
    /// chưa chọn gì thì dùng trang hiện tại; mỗi ấn phẩm một mục kèm DOI + trích dẫn.
    /// </summary>
    private void ExportSelectedPdf()
    {
        var ids = _selectedIds.Count > 0
            ? _selectedIds.ToList()
            : (_lastResult?.Items.Select(i => i.PubId).ToList() ?? new List<Guid>());

        var records = ids.Select(id => DemoPublicationStore.FindRecord(id))
                         .Where(r => r is not null).Cast<DemoPublicationRecord>().ToList();
        if (records.Count == 0)
        {
            StatusHint?.Invoke(this, "Không tìm thấy hồ sơ để xuất PDF — hãy tích chọn ấn phẩm trước");
            return;
        }

        using var dlg = new SaveFileDialog
        {
            Filter = "Tài liệu PDF (*.pdf)|*.pdf",
            FileName = $"EPU_BulkExport_{DateTime.Now:yyyyMMdd_HHmm}.pdf",
            Title = "Xuất PDF tổng quan ấn phẩm (ký số SHA-256)"
        };
        if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;

        try
        {
            var sections = new List<PdfSection>
            {
                new()
                {
                    Heading = "Danh sách ấn phẩm xuất khẩu",
                    Paragraphs = new[]
                    {
                        $"Tổng cộng: {records.Count} ấn phẩm  •  Bộ lọc: {_filterRail.Keyword}  •  " +
                        $"Thời điểm xuất: {DateTime.Now:dd/MM/yyyy HH:mm}"
                    }
                },
                new()
                {
                    Heading = "1. Bảng thông tin rút gọn",
                    Fields = records.Select((r, i) =>
                        ($"{i + 1}. [{r.Summary.VenueQuartile?.ToString() ?? "N/A"}] {r.Summary.Title}:",
                         $"{r.Summary.VenueName} ({r.Summary.PublicationYear}) — DOI: {r.Doi ?? "—"} — {r.Summary.CitationCount} trích dẫn"))
                        .ToArray()
                },
                new()
                {
                    Heading = "2. Danh mục APA 7th",
                    Paragraphs = records.Select(r => CitationFormatter.FormatApa(
                        r.Summary.Title, r.Summary.VenueName, r.Summary.PublicationYear,
                        r.Summary.AuthorsBrief, r.Volume, r.Issue, r.Pages, r.Doi, r.Summary.PubId)).ToArray()
                }
            };

            var result = EpuPdfExporter.Export(dlg.FileName,
                "EPU Research Hub — Danh mục ấn phẩm", $"Tổng {records.Count} ấn phẩm",
                "Xuất hàng loạt Tra cứu NCKH", sections,
                footerNote: "Xuất tự động từ phân hệ Tra cứu NCKH chuyên sâu (Màn hình 3) — FR-REPORT-02.");

            StatusHint?.Invoke(this,
                $"Đã xuất PDF: {result.FilePath} ({result.Pages} trang, {records.Count} ấn phẩm) — chuỗi ký số {result.Sha256[..16]}…");
        }
        catch (Exception ex)
        {
            StatusHint?.Invoke(this, $"Lỗi xuất PDF hàng loạt: {ex.Message}");
        }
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
            _lastResult = result;
            RenderResults(result, stopwatch.Elapsed.TotalSeconds, criteria);
        }
        finally
        {
            _isLoading = false;
            SetLoadingState(false);
        }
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
            card.Selected = _selectedIds.Contains(summary.PubId);
            card.DetailRequested += (s, id) =>
            {
                PublicationDetailRequested?.Invoke(this, id);
            };
            card.SelectionChanged += (s, _) =>
            {
                if (card.Selected) _selectedIds.Add(summary.PubId);
                else _selectedIds.Remove(summary.PubId);
                _bulkBar.SetCount(_selectedIds.Count);
                StatusHint?.Invoke(this, $"Đã chọn {_selectedIds.Count} ấn phẩm — xuất APA/BibTeX/PDF hàng loạt ở thanh trên");
            };
            card.StarToggled += (s, id) => StatusHint?.Invoke(this, "Đã cập nhật danh sách ấn phẩm quan tâm ★ của bạn");
            _scrollContainer.Controls.Add(card);
        }

        _scrollContainer.ResumeLayout(true);
        _scrollContainer.VerticalScroll.Value = 0;

        // Đồng bộ thanh tác vụ hàng loạt với lựa chọn còn tồn tại (giữ khi chuyển trang)
        _bulkBar.SetCount(_selectedIds.Count);
    }

    /// <summary>Xuất BibTeX toàn bộ kết quả của trang hiện tại ra clipboard (Tải BibTeX hàng loạt).</summary>
    private void ExportBibtexBulk()
    {
        var cards = _scrollContainer.Controls.OfType<PublicationCardControl>().ToList();
        if (cards.Count == 0) return;
        var sb = new System.Text.StringBuilder();
        foreach (var card in cards) sb.AppendLine(card.FormatBibTeX());
        TryCopy(sb.ToString());
        StatusHint?.Invoke(this, $"Đã tải {cards.Count} BibTeX hàng loạt vào clipboard — FR-REPORT-03");
    }

    /// <summary>Xuất trích dẫn APA/BibTeX cho các ấn phẩm đang tích chọn ra clipboard.</summary>
    private void ExportBulkCitations(bool isApa)
    {
        var cards = _scrollContainer.Controls.OfType<PublicationCardControl>()
            .Where(c => _selectedIds.Contains(c.PubId)).ToList();
        if (cards.Count == 0) return;
        var sb = new System.Text.StringBuilder();
        foreach (var card in cards)
            sb.AppendLine(isApa ? card.FormatApa7th() : card.FormatBibTeX());
        TryCopy(sb.ToString());
        StatusHint?.Invoke(this, $"Đã xuất {cards.Count} trích dẫn {(isApa ? "APA 7th" : "BibTeX")} vào clipboard — FR-PUB-06/FR-REPORT-03");
    }

    /// <summary>Bỏ toàn bộ lựa chọn hàng loạt.</summary>
    public void ClearSelection()
    {
        _selectedIds.Clear();
        foreach (var card in _scrollContainer.Controls.OfType<PublicationCardControl>())
            card.Selected = false;
        _bulkBar.SetCount(0);
        StatusHint?.Invoke(this, "Đã bỏ toàn bộ lựa chọn");
    }

    private static void TryCopy(string text)
    {
        try { Clipboard.SetText(text); } catch { /* clipboard bị khoá tạm thời — bỏ qua */ }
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

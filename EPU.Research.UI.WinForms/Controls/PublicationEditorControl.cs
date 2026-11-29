using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using EPU.Research.Application.DTOs;
using EPU.Research.Application.Services;
using EPU.Research.Domain.Enums;
using EPU.Research.UI.WinForms.Theme;
using Microsoft.Extensions.Logging.Abstractions;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Trình biên soạn ấn phẩm theo mẫu screen_05 (FR-PUB-01/07):
/// (1) trích xuất tự động từ DOI (Crossref) hoặc BibTeX, (2) thông tin xuất bản chuẩn hóa,
/// (3) tác giả &amp; vai trò CRediT, thanh hành động cuối trang (mức hoàn thiện, Gửi duyệt).
/// Có CSDL → IPublicationService.CreateAsync; chế độ Demo → chỉ xác nhận trên giao diện.
/// </summary>
public class PublicationEditorControl : UserControl, INavigatable
{
    public static readonly string[] CreditRoles =
    {
        "Conceptualization", "Data curation", "Formal analysis", "Funding acquisition", "Investigation",
        "Methodology", "Project administration", "Resources", "Software", "Supervision",
        "Validation", "Visualization", "Writing – original draft", "Writing – review & editing"
    };

    // ----- Ô nhập -----
    private readonly TextBox _txtDoi = Box(), _txtBib = Box(true);
    private readonly TextBox _txtTitle = Box(true), _txtTitleVi = Box(true), _txtVenue = Box(), _txtVolume = Box(), _txtIssue = Box(),
        _txtPages = Box(), _txtIssn = Box(), _txtIf = Box(), _txtAbstract = Box(true), _txtKeywords = Box(true);
    private readonly ComboBox _cboType = PageKit.Combo(0, "Bài báo tạp chí", "Bài báo hội nghị", "Sách", "Chương sách", "Luận văn", "Báo cáo kỹ thuật");
    private readonly ComboBox _cboQuartile = PageKit.Combo(0, "Q1 - Scopus / ISI", "Q2 - Scopus / ISI", "Q3 - Scopus", "Q4 - Scopus", "Không xếp hạng");
    private readonly NumericUpDown _numYear = new() { Minimum = 1950, Maximum = DateTime.Now.Year + 1, Value = DateTime.Now.Year, Font = Body, BorderStyle = BorderStyle.FixedSingle };
    private readonly DataGridView _authors = PageKit.Grid();

    // ----- Khối trang -----
    private readonly HeaderBar _header = new();
    private readonly InsightRow _insight = new();
    private readonly Section _secSource = new(1, "KHU VỰC TRÍCH XUẤT TỰ ĐỘNG ĐA KÊNH (MULTI-SOURCE SMART INGESTION)", "Tự động trích nạp siêu dữ liệu chuẩn từ Crossref (DOI) hoặc tệp BibTeX.");
    private readonly Section _secMeta = new(2, "THÔNG TIN XUẤT BẢN CHUẨN HÓA (BIBLIOGRAPHIC METADATA)", "(*) Trường bắt buộc kê khai theo quy định trường ĐH Điện Lực");
    private readonly Section _secAuthors = new(3, "DANH SÁCH TÁC GIẢ & PHÂN ĐỊNH VAI TRÒ (CREDIT TAXONOMY)", "Theo tiêu chuẩn CRediT quốc tế — gõ vào dòng trống cuối để thêm tác giả.");
    private readonly ActionBar _actions = new();
    private readonly SourceCard _doiCard = new(IconId.Bolt, "Smart DOI Fetcher", "KHUYẾN NGHỊ", "Nhập mã DOI để bóc tách siêu dữ liệu định danh quốc tế từ Crossref.");
    private readonly SourceCard _bibCard = new(IconId.Doc, "BibTeX / RIS Ingestion", ".bib", "Dán một mục BibTeX xuất từ EndNote, Mendeley, Zotero hoặc Google Scholar.");
    private readonly Label _doiStatus = new() { Font = Caption, ForeColor = TextSecond, AutoSize = false };
    private readonly Label _authorSum = new() { Font = SmallBd, ForeColor = Success, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft };

    public PublicationEditorControl()
    {
        Dock = DockStyle.Fill;
        BackColor = Surface;
        Font = Body;
        AutoScroll = true;
        DoubleBuffered = true;

        // ---- (1) Nguồn trích xuất ----
        var fetch = PageKit.Button("Lấy dữ liệu", true, 120, IconId.Sync);
        fetch.Fill = Primary; fetch.HoverFill = PrimaryCont;
        fetch.Clicked += async (_, __) => await FetchAsync();
        _txtDoi.PlaceholderText = "VD: 10.1109/ACCESS.2023.3245678";
        _txtDoi.KeyDown += async (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await FetchAsync(); } };
        _doiCard.Controls.AddRange(new Control[] { _txtDoi, fetch, _doiStatus });
        _doiCard.LayoutFn = w =>
        {
            _txtDoi.SetBounds(14, 76, w - 150, 26);
            fetch.SetBounds(w - 130, 74, 116, 30);
            _doiStatus.SetBounds(14, 110, w - 28, 40);
        };

        var parse = PageKit.Button("Bóc tách từ BibTeX", false, 160, IconId.Doc);
        parse.Clicked += (_, __) => ParseBibtex();
        _txtBib.PlaceholderText = "@article{key, title={...}, journal={...}, year={2025}, ...}";
        _txtBib.Font = RankingControl.MonoSm;
        _bibCard.Controls.AddRange(new Control[] { _txtBib, parse });
        _bibCard.LayoutFn = w =>
        {
            _txtBib.SetBounds(14, 72, w - 28, 50);
            parse.SetBounds(14, 126, w - 28, 28);
        };
        _secSource.Controls.AddRange(new Control[] { _doiCard, _bibCard });
        _secSource.Height = 248;
        _secSource.LayoutFn = w =>
        {
            int cw = (w - 36 - 14) / 2;
            _doiCard.SetBounds(18, 70, cw, 164);
            _bibCard.SetBounds(18 + cw + 14, 70, cw, 164);
        };

        // ---- (2) Thông tin thư mục ----
        _txtAbstract.ScrollBars = ScrollBars.Vertical;
        _txtKeywords.PlaceholderText = "Phân tách bằng dấu phẩy, VD: Smart Grid, Deep Learning";
        _txtIf.PlaceholderText = "VD: 4.8";
        var fields = new (string Label, Control Field)[]
        {
            ("Tiêu đề bài viết gốc (Original Title) *", _txtTitle), ("Tiêu đề tiếng Việt / Bản dịch tham chiếu", _txtTitleVi),
            ("Loại hình công bố *", _cboType), ("Tên tạp chí / Hội nghị *", _txtVenue), ("Phân hạng CSDL (Indexed) *", _cboQuartile), ("Impact Factor (IF)", _txtIf),
            ("Năm XB *", _numYear), ("Tập (Volume)", _txtVolume), ("Số (Issue)", _txtIssue), ("Khoảng trang (Pages)", _txtPages),
            ("Mã ISSN / e-ISSN", _txtIssn), ("Tóm tắt học thuật (Abstract)", _txtAbstract), ("Từ khóa học thuật (Keywords)", _txtKeywords)
        };
        var boxes = fields.Select(f => new FieldBox(f.Label, f.Field)).ToArray();
        _secMeta.Controls.AddRange(boxes);
        _secMeta.Height = 470;
        _secMeta.LayoutFn = w =>
        {
            int x0 = 18, cw = (w - 36 - 3 * 14) / 4, y = 66;
            Rectangle Cell(int col, int span, int top, int h) => new(x0 + col * (cw + 14), top, span * cw + (span - 1) * 14, h);
            boxes[0].Bounds = Cell(0, 2, y, 74); boxes[1].Bounds = Cell(2, 2, y, 74); y += 84;
            boxes[2].Bounds = Cell(0, 1, y, 50); boxes[3].Bounds = Cell(1, 1, y, 50); boxes[4].Bounds = Cell(2, 1, y, 50); boxes[5].Bounds = Cell(3, 1, y, 50); y += 60;
            boxes[6].Bounds = Cell(0, 1, y, 50); boxes[7].Bounds = new Rectangle(Cell(1, 1, y, 50).X, y, (cw - 8) / 2, 50);
            boxes[8].Bounds = new Rectangle(Cell(1, 1, y, 50).X + (cw + 8) / 2, y, (cw - 8) / 2, 50);
            boxes[9].Bounds = Cell(2, 1, y, 50); boxes[10].Bounds = Cell(3, 1, y, 50); y += 60;
            boxes[11].Bounds = Cell(0, 3, y, 160); boxes[12].Bounds = Cell(3, 1, y, 160);
        };

        // ---- (3) Tác giả ----
        _authors.ReadOnly = false;
        _authors.AllowUserToAddRows = true;
        _authors.AllowUserToDeleteRows = true;
        _authors.SelectionMode = DataGridViewSelectionMode.CellSelect;
        _authors.RowTemplate.Height = 40;
        _authors.Col("STT", 40, true).ReadOnly = true;
        _authors.Col("HỌ VÀ TÊN / HỌC HÀM, HỌC VỊ", 200);
        var role = new DataGridViewComboBoxColumn { HeaderText = "VAI TRÒ THEO CHUẨN CREDIT", FillWeight = 170, FlatStyle = FlatStyle.Flat };
        role.Items.AddRange(CreditRoles);
        _authors.Columns.Add(role);
        _authors.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "TÁC GIẢ LIÊN HỆ", FillWeight = 70 });
        _authors.Col("TỶ LỆ (%)", 70, true);
        _authors.ColumnHeadersDefaultCellStyle.Font = MicroBold;
        _authors.Columns[4].DefaultCellStyle.Font = RankingControl.Mono;
        _authors.Columns[4].DefaultCellStyle.ForeColor = Success;
        _authors.RowsAdded += (_, __) => { Renumber(); UpdateSummary(); };
        _authors.RowsRemoved += (_, __) => { Renumber(); UpdateSummary(); };
        _authors.CellValueChanged += (_, __) => UpdateSummary();
        _authors.CurrentCellDirtyStateChanged += (_, __) => { if (_authors.IsCurrentCellDirty) _authors.CommitEdit(DataGridViewDataErrorContexts.Commit); };

        var addAuthor = PageKit.Button("Thêm tác giả", false, 130, IconId.Plus);
        addAuthor.Fill = Primary; addAuthor.TextColor = Color.White; addAuthor.BorderColor = null; addAuthor.HoverFill = PrimaryCont;
        addAuthor.Clicked += (_, __) => { _authors.Rows.Add(_authors.Rows.Count, "", CreditRoles[4], false, "0"); };
        var split = PageKit.Button("Chia đều tỷ lệ", false, 130, IconId.Tune);
        split.Clicked += (_, __) => SplitEvenly();
        var grid = new Panel { BackColor = Border, Padding = new Padding(1) };
        grid.Controls.Add(_authors);
        _secAuthors.Controls.AddRange(new Control[] { addAuthor, split, grid, _authorSum });
        _secAuthors.Height = 380;
        _secAuthors.LayoutFn = w =>
        {
            split.Location = new Point(w - 18 - split.Width, 18);
            addAuthor.Location = new Point(split.Left - 8 - addAuthor.Width, 18);
            grid.SetBounds(18, 66, w - 36, 250);
            _authorSum.SetBounds(18, 326, w - 36, 40);
        };

        // ---- Thanh hành động ----
        _actions.SubmitClicked += async () => await SubmitAsync();
        _actions.ResetClicked += ClearForm;
        _header.ResetClicked += ClearForm;

        foreach (var tb in new[] { _txtTitle, _txtVenue, _txtDoi }) tb.TextChanged += (_, __) => UpdateSummary();
        _cboQuartile.SelectedIndexChanged += (_, __) => UpdateSummary();

        Controls.AddRange(new Control[] { _header, _insight, _secSource, _secMeta, _secAuthors, _actions });
        Resize += (_, __) => Relayout();
        PageKit.FinishLayout(this);
        ClearForm();
        Relayout();
    }

    private static TextBox Box(bool multi = false) => new()
    {
        Font = Body, BorderStyle = BorderStyle.FixedSingle, Multiline = multi, BackColor = Card
    };

    private bool _inLayout;

    private void Relayout()
    {
        if (_inLayout) return;
        _inLayout = true;
        try
        {
            const int pad = 24, gap = 14;
            int w = Math.Max(900, Width - SystemInformation.VerticalScrollBarWidth - 2 * pad);
            int y = 12 + AutoScrollPosition.Y;
            foreach (Control c in new Control[] { _header, _insight, _secSource, _secMeta, _secAuthors, _actions })
            {
                c.SetBounds(pad, y, w, c.Height);
                y += c.Height + gap;
            }
            AutoScrollMinSize = new Size(0, y - AutoScrollPosition.Y + 8);
        }
        finally { _inLayout = false; }
    }

    // ============================== Logic ==============================
    private void Renumber()
    {
        for (int i = 0; i < _authors.Rows.Count; i++)
            if (!_authors.Rows[i].IsNewRow) _authors.Rows[i].Cells[0].Value = i + 1;
    }

    private List<DataGridViewRow> AuthorRows => _authors.Rows.Cast<DataGridViewRow>().Where(r => !r.IsNewRow).ToList();

    private void SplitEvenly()
    {
        var rows = AuthorRows;
        if (rows.Count == 0) return;
        int share = 100 / rows.Count;
        for (int i = 0; i < rows.Count; i++) rows[i].Cells[4].Value = (i == 0 ? 100 - share * (rows.Count - 1) : share).ToString();
    }

    private void UpdateSummary()
    {
        decimal sum = 0;
        foreach (var r in AuthorRows) if (decimal.TryParse(r.Cells[4].Value?.ToString(), out var p)) sum += p;
        bool ok = sum == 100;
        _authorSum.Text = $"{(ok ? "✓" : "⚠")}  Tổng tỷ lệ đóng góp phân bổ: {sum}% {(ok ? "(Khớp hợp lệ)" : "(cần đúng 100%)")}   •   {AuthorRows.Count} tác giả";
        _authorSum.ForeColor = ok ? Success : Error;

        int filled = new[] { _txtTitle.Text, _txtVenue.Text }.Count(s => !string.IsNullOrWhiteSpace(s))
                     + (AuthorRows.Count > 0 ? 1 : 0) + (ok ? 1 : 0);
        _actions.SetProgress(filled * 25);

        var title = _txtTitle.Text.Trim();
        var doi = _txtDoi.Text.Trim();
        var dup = title.Length < 8 && doi.Length == 0 ? null : DemoPublicationStore.GetAllRecords().FirstOrDefault(r =>
            (title.Length >= 8 && string.Equals(r.Summary.Title, title, StringComparison.OrdinalIgnoreCase)) ||
            (doi.Length > 0 && string.Equals(r.Doi, doi, StringComparison.OrdinalIgnoreCase)));
        _insight.Set(dup?.Summary.Title, DemoPublicationStore.GetAllRecords().Count, _cboQuartile.SelectedIndex);
    }

    private void ClearForm()
    {
        foreach (var tb in new[] { _txtDoi, _txtBib, _txtTitle, _txtTitleVi, _txtVenue, _txtVolume, _txtIssue, _txtPages, _txtIssn, _txtIf, _txtAbstract, _txtKeywords }) tb.Clear();
        _cboType.SelectedIndex = 0;
        _cboQuartile.SelectedIndex = 4;
        _numYear.Value = DateTime.Now.Year;
        _authors.Rows.Clear();
        var me = AppSession.CurrentUser?.FullName;
        if (me is not null) _authors.Rows.Add(1, me, CreditRoles[0], true, "100");
        SetDoiStatus("Chưa trích nạp. Nhập DOI rồi bấm Lấy dữ liệu (cần Internet).", TextSecond);
        SetStatus("", Info);
        UpdateSummary();
    }

    private void SetStatus(string text, Color color) => _actions.SetStatus(text, color);
    private void SetDoiStatus(string text, Color color) { _doiStatus.Text = text; _doiStatus.ForeColor = color; }

    private async Task FetchAsync()
    {
        var doi = _txtDoi.Text.Trim();
        if (doi.Length == 0) { SetDoiStatus("⚠ Hãy nhập mã DOI trước.", Error); return; }
        SetDoiStatus("Đang lấy thông tin từ Crossref...", Info);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            var service = AppSession.GetService<IPublicationService>();
            ExternalMetadataDto meta;
            if (service is not null)
                meta = await service.FetchMetadataFromDoiAsync(doi);
            else
            {
                using var http = new HttpClient { Timeout = CrossrefClient.RequestTimeout };
                meta = await new CrossrefClient(http, NullLogger<CrossrefClient>.Instance).FetchByDoiAsync(doi);
            }
            Fill(meta.Title, meta.VenueName, meta.PublicationYear, meta.Volume, meta.Issue, meta.Pages, meta.Issn, meta.Authors);
            SetDoiStatus($"✓ Đã nạp siêu dữ liệu thành công ({sw.Elapsed.TotalSeconds:0.00}s) — {meta.Authors.Count} tác giả. Hãy kiểm tra lại.", Success);
        }
        catch (Exception ex)
        {
            SetDoiStatus("⚠ Không lấy được DOI: " + ex.Message, Error);
        }
    }

    private void Fill(string? title, string? venue, int? year, string? vol, string? issue, string? pages, string? issn, IReadOnlyList<string> authors)
    {
        if (!string.IsNullOrWhiteSpace(title)) _txtTitle.Text = title;
        if (!string.IsNullOrWhiteSpace(venue)) _txtVenue.Text = venue;
        if (year is int y && y >= _numYear.Minimum && y <= _numYear.Maximum) _numYear.Value = y;
        _txtVolume.Text = vol ?? ""; _txtIssue.Text = issue ?? ""; _txtPages.Text = pages ?? ""; _txtIssn.Text = issn ?? "";
        if (authors.Count > 0)
        {
            _authors.Rows.Clear();
            int share = 100 / authors.Count;
            for (int i = 0; i < authors.Count; i++)
                _authors.Rows.Add(i + 1, authors[i], i == 0 ? CreditRoles[0] : CreditRoles[4], i == 0,
                    (i == 0 ? 100 - share * (authors.Count - 1) : share).ToString());
        }
        UpdateSummary();
    }

    /// <summary>Bóc tách một mục BibTeX đơn giản (title, journal/booktitle, year, volume, number, pages, doi, issn, author).</summary>
    private void ParseBibtex()
    {
        var src = _txtBib.Text;
        string? Get(string key)
        {
            var m = Regex.Match(src, key + @"\s*=\s*[{""](?<v>(?:[^{}""]|\{[^{}]*\})*)[}""]", RegexOptions.IgnoreCase);
            return m.Success ? Regex.Replace(m.Groups["v"].Value, @"[{}]", "").Trim() : null;
        }
        var title = Get("title");
        if (title is null) { SetStatus("⚠ Không tìm thấy trường title trong BibTeX.", Error); return; }
        bool conf = Regex.IsMatch(src, @"@inproceedings", RegexOptions.IgnoreCase);
        _cboType.SelectedIndex = conf ? 1 : 0;
        int? year = int.TryParse(Get("year"), out var yy) ? yy : null;
        var authors = (Get("author") ?? "").Split(" and ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(a => a.Contains(',') ? string.Join(" ", a.Split(',').Reverse().Select(s => s.Trim())) : a).ToList();
        Fill(title, Get("journal") ?? Get("booktitle"), year, Get("volume"), Get("number"), Get("pages")?.Replace("--", "–"), Get("issn"), authors);
        if (Get("doi") is { } doi) _txtDoi.Text = doi;
        SetStatus($"✓ Đã bóc tách BibTeX: {authors.Count} tác giả.", Success);
    }

    /// <summary>Kiểm tra hợp lệ; trả về thông báo lỗi đầu tiên hoặc null nếu hợp lệ.</summary>
    private string? ValidateForm()
    {
        if (string.IsNullOrWhiteSpace(_txtTitle.Text)) return "Thiếu tiêu đề.";
        if (string.IsNullOrWhiteSpace(_txtVenue.Text)) return "Thiếu tên tạp chí / hội nghị.";
        if (_txtIf.Text.Trim().Length > 0 && !decimal.TryParse(_txtIf.Text.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out _))
            return "Impact Factor phải là số.";
        var rows = AuthorRows;
        if (rows.Count == 0) return "Cần ít nhất một tác giả.";
        if (rows.Any(r => string.IsNullOrWhiteSpace(r.Cells[1].Value as string))) return "Có tác giả chưa nhập họ tên.";
        if (!rows.Any(r => r.Cells[3].Value is true)) return "Cần chọn ít nhất một tác giả liên hệ.";
        decimal sum = 0;
        foreach (var r in rows)
        {
            if (!decimal.TryParse(r.Cells[4].Value?.ToString(), out var p) || p < 0) return "% đóng góp phải là số không âm.";
            sum += p;
        }
        return sum == 100 ? null : $"Tổng % đóng góp đang là {sum}%, cần đúng 100%.";
    }

    private async Task SubmitAsync()
    {
        if (ValidateForm() is { } err) { SetStatus("⚠ " + err, Error); return; }

        var service = AppSession.GetService<IPublicationService>();
        if (service is null || AppSession.CurrentUser is not { } me)
        {
            SetStatus("✓ Hợp lệ — đã gửi thẩm định (chế độ Demo, không lưu vào CSDL).", Success);
            return;
        }

        // Tác giả trong hệ thống: người đang đăng nhập (đồng tác giả ngoài trường chưa có tài khoản).
        var rows = AuthorRows;
        var mine = rows.FirstOrDefault(r => string.Equals(r.Cells[1].Value as string, me.FullName, StringComparison.OrdinalIgnoreCase)) ?? rows[0];
        string original = _txtTitle.Text.Trim(), vi = _txtTitleVi.Text.Trim();
        decimal? impact = decimal.TryParse(_txtIf.Text.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var iff) ? iff : null;
        var keywords = _txtKeywords.Text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var request = new PublicationCreateRequest(
            vi.Length > 0 ? vi : original,
            (PublicationType)_cboType.SelectedIndex,
            _txtVenue.Text.Trim(),
            _cboType.SelectedIndex switch { 0 => VenueType.Journal, 1 => VenueType.Conference, 2 or 3 => VenueType.Book, _ => VenueType.Other },
            (int)_numYear.Value,
            new[] { new AuthorInputDto(me.UserId, mine.Index + 1, mine.Cells[3].Value is true, new[] { mine.Cells[2].Value as string ?? CreditRoles[0] }) },
            TitleEn: vi.Length > 0 ? original : null,
            Abstract: NullIfEmpty(_txtAbstract.Text),
            Keywords: keywords.Length > 0 ? keywords : null,
            VenueQuartile: (VenueQuartile)_cboQuartile.SelectedIndex,
            ImpactFactor: impact,
            Volume: NullIfEmpty(_txtVolume.Text), Issue: NullIfEmpty(_txtIssue.Text), Pages: NullIfEmpty(_txtPages.Text),
            Doi: NullIfEmpty(_txtDoi.Text), Issn: NullIfEmpty(_txtIssn.Text));
        try
        {
            await service.CreateAsync(me.UserId, request);
            SetStatus("✓ Đã gửi, bài báo đang chờ phê duyệt.", Success);
        }
        catch (Exception ex)
        {
            SetStatus("Lỗi khi lưu: " + ex.Message, Error);
        }
    }

    private static string? NullIfEmpty(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.Enter)) { _ = SubmitAsync(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    public void OnNavigatedFrom() { }

    public void OnNavigatedTo(object? parameter = null)
    {
        if (parameter is string doi && doi.StartsWith("10.", StringComparison.Ordinal))
        {
            _txtDoi.Text = doi;
            _ = FetchAsync();
        }
    }

    private static void Setup(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
    }

    // ============================== Khối giao diện ==============================

    /// <summary>Nhãn nhỏ phía trên + ô nhập lấp đầy phần còn lại.</summary>
    private sealed class FieldBox : Panel
    {
        public FieldBox(string label, Control field)
        {
            BackColor = Card;
            field.Dock = DockStyle.Fill;
            Controls.Add(field);
            Controls.Add(new Label { Text = label, Font = SmallBd, ForeColor = label.Contains('*') ? TextPrimary : TextSecond, Dock = DockStyle.Top, Height = 20, UseMnemonic = false });
        }
    }

    /// <summary>Thẻ section đánh số (1, 2, 3...) — tiêu đề vẽ tay, control con đặt qua LayoutFn.</summary>
    private sealed class Section : CardPanel
    {
        private readonly int _no; private readonly string _title, _sub;
        public Action<int>? LayoutFn { get; set; }
        public Section(int no, string title, string sub) { _no = no; _title = title; _sub = sub; Padding = new Padding(0); }
        protected override void OnResize(EventArgs e) { base.OnResize(e); LayoutFn?.Invoke(Width); }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics; Setup(g);
            var b = new Rectangle(18, 18, 20, 20);
            Gfx.FillRR(g, b, 3, Primary);
            Gfx.String(g, _no.ToString(), CaptionBd, Color.White, b, StringAlignment.Center);
            Gfx.String(g, _title, Title, TextPrimary, new Rectangle(46, 16, Width - 380, 24));
            Gfx.String(g, _sub, Caption, _sub.StartsWith("(*)") ? Secondary : TextMuted, new Rectangle(46, 38, Width - 380, 16));
        }
    }

    /// <summary>Thẻ nguồn trích xuất (DOI / BibTeX).</summary>
    private sealed class SourceCard : Panel
    {
        private readonly IconId _icon; private readonly string _title, _tag, _desc;
        public Action<int>? LayoutFn { get; set; }
        public SourceCard(IconId icon, string title, string tag, string desc)
        {
            _icon = icon; _title = title; _tag = tag; _desc = desc;
            BackColor = Card; DoubleBuffered = true;
        }
        protected override void OnResize(EventArgs e) { base.OnResize(e); LayoutFn?.Invoke(Width); Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Setup(g);
            Gfx.DrawRR(g, new Rectangle(0, 0, Width - 1, Height - 1), 6, Border);
            Icons.Draw(g, _icon, 14, 14, 18, Secondary);
            int tw = (int)Gfx.Measure(g, _title, BodyBd).Width + 4;
            Gfx.String(g, _title, BodyBd, TextPrimary, new Rectangle(38, 12, tw, 22));
            var tag = new Rectangle(38 + tw + 8, 15, (int)Gfx.Measure(g, _tag, MicroBold).Width + 14, 16);
            Gfx.FillRR(g, tag, 3, ErrorCont);
            Gfx.String(g, _tag, MicroBold, Secondary, tag, StringAlignment.Center);
            Gfx.String(g, _desc, Caption, TextSecond, new Rectangle(14, 38, Width - 28, 32), StringAlignment.Near, StringAlignment.Near);
        }
    }

    // ---- Tiêu đề trang ----
    private sealed class HeaderBar : EpuPanel
    {
        public event Action? ResetClicked;
        private readonly FlatButton _reset = PageKit.Button("Đặt lại", false, 100, IconId.Sync);
        public HeaderBar()
        {
            Controls.Add(_reset);
            _reset.Clicked += (_, __) => ResetClicked?.Invoke();
            Height = 82;
        }
        protected override void OnResize(EventArgs e) { base.OnResize(e); if (_reset is not null) _reset.Location = new Point(Width - _reset.Width, 26); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Setup(g);
            Gfx.String(g, "EPU Research Hub  ›  Tác vụ GV & SV  ›", Caption, TextMuted, new Rectangle(0, 0, 220, 16));
            Gfx.String(g, "Thêm mới / Chỉnh sửa ấn phẩm khoa học", CaptionBd, TextPrimary, new Rectangle(204, 0, 300, 16));
            Gfx.String(g, "TRÌNH BIÊN SOẠN ẤN PHẨM KHOA HỌC THÔNG MINH", H2, Primary, new Rectangle(0, 20, Width - 120, 30));
            int x = 0;
            foreach (var (t, dark) in new[] { ("FR-PUB-01", true), ("FR-PUB-07", true), ("Chế độ: Thêm mới · Soát xét DOI", false) })
            {
                int w = (int)Gfx.Measure(g, t, MicroBold).Width + 16;
                var r = new Rectangle(x, 56, w, 18);
                Gfx.FillRR(g, r, 3, dark ? Primary : SurfaceAlt);
                Gfx.String(g, t, MicroBold, dark ? Color.White : TextSecond, r, StringAlignment.Center);
                x += w + 6;
            }
        }
    }

    // ---- Kiểm tra trùng lặp + dự báo quyền lợi ----
    private sealed class InsightRow : EpuPanel
    {
        private string? _dup; private int _total, _quartile = 4;
        private static readonly (int Hours, decimal Score)[] Benefit = { (250, 18.4m), (180, 12.6m), (120, 8.2m), (80, 5.1m), (40, 2.0m) };
        public InsightRow() { Height = 96; }
        public void Set(string? dup, int total, int quartile) { _dup = dup; _total = total; _quartile = Math.Clamp(quartile, 0, 4); Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Setup(g);
            int rw = 330, lw = Width - rw - 14;
            var l = new Rectangle(0, 0, lw, Height - 1);
            bool ok = _dup is null;
            Gfx.FillRR(g, l, 8, ok ? SuccessTint : ErrorCont);
            Gfx.DrawRR(g, l, 8, ok ? WithAlpha(Success, 80) : WithAlpha(Error, 80));
            var ic = new Rectangle(16, 18, 34, 34);
            using (var b = new SolidBrush(ok ? Success : Error)) g.FillEllipse(b, ic);
            Icons.Draw(g, ok ? IconId.Shield : IconId.Bell, ic.X + 8, ic.Y + 8, 18, Color.White);
            string head = ok ? "Kiểm tra trùng lặp CSDL EPU: Hợp lệ" : "Kiểm tra trùng lặp CSDL EPU: Phát hiện trùng";
            int hw = (int)Gfx.Measure(g, head, BodyBd).Width + 4;
            Gfx.String(g, head, BodyBd, TextPrimary, new Rectangle(62, 14, hw, 22));
            var tag = new Rectangle(62 + hw + 8, 17, 86, 16);
            Gfx.FillRR(g, tag, 3, ok ? Success : Error);
            Gfx.String(g, ok ? "100% Unique" : "Trùng lặp", MicroBold, Color.White, tag, StringAlignment.Center);
            Gfx.String(g, ok
                    ? $"Không phát hiện trùng lặp tiêu đề hoặc DOI trong {_total:N0} ấn phẩm hiện hành tại EPU Research Hub. Đủ điều kiện khởi tạo hồ sơ xét duyệt."
                    : $"Ấn phẩm đã tồn tại: \"{_dup}\". Vui lòng kiểm tra lại trước khi gửi.",
                Small, TextSecond, new Rectangle(62, 38, lw - 80, 44), StringAlignment.Near, StringAlignment.Near);

            var r = new Rectangle(lw + 14, 0, rw - 1, Height - 1);
            Gfx.FillRR(g, r, 8, Primary);
            Gfx.String(g, "DỰ BÁO QUYỀN LỢI (ƯỚC TÍNH)", MicroBold, OnPrimaryCont, new Rectangle(r.X + 14, r.Y + 10, 200, 14));
            var qt = new Rectangle(r.Right - 82, r.Y + 9, 70, 16);
            Gfx.FillRR(g, qt, 3, Secondary);
            Gfx.String(g, _quartile < 4 ? $"Scopus Q{_quartile + 1}" : "Chưa xếp", MicroBold, Color.White, qt, StringAlignment.Center);
            var (h, s) = Benefit[_quartile];
            var cells = new[] { ("Giờ NCKH", $"+{h} h"), ("Hệ số", $"×{(4 - Math.Min(_quartile, 3)) * 0.25 + 0.5:0.00}"), ("Điểm MCDA", $"+{s:0.00}") };
            int cw = (r.Width - 28) / 3;
            for (int i = 0; i < 3; i++)
            {
                var c = new Rectangle(r.X + 14 + i * cw, r.Y + 32, cw - 6, 52);
                Gfx.FillRR(g, c, 4, PrimaryCont);
                Gfx.String(g, cells[i].Item1, Caption, OnPrimaryCont, new Rectangle(c.X, c.Y + 4, c.Width, 16), StringAlignment.Center);
                Gfx.String(g, cells[i].Item2, Title, Color.White, new Rectangle(c.X, c.Y + 22, c.Width, 24), StringAlignment.Center);
            }
        }
    }

    // ---- Thanh hành động cuối trang ----
    private sealed class ActionBar : CardPanel
    {
        public event Action? SubmitClicked, ResetClicked;
        private readonly FlatButton _submit = new() { Text = "NỘP THẨM ĐỊNH   [Ctrl+Enter]", Icon = IconId.ArrowRight, Fill = Secondary, HoverFill = SecondaryHover, TextColor = Color.White, TextFont = SmallBd, Size = new Size(240, 38) };
        private readonly FlatButton _reset = PageKit.Button("Hủy bỏ / Làm mới", false, 150);
        private int _pct; private string _status = ""; private Color _statusColor = Info;

        public ActionBar()
        {
            Height = 70; Padding = new Padding(0);
            _submit.Clicked += (_, __) => SubmitClicked?.Invoke();
            _reset.Clicked += (_, __) => ResetClicked?.Invoke();
            _reset.Height = 38;
            Controls.AddRange(new Control[] { _submit, _reset });
        }

        public void SetProgress(int pct) { _pct = Math.Clamp(pct, 0, 100); Invalidate(); }
        public void SetStatus(string s, Color c) { _status = s; _statusColor = c; Invalidate(); }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_submit is null) return;
            _submit.Location = new Point(Width - _submit.Width - 16, 16);
            _reset.Location = new Point(_submit.Left - _reset.Width - 10, 16);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics; Setup(g);
            var ring = new Rectangle(16, 12, 46, 46);
            using (var p = new Pen(SurfaceAlt, 5)) g.DrawEllipse(p, Rectangle.Inflate(ring, -3, -3));
            using (var p = new Pen(_pct == 100 ? Success : Warning, 5)) g.DrawArc(p, Rectangle.Inflate(ring, -3, -3), -90, 360f * _pct / 100);
            Gfx.String(g, _pct + "%", CaptionBd, _pct == 100 ? Success : Warning, ring, StringAlignment.Center);
            Gfx.String(g, $"Hồ sơ hoàn chỉnh {_pct}%", BodyBd, TextPrimary, new Rectangle(74, 12, 300, 20));
            Gfx.String(g, _pct == 100 ? "Đã điền đủ các mục bắt buộc • Sẵn sàng nộp" : "Cần tiêu đề, tạp chí, tác giả và tổng tỷ lệ đóng góp = 100%",
                Caption, TextSecond, new Rectangle(74, 32, 340, 16));
            if (_status.Length > 0)
                Gfx.String(g, _status, SmallBd, _statusColor, new Rectangle(420, 0, _reset.Left - 430, Height));
        }
    }
}

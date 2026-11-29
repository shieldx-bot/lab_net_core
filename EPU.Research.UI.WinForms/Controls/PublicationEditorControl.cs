using System.Drawing;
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
/// Thêm bài báo (FR-PUB-01/07): nhập DOI → lấy metadata Crossref, sửa thông tin thư mục,
/// khai báo tác giả theo CRediT, kiểm tra hợp lệ rồi Gửi duyệt.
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

    private readonly TextBox _txtDoi = Box(260);
    private readonly TextBox _txtTitle = Box(0), _txtVenue = Box(0), _txtVolume = Box(0), _txtIssue = Box(0), _txtPages = Box(0), _txtIssn = Box(0);
    private readonly ComboBox _cboType = PageKit.Combo(0, "Bài báo tạp chí", "Bài báo hội nghị", "Sách", "Chương sách", "Luận văn", "Báo cáo kỹ thuật");
    private readonly ComboBox _cboQuartile = PageKit.Combo(0, "Q1", "Q2", "Q3", "Q4", "Không xếp hạng");
    private readonly NumericUpDown _numYear = new() { Minimum = 1950, Maximum = DateTime.Now.Year + 1, Value = DateTime.Now.Year, Font = Body, Dock = DockStyle.Fill };
    private readonly DataGridView _authors = PageKit.Grid();
    private readonly Label _lblStatus = PageKit.Text("", SmallBd, Info);

    public PublicationEditorControl()
    {
        Dock = DockStyle.Fill;
        BackColor = Surface;
        Font = Body;
        Padding = PageKit.PagePadding;

        var fetch = PageKit.Button("Lấy thông tin", true, 130, IconId.Search);
        fetch.Clicked += async (_, __) => await FetchAsync();
        _txtDoi.PlaceholderText = "VD: 10.1109/ACCESS.2023.3245678";

        // ----- Bảng thông tin thư mục (2 cột nhãn/ô) -----
        var form = new TableLayoutPanel { Dock = DockStyle.Top, Height = 150, ColumnCount = 6, BackColor = Card, Padding = new Padding(0, 4, 0, 0) };
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70));
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        AddRow(form, 0, ("Tiêu đề *", _txtTitle, 5));
        AddRow(form, 1, ("Tạp chí/HN *", _txtVenue, 1), ("Loại", _cboType, 1), ("Hạng", _cboQuartile, 1));
        AddRow(form, 2, ("Năm *", _numYear, 1), ("Tập / Số", Pair(_txtVolume, _txtIssue), 1), ("Trang", _txtPages, 1));
        AddRow(form, 3, ("ISSN", _txtIssn, 1));

        var infoCard = new CardPanel { Dock = DockStyle.Top, Height = 196 };
        infoCard.Controls.Add(form);
        infoCard.Controls.Add(Section("Thông tin thư mục"));

        // ----- Bảng tác giả CRediT -----
        _authors.ReadOnly = false;
        _authors.AllowUserToAddRows = true;
        _authors.AllowUserToDeleteRows = true;
        _authors.SelectionMode = DataGridViewSelectionMode.CellSelect;
        _authors.Col("Thứ tự", 45, true).ReadOnly = true;
        _authors.Col("Họ và tên tác giả", 190);
        var role = new DataGridViewComboBoxColumn { HeaderText = "Vai trò CRediT", FillWeight = 150, FlatStyle = FlatStyle.Flat };
        role.Items.AddRange(CreditRoles);
        _authors.Columns.Add(role);
        _authors.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Liên hệ", FillWeight = 50 });
        _authors.Col("% đóng góp", 65, true);
        _authors.RowsAdded += (_, __) => Renumber();
        _authors.RowsRemoved += (_, __) => Renumber();

        var authorsCard = new CardPanel { Dock = DockStyle.Fill };
        authorsCard.Controls.Add(_authors);
        authorsCard.Controls.Add(Section("Tác giả & vai trò đóng góp (CRediT) — gõ vào dòng trống cuối để thêm"));

        // ----- Nút hành động -----
        var submit = PageKit.Button("Gửi duyệt", true, 120);
        var clear = PageKit.Button("Làm mới form", false, 120);
        submit.Clicked += async (_, __) => await SubmitAsync();
        clear.Clicked += (_, __) => ClearForm();
        var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 50, Padding = new Padding(0, 12, 0, 0) };
        actions.Controls.AddRange(new Control[] { submit, clear, _lblStatus });

        Controls.Add(PageKit.Header("Thêm bài báo (Smart DOI)",
            "Nhập DOI để tự điền thông tin từ Crossref, kiểm tra lại rồi gửi quản trị viên phê duyệt."));
        Controls.Add(PageKit.Toolbar(PageKit.Text("Mã DOI:", SmallBd, TextPrimary), _txtDoi, fetch));
        Controls.Add(infoCard);
        Controls.Add(new Panel { Dock = DockStyle.Top, Height = 12 });
        Controls.Add(actions);
        Controls.Add(authorsCard);
        PageKit.FinishLayout(this);

        ClearForm();
    }

    private static TextBox Box(int width) => new() { Font = Body, Width = width, Dock = width == 0 ? DockStyle.Fill : DockStyle.None, Margin = new Padding(0, 2, 8, 0) };

    private static Label Section(string text) =>
        new() { Text = text, Font = Title, ForeColor = Primary, Dock = DockStyle.Top, Height = 30 };

    private static Control Pair(Control a, Control b)
    {
        var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = Padding.Empty };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        t.Controls.Add(a, 0, 0); t.Controls.Add(b, 1, 0);
        return t;
    }

    private static void AddRow(TableLayoutPanel t, int row, params (string Label, Control Field, int Span)[] cells)
    {
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        int col = 0;
        foreach (var (label, field, span) in cells)
        {
            t.Controls.Add(new Label { Text = label, Font = SmallBd, ForeColor = TextSecond, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, col, row);
            field.Dock = DockStyle.Fill;
            t.Controls.Add(field, col + 1, row);
            t.SetColumnSpan(field, span);
            col += 1 + span;
        }
    }

    private void Renumber()
    {
        for (int i = 0; i < _authors.Rows.Count; i++)
            if (!_authors.Rows[i].IsNewRow) _authors.Rows[i].Cells[0].Value = i + 1;
    }

    private void ClearForm()
    {
        foreach (var tb in new[] { _txtDoi, _txtTitle, _txtVenue, _txtVolume, _txtIssue, _txtPages, _txtIssn }) tb.Clear();
        _cboType.SelectedIndex = 0;
        _cboQuartile.SelectedIndex = 4;
        _numYear.Value = DateTime.Now.Year;
        _authors.Rows.Clear();
        var me = AppSession.CurrentUser?.FullName;
        if (me is not null) _authors.Rows.Add(1, me, CreditRoles[0], true, "100");
        SetStatus("", Info);
    }

    private void SetStatus(string text, Color color) { _lblStatus.Text = text; _lblStatus.ForeColor = color; }

    private async Task FetchAsync()
    {
        var doi = _txtDoi.Text.Trim();
        if (doi.Length == 0) { SetStatus("Hãy nhập mã DOI trước.", Error); return; }
        SetStatus("Đang lấy thông tin từ Crossref...", Info);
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

            _txtTitle.Text = meta.Title;
            _txtVenue.Text = meta.VenueName ?? "";
            if (meta.PublicationYear is int y && y >= _numYear.Minimum && y <= _numYear.Maximum) _numYear.Value = y;
            _txtVolume.Text = meta.Volume ?? "";
            _txtIssue.Text = meta.Issue ?? "";
            _txtPages.Text = meta.Pages ?? "";
            _txtIssn.Text = meta.Issn ?? "";
            if (meta.Authors.Count > 0)
            {
                _authors.Rows.Clear();
                int share = 100 / meta.Authors.Count;
                for (int i = 0; i < meta.Authors.Count; i++)
                    _authors.Rows.Add(i + 1, meta.Authors[i], i == 0 ? CreditRoles[0] : CreditRoles[4], i == 0,
                        (i == 0 ? 100 - share * (meta.Authors.Count - 1) : share).ToString());
            }
            SetStatus($"✓ Đã điền thông tin ({meta.Authors.Count} tác giả). Hãy kiểm tra lại.", Success);
        }
        catch (Exception ex)
        {
            SetStatus("Không lấy được DOI: " + ex.Message, Error);
        }
    }

    /// <summary>Kiểm tra hợp lệ; trả về thông báo lỗi đầu tiên hoặc null nếu hợp lệ.</summary>
    private string? ValidateForm()
    {
        if (string.IsNullOrWhiteSpace(_txtTitle.Text)) return "Thiếu tiêu đề.";
        if (string.IsNullOrWhiteSpace(_txtVenue.Text)) return "Thiếu tên tạp chí / hội nghị.";
        var rows = _authors.Rows.Cast<DataGridViewRow>().Where(r => !r.IsNewRow).ToList();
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
            SetStatus("✓ Hợp lệ — đã gửi duyệt (chế độ Demo, không lưu vào CSDL).", Success);
            return;
        }

        // Tác giả trong hệ thống: người đang đăng nhập (đồng tác giả ngoài trường chưa có tài khoản).
        var rows = _authors.Rows.Cast<DataGridViewRow>().Where(r => !r.IsNewRow).ToList();
        var mine = rows.FirstOrDefault(r => string.Equals(r.Cells[1].Value as string, me.FullName, StringComparison.OrdinalIgnoreCase)) ?? rows[0];
        var request = new PublicationCreateRequest(
            _txtTitle.Text.Trim(),
            (PublicationType)_cboType.SelectedIndex,
            _txtVenue.Text.Trim(),
            _cboType.SelectedIndex switch { 0 => VenueType.Journal, 1 => VenueType.Conference, 2 or 3 => VenueType.Book, _ => VenueType.Other },
            (int)_numYear.Value,
            new[] { new AuthorInputDto(me.UserId, mine.Index + 1, mine.Cells[3].Value is true, new[] { mine.Cells[2].Value as string ?? CreditRoles[0] }) },
            VenueQuartile: (VenueQuartile)_cboQuartile.SelectedIndex,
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

    public void OnNavigatedFrom() { }

    public void OnNavigatedTo(object? parameter = null)
    {
        if (parameter is string doi && doi.StartsWith("10.", StringComparison.Ordinal))
        {
            _txtDoi.Text = doi;
            _ = FetchAsync();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using EPU.Research.Application.DTOs;
using EPU.Research.Domain.Enums;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Controls;

public enum AuthorRoleFilter
{
    All = 0,
    FirstAuthor = 1,
    Corresponding = 2
}

/// <summary>
/// Criteria state extracted from the 280px Faceted Filter Rail.
/// </summary>
public sealed class FacetedFilterCriteria
{
    public string Keyword { get; set; } = string.Empty;
    public HashSet<PublicationType> PubTypes { get; } = new();
    public bool IncludeBookChapter { get; set; }
    public bool IncludePatent { get; set; }
    public bool IncludeReport { get; set; }

    public HashSet<VenueQuartile> Quartiles { get; } = new();
    public bool IncludeDomestic { get; set; }

    public int YearFrom { get; set; } = 2020;
    public int YearTo { get; set; } = 2026;

    public string? DepartmentName { get; set; }
    public Guid? DepartmentId { get; set; }

    public AuthorRoleFilter AuthorRole { get; set; } = AuthorRoleFilter.All;

    public int ActiveFilterCount
    {
        get
        {
            int count = 0;
            if (!string.IsNullOrWhiteSpace(Keyword)) count++;
            count += PubTypes.Count;
            if (IncludePatent) count++;
            if (IncludeReport) count++;
            count += Quartiles.Count;
            if (YearFrom != 2020 || YearTo != 2026) count++;
            if (DepartmentId.HasValue || (!string.IsNullOrEmpty(DepartmentName) && !DepartmentName.Contains("Tất cả", StringComparison.OrdinalIgnoreCase))) count++;
            if (AuthorRole != AuthorRoleFilter.All) count++;
            return count;
        }
    }

    public PublicationSearchFilter ToSearchFilter(int page = 1, int pageSize = 20, PublicationSortBy sortBy = PublicationSortBy.Relevance)
    {
        return new PublicationSearchFilter(
            Keyword: string.IsNullOrWhiteSpace(Keyword) ? null : Keyword.Trim(),
            AuthorName: null,
            VenueNameKeyword: null,
            FieldKeyword: null,
            PubType: PubTypes.Count == 1 ? PubTypes.First() : null,
            VenueType: null,
            VenueQuartile: Quartiles.Count == 1 ? Quartiles.First() : null,
            YearFrom: YearFrom,
            YearTo: YearTo,
            IncludeUnpublished: false,
            SortBy: sortBy,
            Page: page,
            PageSize: pageSize
        );
    }
}

/// <summary>
/// 280px Faceted Filter Rail for Publication Search (Milestone M2).
/// Follows EPU Design System with WCAG 2.1 AAA contrast badges and geometric glyphs.
/// </summary>
public class FacetedFilterRail : EpuPanel
{
    public event Action<FacetedFilterCriteria>? FilterApplied;
    public event Action? FilterReset;

    private readonly Panel _scrollHost = new();
    private readonly TextBox _txtSearch = new();
    private readonly Label _lblActiveCount = new();
    private readonly Label _lblYearSpan = new();

    // Publication Types checkboxes
    private readonly CheckBox _chkJournal = new() { Text = "Bài báo tạp chí", Checked = true };
    private readonly CheckBox _chkConference = new() { Text = "Bài báo hội nghị", Checked = true };
    private readonly CheckBox _chkBook = new() { Text = "Sách & Chương sách", Checked = false };
    private readonly CheckBox _chkPatent = new() { Text = "Sáng chế / SHTT", Checked = false };
    private readonly CheckBox _chkReport = new() { Text = "Báo cáo Đề tài NCKH", Checked = false };

    // Quartiles checkboxes (WCAG AAA)
    private readonly CheckBox _chkQ1 = new() { Checked = true };
    private readonly CheckBox _chkQ2 = new() { Checked = true };
    private readonly CheckBox _chkQ3 = new() { Checked = false };
    private readonly CheckBox _chkQ4 = new() { Checked = false };
    private readonly CheckBox _chkDomestic = new() { Checked = false };

    // Year range inputs
    private readonly NumericUpDown _numYearFrom = new();
    private readonly NumericUpDown _numYearTo = new();

    // Department ComboBox
    private readonly ComboBox _cboDepartment = new();

    // Author Role Radio buttons
    private readonly RadioButton _rbRoleAll = new() { Text = "Tất cả vai trò tác giả", Checked = true };
    private readonly RadioButton _rbRoleFirst = new() { Text = "Chỉ Tác giả chính (First Author)" };
    private readonly RadioButton _rbRoleCorr = new() { Text = "Chỉ Tác giả liên hệ (Corresponding)" };

    // Action buttons
    private readonly FlatButton _btnApply = new();
    private readonly Button _btnReset = new();

    public FacetedFilterRail()
    {
        Width = 280;
        BackColor = Card;
        DoubleBuffered = true;

        InitializeComponents();
    }

    public string Keyword
    {
        get => _txtSearch.Text.Trim();
        set
        {
            _txtSearch.Text = value;
            UpdateActiveCount();
        }
    }

    public void FocusSearchBox()
    {
        _txtSearch.Focus();
        _txtSearch.SelectAll();
    }

    private void InitializeComponents()
    {
        _scrollHost.Dock = DockStyle.Fill;
        _scrollHost.AutoScroll = true;
        _scrollHost.BackColor = Card;
        Controls.Add(_scrollHost);

        int y = 14;
        const int left = 16;
        const int width = 248;

        // ---- 1. TITLE & ACTIVE CHIP COUNTER ----
        var lblTitle = new Label
        {
            Text = "Bộ lọc đa tiêu chí",
            Font = Title,
            ForeColor = TextPrimary,
            Location = new Point(left + 22, y + 2),
            AutoSize = true
        };
        _scrollHost.Controls.Add(lblTitle);

        _lblActiveCount.Font = MicroBold;
        _lblActiveCount.BackColor = SurfaceAlt;
        _lblActiveCount.ForeColor = TextSecond;
        _lblActiveCount.Text = "4 Đang chọn";
        _lblActiveCount.TextAlign = ContentAlignment.MiddleCenter;
        _lblActiveCount.Size = new Size(82, 22);
        _lblActiveCount.Location = new Point(left + width - 82, y);
        _scrollHost.Controls.Add(_lblActiveCount);

        y += 34;

        // ---- 2. SEARCH BOX (TỪ KHÓA & ĐỊNH DANH) ----
        var lblKwHeader = CreateSectionHeader("TỪ KHÓA & ĐỊNH DANH", left, y);
        _scrollHost.Controls.Add(lblKwHeader);
        y += 18;

        var searchPanel = new Panel
        {
            Location = new Point(left, y),
            Size = new Size(width, 34),
            BackColor = SurfaceLow
        };
        searchPanel.Paint += (s, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(0, 0, searchPanel.Width - 1, searchPanel.Height - 1);
            Gfx.DrawRR(g, r, 6, Border);
            Icons.Draw(g, IconId.Search, 8, 9, 15, TextMuted);

            // "Ctrl+F" badge on right
            var badgeRect = new Rectangle(searchPanel.Width - 46, 7, 38, 20);
            Gfx.FillRR(g, badgeRect, 4, Blend(Border, Card, 0.4f));
            Gfx.String(g, "Ctrl+F", MicroBold, TextMuted, badgeRect, StringAlignment.Center);
        };

        _txtSearch.BorderStyle = BorderStyle.None;
        _txtSearch.BackColor = SurfaceLow;
        _txtSearch.ForeColor = TextPrimary;
        _txtSearch.Font = Caption;
        _txtSearch.PlaceholderText = "Tiêu đề, Tác giả, DOI, ISSN...";
        _txtSearch.Location = new Point(28, 9);
        _txtSearch.Size = new Size(searchPanel.Width - 78, 18);
        _txtSearch.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                ExecuteApply();
            }
        };
        _txtSearch.TextChanged += (_, __) => UpdateActiveCount();

        searchPanel.Controls.Add(_txtSearch);
        _scrollHost.Controls.Add(searchPanel);
        y += 42;

        // ---- 3. PUBLICATION TYPES ----
        var lblPubTypeHeader = CreateSectionHeader("LOẠI ẤN PHẨM", left, y);
        _scrollHost.Controls.Add(lblPubTypeHeader);

        var lblSelectAll = new Label
        {
            Text = "Tất cả",
            Font = CaptionBd,
            ForeColor = PrimaryCont,
            Cursor = Cursors.Hand,
            AutoSize = true,
            Location = new Point(left + width - 42, y)
        };
        lblSelectAll.Click += (_, __) => ToggleAllPubTypes();
        _scrollHost.Controls.Add(lblSelectAll);
        y += 22;

        AddPubTypeCheckbox(_chkJournal, "1,240", left, ref y);
        AddPubTypeCheckbox(_chkConference, "412", left, ref y);
        AddPubTypeCheckbox(_chkBook, "86", left, ref y);
        AddPubTypeCheckbox(_chkPatent, "45", left, ref y);
        AddPubTypeCheckbox(_chkReport, "59", left, ref y);
        y += 8;

        // ---- 4. QUARTILES (WCAG AAA & GEOMETRIC GLYPHS) ----
        var lblQuartileHeader = CreateSectionHeader("PHÂN HẠNG QUỐC TẾ (QUARTILE)", left, y);
        _scrollHost.Controls.Add(lblQuartileHeader);
        y += 22;

        AddQuartileRow(_chkQ1, "⯁ Q1", BadgeQ1, "Scopus/ISI Q1", "182", left, ref y);
        AddQuartileRow(_chkQ2, "★ Q2", BadgeQ2, "Scopus/ISI Q2", "154", left, ref y);
        AddQuartileRow(_chkQ3, "● Q3", BadgeQ3, "Scopus/ISI Q3", "68", left, ref y);
        AddQuartileRow(_chkQ4, "■ Q4", BadgeQ4, "Scopus/ISI Q4", "31", left, ref y);
        AddDomesticRow(_chkDomestic, "Tạp chí nội bộ / Trong nước", "805", left, ref y);
        y += 8;

        // ---- 5. PUBLICATION YEAR RANGE ----
        var lblYearHeader = CreateSectionHeader("NĂM XUẤT BẢN", left, y);
        _scrollHost.Controls.Add(lblYearHeader);

        _lblYearSpan.Text = "2020 - 2026";
        _lblYearSpan.Font = SmallBd;
        _lblYearSpan.ForeColor = PrimaryCont;
        _lblYearSpan.AutoSize = true;
        _lblYearSpan.Location = new Point(left + width - 78, y);
        _scrollHost.Controls.Add(_lblYearSpan);
        y += 20;

        // Range Slider Visual Bar
        var sliderBar = new Panel
        {
            Location = new Point(left, y),
            Size = new Size(width, 16),
            BackColor = Color.Transparent
        };
        sliderBar.Paint += (s, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int trackY = 6;
            var fullRect = new Rectangle(0, trackY, sliderBar.Width, 4);
            Gfx.FillRR(g, fullRect, 2, SurfaceAlt);

            int minYear = 1990, maxYear = 2026;
            float span = maxYear - minYear;
            float x1 = Math.Clamp(((float)_numYearFrom.Value - minYear) / span * sliderBar.Width, 0, sliderBar.Width - 12);
            float x2 = Math.Clamp(((float)_numYearTo.Value - minYear) / span * sliderBar.Width, 12, sliderBar.Width);

            var activeRect = new Rectangle((int)x1, trackY, Math.Max(4, (int)(x2 - x1)), 4);
            Gfx.FillRR(g, activeRect, 2, PrimaryCont);

            // Knobs
            Gfx.FillRR(g, new Rectangle((int)x1 - 4, trackY - 4, 12, 12), 6, Color.White);
            Gfx.DrawRR(g, new Rectangle((int)x1 - 4, trackY - 4, 12, 12), 6, PrimaryCont, 2f);

            Gfx.FillRR(g, new Rectangle((int)x2 - 8, trackY - 4, 12, 12), 6, Color.White);
            Gfx.DrawRR(g, new Rectangle((int)x2 - 8, trackY - 4, 12, 12), 6, PrimaryCont, 2f);
        };
        // Kéo núm: chọn núm gần con trỏ nhất rồi cập nhật ô Từ/Đến tương ứng
        sliderBar.Cursor = Cursors.Hand;
        NumericUpDown? dragging = null;
        void DragTo(int mx)
        {
            if (dragging is null) return;
            int year = (int)Math.Round(1990 + Math.Clamp(mx / (float)sliderBar.Width, 0f, 1f) * (2026 - 1990));
            if (dragging == _numYearFrom) year = Math.Min(year, (int)_numYearTo.Value);
            else year = Math.Max(year, (int)_numYearFrom.Value);
            if (dragging.Value != year) dragging.Value = year;
        }
        sliderBar.MouseDown += (_, e) =>
        {
            float w = sliderBar.Width, span = 2026 - 1990;
            float x1 = ((float)_numYearFrom.Value - 1990) / span * w;
            float x2 = ((float)_numYearTo.Value - 1990) / span * w;
            dragging = Math.Abs(e.X - x1) <= Math.Abs(e.X - x2) && !(x1 == x2 && e.X > x2) ? _numYearFrom : _numYearTo;
            DragTo(e.X);
        };
        sliderBar.MouseMove += (_, e) => { if (e.Button == MouseButtons.Left) DragTo(e.X); };
        sliderBar.MouseUp += (_, __) => dragging = null;
        _scrollHost.Controls.Add(sliderBar);
        y += 20;

        // Dual Inputs: Từ & Đến
        int halfW = (width - 8) / 2;
        ConfigureNumericYear(_numYearFrom, 1990, 2026, 2020, "Từ:", left, y, halfW, sliderBar);
        ConfigureNumericYear(_numYearTo, 1990, 2026, 2026, "Đến:", left + halfW + 8, y, halfW, sliderBar);
        y += 38;

        // ---- 6. DEPARTMENT / FACULTY DROPDOWN ----
        var lblDeptHeader = CreateSectionHeader("ĐƠN VỊ / KHOA TRỰC THUỘC", left, y);
        _scrollHost.Controls.Add(lblDeptHeader);
        y += 18;

        _cboDepartment.DropDownStyle = ComboBoxStyle.DropDownList;
        _cboDepartment.Font = Body;
        _cboDepartment.BackColor = SurfaceLow;
        _cboDepartment.ForeColor = TextPrimary;
        _cboDepartment.Location = new Point(left, y);
        _cboDepartment.Size = new Size(width, 32);
        LoadDepartments();
        _cboDepartment.SelectedIndexChanged += (_, __) => UpdateActiveCount();
        _scrollHost.Controls.Add(_cboDepartment);
        y += 42;

        // ---- 7. AUTHOR ROLE RADIO GROUP ----
        var lblRoleHeader = CreateSectionHeader("VAI TRÒ TÁC GIẢ EPU", left, y);
        _scrollHost.Controls.Add(lblRoleHeader);
        y += 18;

        AddRoleRadio(_rbRoleAll, left, ref y);
        AddRoleRadio(_rbRoleFirst, left, ref y);
        AddRoleRadio(_rbRoleCorr, left, ref y);
        y += 8;

        // ---- 8. ACTION BUTTONS ----
        _btnApply.Text = "Áp dụng bộ lọc";
        _btnApply.Icon = IconId.Tune;
        _btnApply.Fill = PrimaryCont;
        _btnApply.HoverFill = Primary;
        _btnApply.TextColor = Color.White;
        _btnApply.Radius = RadiusBtn;
        _btnApply.Location = new Point(left, y);
        _btnApply.Size = new Size(width, 36);
        _btnApply.Clicked += (_, __) => ExecuteApply();
        _scrollHost.Controls.Add(_btnApply);
        y += 42;

        _btnReset.Text = "Đặt lại mặc định";
        _btnReset.FlatStyle = FlatStyle.Flat;
        _btnReset.FlatAppearance.BorderSize = 0;
        _btnReset.BackColor = Color.Transparent;
        _btnReset.ForeColor = TextMuted;
        _btnReset.Font = CaptionBd;
        _btnReset.Cursor = Cursors.Hand;
        _btnReset.Location = new Point(left, y);
        _btnReset.Size = new Size(width, 28);
        _btnReset.MouseEnter += (_, __) => { _btnReset.ForeColor = Secondary; _btnReset.BackColor = SurfaceAlt; };
        _btnReset.MouseLeave += (_, __) => { _btnReset.ForeColor = TextMuted; _btnReset.BackColor = Color.Transparent; };
        _btnReset.Click += (_, __) => ResetDefaults();
        _scrollHost.Controls.Add(_btnReset);
        y += 36;
    }

    private static Label CreateSectionHeader(string text, int x, int y)
    {
        return new Label
        {
            Text = text,
            Font = MicroBold,
            ForeColor = TextMuted,
            Location = new Point(x, y),
            AutoSize = true
        };
    }

    private void AddPubTypeCheckbox(CheckBox chk, string count, int x, ref int y)
    {
        var row = new Panel { Location = new Point(x, y), Size = new Size(248, 24) };
        chk.Font = Body;
        chk.ForeColor = TextPrimary;
        chk.Location = new Point(0, 2);
        chk.Size = new Size(180, 20);
        chk.CheckedChanged += (_, __) => UpdateActiveCount();

        var lblCount = new Label
        {
            Text = count,
            Font = Micro,
            ForeColor = TextMuted,
            Location = new Point(184, 4),
            Size = new Size(64, 18),
            TextAlign = ContentAlignment.MiddleRight
        };

        row.Controls.Add(chk);
        row.Controls.Add(lblCount);
        _scrollHost.Controls.Add(row);
        y += 24;
    }

    private void AddQuartileRow(CheckBox chk, string badgeText, Color badgeColor, string labelText, string count, int x, ref int y)
    {
        var row = new Panel { Location = new Point(x, y), Size = new Size(248, 24) };
        chk.Location = new Point(0, 4);
        chk.Size = new Size(18, 18);
        chk.CheckedChanged += (_, __) => UpdateActiveCount();

        // WCAG AAA Contrast Badge Pill
        var badge = new Panel { Location = new Point(22, 2), Size = new Size(48, 20) };
        badge.Paint += (s, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Gfx.FillRR(g, new Rectangle(0, 0, badge.Width - 1, badge.Height - 1), 4, badgeColor);
            Gfx.String(g, badgeText, MicroBold, Color.White, new Rectangle(0, 0, badge.Width, badge.Height), StringAlignment.Center);
        };

        var lblName = new Label
        {
            Text = labelText,
            Font = SmallBd,
            ForeColor = TextPrimary,
            Location = new Point(74, 3),
            AutoSize = true
        };

        var lblCount = new Label
        {
            Text = count,
            Font = MicroBold,
            ForeColor = badgeColor,
            Location = new Point(190, 3),
            Size = new Size(58, 18),
            TextAlign = ContentAlignment.MiddleRight
        };

        row.Controls.Add(chk);
        row.Controls.Add(badge);
        row.Controls.Add(lblName);
        row.Controls.Add(lblCount);
        _scrollHost.Controls.Add(row);
        y += 25;
    }

    private void AddDomesticRow(CheckBox chk, string labelText, string count, int x, ref int y)
    {
        var row = new Panel { Location = new Point(x, y), Size = new Size(248, 24) };
        chk.Location = new Point(0, 4);
        chk.Size = new Size(18, 18);
        chk.CheckedChanged += (_, __) => UpdateActiveCount();

        var lblName = new Label
        {
            Text = labelText,
            Font = Small,
            ForeColor = TextSecond,
            Location = new Point(22, 3),
            AutoSize = true
        };

        var lblCount = new Label
        {
            Text = count,
            Font = Micro,
            ForeColor = TextMuted,
            Location = new Point(190, 3),
            Size = new Size(58, 18),
            TextAlign = ContentAlignment.MiddleRight
        };

        row.Controls.Add(chk);
        row.Controls.Add(lblName);
        row.Controls.Add(lblCount);
        _scrollHost.Controls.Add(row);
        y += 25;
    }

    private void ConfigureNumericYear(NumericUpDown num, int min, int max, int val, string prefix, int x, int y, int w, Panel sliderBar)
    {
        var panel = new Panel
        {
            Location = new Point(x, y),
            Size = new Size(w, 28),
            BackColor = SurfaceLow
        };
        panel.Paint += (s, e) => Gfx.DrawRR(e.Graphics, new Rectangle(0, 0, w - 1, 27), 4, Border);

        var lbl = new Label
        {
            Text = prefix,
            Font = MicroBold,
            ForeColor = TextMuted,
            Location = new Point(6, 6),
            AutoSize = true
        };

        num.Minimum = min;
        num.Maximum = max;
        num.Value = val;
        num.Font = CaptionBd;
        num.BackColor = SurfaceLow;
        num.BorderStyle = BorderStyle.None;
        num.Location = new Point(36, 6);
        num.Width = w - 42;
        num.ValueChanged += (_, __) =>
        {
            if (num == _numYearFrom && _numYearFrom.Value > _numYearTo.Value)
                _numYearTo.Value = _numYearFrom.Value;
            else if (num == _numYearTo && _numYearTo.Value < _numYearFrom.Value)
                _numYearFrom.Value = _numYearTo.Value;

            _lblYearSpan.Text = $"{_numYearFrom.Value} - {_numYearTo.Value}";
            sliderBar.Invalidate();
            UpdateActiveCount();
        };

        panel.Controls.Add(lbl);
        panel.Controls.Add(num);
        _scrollHost.Controls.Add(panel);
    }

    private void LoadDepartments()
    {
        _cboDepartment.Items.Clear();
        _cboDepartment.Items.Add("-- Tất cả đơn vị EPU --");
        _cboDepartment.Items.Add("Khoa Công nghệ thông tin");
        _cboDepartment.Items.Add("Khoa Hệ thống điện");
        _cboDepartment.Items.Add("Khoa Năng lượng");
        _cboDepartment.Items.Add("Khoa Tự động hóa");
        _cboDepartment.Items.Add("Khoa Điện tử - Viễn thông");
        _cboDepartment.Items.Add("Khoa Kỹ thuật cơ khí");
        _cboDepartment.Items.Add("Khoa Quản trị kinh doanh");
        _cboDepartment.Items.Add("Khoa Khoa học cơ bản");
        _cboDepartment.SelectedIndex = 0;

        // Auto-select if CurrentUser has department
        if (AppSession.CurrentUser?.DepartmentName is { } deptName)
        {
            for (int i = 0; i < _cboDepartment.Items.Count; i++)
            {
                if (string.Equals(_cboDepartment.Items[i]?.ToString(), deptName, StringComparison.OrdinalIgnoreCase))
                {
                    _cboDepartment.SelectedIndex = i;
                    break;
                }
            }
        }
    }

    private void AddRoleRadio(RadioButton rb, int x, ref int y)
    {
        rb.Font = Body;
        rb.ForeColor = TextPrimary;
        rb.Location = new Point(x, y);
        rb.Size = new Size(248, 22);
        rb.CheckedChanged += (_, __) => UpdateActiveCount();
        _scrollHost.Controls.Add(rb);
        y += 24;
    }

    private void ToggleAllPubTypes()
    {
        bool allChecked = _chkJournal.Checked && _chkConference.Checked && _chkBook.Checked && _chkPatent.Checked && _chkReport.Checked;
        _chkJournal.Checked = !allChecked;
        _chkConference.Checked = !allChecked;
        _chkBook.Checked = !allChecked;
        _chkPatent.Checked = !allChecked;
        _chkReport.Checked = !allChecked;
        UpdateActiveCount();
    }

    public FacetedFilterCriteria GetCriteria()
    {
        var c = new FacetedFilterCriteria
        {
            Keyword = _txtSearch.Text.Trim(),
            IncludeBookChapter = _chkBook.Checked,
            IncludePatent = _chkPatent.Checked,
            IncludeReport = _chkReport.Checked,
            IncludeDomestic = _chkDomestic.Checked,
            YearFrom = (int)_numYearFrom.Value,
            YearTo = (int)_numYearTo.Value,
            DepartmentName = _cboDepartment.SelectedIndex > 0 ? _cboDepartment.SelectedItem?.ToString() : null,
            AuthorRole = _rbRoleFirst.Checked ? AuthorRoleFilter.FirstAuthor
                       : _rbRoleCorr.Checked ? AuthorRoleFilter.Corresponding
                       : AuthorRoleFilter.All
        };

        if (_chkJournal.Checked) c.PubTypes.Add(PublicationType.JournalArticle);
        if (_chkConference.Checked) c.PubTypes.Add(PublicationType.ConferencePaper);
        if (_chkBook.Checked) c.PubTypes.Add(PublicationType.Book);
        if (_chkPatent.Checked) c.PubTypes.Add(PublicationType.BookChapter);
        if (_chkReport.Checked) c.PubTypes.Add(PublicationType.TechnicalReport);

        if (_chkQ1.Checked) c.Quartiles.Add(VenueQuartile.Q1);
        if (_chkQ2.Checked) c.Quartiles.Add(VenueQuartile.Q2);
        if (_chkQ3.Checked) c.Quartiles.Add(VenueQuartile.Q3);
        if (_chkQ4.Checked) c.Quartiles.Add(VenueQuartile.Q4);
        if (_chkDomestic.Checked) c.Quartiles.Add(VenueQuartile.NA);

        return c;
    }

    public void ExecuteApply()
    {
        var criteria = GetCriteria();
        UpdateActiveCount();
        FilterApplied?.Invoke(criteria);
    }

    public void ResetDefaults()
    {
        _txtSearch.Text = string.Empty;
        _chkJournal.Checked = true;
        _chkConference.Checked = true;
        _chkBook.Checked = false;
        _chkPatent.Checked = false;
        _chkReport.Checked = false;

        _chkQ1.Checked = true;
        _chkQ2.Checked = true;
        _chkQ3.Checked = false;
        _chkQ4.Checked = false;
        _chkDomestic.Checked = false;

        _numYearFrom.Value = 2020;
        _numYearTo.Value = 2026;
        _cboDepartment.SelectedIndex = 0;
        _rbRoleAll.Checked = true;

        UpdateActiveCount();
        FilterReset?.Invoke();
        ExecuteApply();
    }

    public void RemoveFacet(string facetKind)
    {
        switch (facetKind.ToLowerInvariant())
        {
            case "year":
                _numYearFrom.Value = 1990;
                _numYearTo.Value = 2026;
                break;
            case "quartile":
                _chkQ1.Checked = false;
                _chkQ2.Checked = false;
                _chkQ3.Checked = false;
                _chkQ4.Checked = false;
                _chkDomestic.Checked = false;
                break;
            case "type":
                _chkJournal.Checked = false;
                _chkConference.Checked = false;
                _chkBook.Checked = false;
                _chkPatent.Checked = false;
                _chkReport.Checked = false;
                break;
            case "keyword":
                _txtSearch.Text = string.Empty;
                break;
            case "dept":
                _cboDepartment.SelectedIndex = 0;
                break;
            case "role":
                _rbRoleAll.Checked = true;
                break;
        }
        ExecuteApply();
    }

    private void UpdateActiveCount()
    {
        int count = GetCriteria().ActiveFilterCount;
        _lblActiveCount.Text = $"{count} Đang chọn";
        _lblActiveCount.BackColor = count > 0 ? InfoTint : SurfaceAlt;
        _lblActiveCount.ForeColor = count > 0 ? PrimaryCont : TextSecond;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        // Header Filter Icon (Tune)
        Icons.Draw(g, IconId.Tune, 16, 17, 16, PrimaryCont);

        // Right 1px border separating from results canvas
        using var pen = new Pen(Border, 1);
        g.DrawLine(pen, Width - 1, 0, Width - 1, Height);
    }
}

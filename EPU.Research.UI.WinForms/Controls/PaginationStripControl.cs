using System;
using System.Drawing;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Pagination navigation strip providing sliding page numbers, page size selector,
/// boundary navigation, and jump-to-page input.
/// </summary>
public class PaginationStripControl : UserControl
{
    private int _currentPage = 1;
    private int _totalPages = 1;
    private int _totalCount = 0;
    private int _pageSize = 20;

    public event EventHandler<int>? PageChanged;
    public event EventHandler<int>? PageSizeChanged;

    private readonly Label _lblInfo = new();
    private readonly Label _lblPageSize = new();
    private readonly ComboBox _cboPageSize = new();
    private readonly FlowLayoutPanel _pnlNumericButtons = new();
    private readonly TextBox _txtJump = new();
    private readonly FlatButton _btnJump = new();
    private readonly FlatButton _btnFirst = new();
    private readonly FlatButton _btnPrev = new();
    private readonly FlatButton _btnNext = new();
    private readonly FlatButton _btnLast = new();

    public PaginationStripControl()
    {
        DoubleBuffered = true;
        Height = 54;
        Dock = DockStyle.Bottom;
        BackColor = Card;
        Padding = new Padding(16, 8, 16, 8);

        InitializeControls();
    }

    private void InitializeControls()
    {
        // 1. Record summary
        _lblInfo.AutoSize = true;
        _lblInfo.Font = Small;
        _lblInfo.ForeColor = TextSecond;
        _lblInfo.Location = new Point(16, 18);

        // 2. Page size dropdown
        _lblPageSize.Text = "Dòng/trang:";
        _lblPageSize.Font = Small;
        _lblPageSize.ForeColor = TextMuted;
        _lblPageSize.AutoSize = true;
        _lblPageSize.Location = new Point(280, 18);

        _cboPageSize.DropDownStyle = ComboBoxStyle.DropDownList;
        _cboPageSize.Items.AddRange(new object[] { "20", "50", "100" });
        _cboPageSize.SelectedIndex = 0;
        _cboPageSize.Font = SmallBd;
        _cboPageSize.Size = new Size(58, 26);
        _cboPageSize.Location = new Point(350, 14);
        _cboPageSize.SelectedIndexChanged += (s, e) =>
        {
            if (int.TryParse(_cboPageSize.SelectedItem?.ToString(), out int sz) && sz != _pageSize)
            {
                _pageSize = sz;
                PageSizeChanged?.Invoke(this, _pageSize);
            }
        };

        // 3. Navigation Controls
        _btnFirst.Text = "<<";
        _btnFirst.Size = new Size(34, 30);
        _btnFirst.TextFont = SmallBd;
        _btnFirst.BorderColor = Border;
        _btnFirst.Radius = 4;
        _btnFirst.Clicked += (s, e) => RequestPage(1);

        _btnPrev.Text = "<";
        _btnPrev.Size = new Size(30, 30);
        _btnPrev.TextFont = SmallBd;
        _btnPrev.BorderColor = Border;
        _btnPrev.Radius = 4;
        _btnPrev.Clicked += (s, e) => RequestPage(_currentPage - 1);

        _btnNext.Text = ">";
        _btnNext.Size = new Size(30, 30);
        _btnNext.TextFont = SmallBd;
        _btnNext.BorderColor = Border;
        _btnNext.Radius = 4;
        _btnNext.Clicked += (s, e) => RequestPage(_currentPage + 1);

        _btnLast.Text = ">>";
        _btnLast.Size = new Size(34, 30);
        _btnLast.TextFont = SmallBd;
        _btnLast.BorderColor = Border;
        _btnLast.Radius = 4;
        _btnLast.Clicked += (s, e) => RequestPage(_totalPages);

        _pnlNumericButtons.AutoSize = true;
        _pnlNumericButtons.Height = 32;
        _pnlNumericButtons.WrapContents = false;
        _pnlNumericButtons.BackColor = Color.Transparent;

        // Jump controls
        _txtJump.Size = new Size(42, 24);
        _txtJump.Font = SmallBd;
        _txtJump.TextAlign = HorizontalAlignment.Center;
        _txtJump.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) DoJump(); };

        _btnJump.Text = "Đi";
        _btnJump.Size = new Size(34, 28);
        _btnJump.Fill = SurfaceAlt;
        _btnJump.TextColor = Primary;
        _btnJump.TextFont = SmallBd;
        _btnJump.Radius = 4;
        _btnJump.Clicked += (s, e) => DoJump();

        Controls.Add(_lblInfo);
        Controls.Add(_lblPageSize);
        Controls.Add(_cboPageSize);
        Controls.Add(_btnFirst);
        Controls.Add(_btnPrev);
        Controls.Add(_pnlNumericButtons);
        Controls.Add(_btnNext);
        Controls.Add(_btnLast);
        Controls.Add(_txtJump);
        Controls.Add(_btnJump);
    }

    /// <summary>
    /// Tùy biến danh sách lựa chọn "Dòng/trang" và giá trị mặc định
    /// (vd: BXH MCDA dùng 10/20/50 — mặc định 10 như thiết kế screen_06).
    /// </summary>
    public void ConfigurePageSizes(int[] sizes, int defaultSize)
    {
        _cboPageSize.Items.Clear();
        foreach (var s in sizes) _cboPageSize.Items.Add(s.ToString());
        _pageSize = defaultSize;
        int idx = Array.IndexOf(sizes, defaultSize);
        _cboPageSize.SelectedIndex = idx >= 0 ? idx : 0;
    }

    public void UpdateState(int currentPage, int totalPages, int totalCount, int pageSize)
    {
        _currentPage = Math.Max(1, currentPage);
        _totalPages = Math.Max(1, totalPages);
        _totalCount = totalCount;
        _pageSize = pageSize;

        int from = totalCount == 0 ? 0 : (_currentPage - 1) * _pageSize + 1;
        int to = Math.Min(_currentPage * _pageSize, _totalCount);
        _lblInfo.Text = $"Hiển thị {from:N0} - {to:N0} trong tổng số {_totalCount:N0} kết quả (Trang {_currentPage}/{_totalPages})";

        _btnFirst.Enabled = _currentPage > 1;
        _btnPrev.Enabled = _currentPage > 1;
        _btnNext.Enabled = _currentPage < _totalPages;
        _btnLast.Enabled = _currentPage < _totalPages;

        RebuildNumericButtons();
        PerformCustomLayout();
    }

    private void RebuildNumericButtons()
    {
        _pnlNumericButtons.Controls.Clear();
        int maxButtons = 7;
        int start = 1;
        int end = _totalPages;

        if (_totalPages > maxButtons)
        {
            if (_currentPage <= 4)
            {
                start = 1;
                end = 5;
            }
            else if (_currentPage >= _totalPages - 3)
            {
                start = _totalPages - 4;
                end = _totalPages;
            }
            else
            {
                start = _currentPage - 2;
                end = _currentPage + 2;
            }
        }

        if (start > 1)
        {
            _pnlNumericButtons.Controls.Add(CreatePageBtn(1));
            if (start > 2) _pnlNumericButtons.Controls.Add(CreateEllipsis());
        }

        for (int p = start; p <= end; p++)
        {
            _pnlNumericButtons.Controls.Add(CreatePageBtn(p));
        }

        if (end < _totalPages)
        {
            if (end < _totalPages - 1) _pnlNumericButtons.Controls.Add(CreateEllipsis());
            _pnlNumericButtons.Controls.Add(CreatePageBtn(_totalPages));
        }
    }

    private Control CreatePageBtn(int pageNum)
    {
        bool isActive = pageNum == _currentPage;
        var btn = new FlatButton
        {
            Text = pageNum.ToString(),
            Size = new Size(32, 30),
            Fill = isActive ? PrimaryCont : Card,
            TextColor = isActive ? Color.White : TextPrimary,
            BorderColor = isActive ? PrimaryCont : Border,
            TextFont = isActive ? SmallBd : Small,
            Radius = 4
        };
        btn.Clicked += (s, e) => RequestPage(pageNum);
        return btn;
    }

    private Control CreateEllipsis()
    {
        return new Label
        {
            Text = "...",
            AutoSize = false,
            Size = new Size(20, 30),
            TextAlign = ContentAlignment.MiddleCenter,
            Font = Small,
            ForeColor = TextMuted
        };
    }

    private void RequestPage(int page)
    {
        if (page >= 1 && page <= _totalPages && page != _currentPage)
        {
            PageChanged?.Invoke(this, page);
        }
    }

    private void DoJump()
    {
        if (int.TryParse(_txtJump.Text.Trim(), out int targetPage))
        {
            if (targetPage >= 1 && targetPage <= _totalPages)
            {
                RequestPage(targetPage);
            }
            else
            {
                _txtJump.Text = _currentPage.ToString();
            }
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        PerformCustomLayout();
    }

    private void PerformCustomLayout()
    {
        int right = Width - 16;

        _btnJump.Location = new Point(right - _btnJump.Width, 12);
        _txtJump.Location = new Point(_btnJump.Left - _txtJump.Width - 4, 15);
        right = _txtJump.Left - 12;

        _btnLast.Location = new Point(right - _btnLast.Width, 12);
        _btnNext.Location = new Point(_btnLast.Left - _btnNext.Width - 4, 12);

        int numericW = _pnlNumericButtons.PreferredSize.Width;
        _pnlNumericButtons.Size = new Size(numericW, 32);
        _pnlNumericButtons.Location = new Point(_btnNext.Left - numericW - 4, 11);

        _btnPrev.Location = new Point(_pnlNumericButtons.Left - _btnPrev.Width - 4, 12);
        _btnFirst.Location = new Point(_btnPrev.Left - _btnFirst.Width - 4, 12);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var pen = new Pen(Border, 1);
        e.Graphics.DrawLine(pen, 0, 0, Width, 0);
    }
}

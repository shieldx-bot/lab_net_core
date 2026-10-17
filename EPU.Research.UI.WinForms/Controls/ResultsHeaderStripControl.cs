using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EPU.Research.Domain.Enums;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Controls;

public class FilterChipItem
{
    public string Tag { get; set; } = string.Empty;
    public string DisplayText { get; set; } = string.Empty;
}

/// <summary>
/// Active filter chip pill with interactive [x] remove button.
/// </summary>
public class FilterChipPill : Control
{
    public string ChipTag { get; set; } = string.Empty;
    public event EventHandler<string>? DismissRequested;
    private bool _hoverClose;

    public FilterChipPill(string tag, string text)
    {
        ChipTag = tag;
        Text = text;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
               | ControlStyles.UserPaint | ControlStyles.ResizeRedraw
               | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Height = 26;
        Cursor = Cursors.Default;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        bool inClose = e.X >= Width - 20;
        if (inClose != _hoverClose)
        {
            _hoverClose = inClose;
            Cursor = _hoverClose ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverClose)
        {
            _hoverClose = false;
            Cursor = Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.X >= Width - 22)
        {
            DismissRequested?.Invoke(this, ChipTag);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        Gfx.FillRR(g, r, Height / 2, SurfaceAlt);
        Gfx.DrawRR(g, r, Height / 2, Border);

        // Text
        var textRect = new Rectangle(10, 0, Width - 32, Height);
        Gfx.String(g, Text, Small, TextPrimary, textRect, StringAlignment.Near, StringAlignment.Center);

        // Close 'x' icon
        int closeX = Width - 16;
        int closeY = Height / 2;
        var closeColor = _hoverClose ? Secondary : TextMuted;
        using var pen = new Pen(closeColor, 1.5f);
        g.DrawLine(pen, closeX - 4, closeY - 4, closeX + 4, closeY + 4);
        g.DrawLine(pen, closeX + 4, closeY - 4, closeX - 4, closeY + 4);
    }
}

/// <summary>
/// Top header strip displaying source tabs, response time, active filter chips ribbon, and sorting ComboBox.
/// </summary>
public class ResultsHeaderStripControl : UserControl
{
    public event EventHandler<PublicationSortBy>? SortChanged;
    public event EventHandler? ResetFiltersRequested;
    public event EventHandler<string>? ChipDismissed;
    public event EventHandler<int>? TabChanged;
    public event EventHandler? FilterToggleRequested;

    private readonly Panel _pnlTop = new();
    private readonly Panel _pnlRibbon = new();

    private readonly FlatButton _btnToggleFilter = new();
    private readonly Label _lblDbTab = new();
    private readonly Label _lblDbCount = new();
    private readonly Label _lblExternalTab = new();
    private readonly Pill _pillLiveSync = new();
    private readonly Label _lblTime = new();

    private readonly ComboBox _cboSort = new();
    private readonly FlowLayoutPanel _pnlChips = new();
    private readonly Label _lblChipsTitle = new();
    private readonly FlatButton _btnResetAll = new();

    private int _selectedTab = 0; // 0 = Internal, 1 = External

    public ResultsHeaderStripControl()
    {
        DoubleBuffered = true;
        Height = 84;
        Dock = DockStyle.Top;
        BackColor = Surface;

        InitializeComponents();
    }

    private void InitializeComponents()
    {
        // 1. Source Tab Row (Height = 38)
        _pnlTop.Dock = DockStyle.Top;
        _pnlTop.Height = 38;
        _pnlTop.BackColor = Card;
        _pnlTop.Paint += (s, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Active indicator bar under selected tab
            if (_selectedTab == 0)
            {
                using var brush = new SolidBrush(PrimaryCont);
                g.FillRectangle(brush, 16, _pnlTop.Height - 3, 210, 3);
            }
            else
            {
                using var brush = new SolidBrush(PrimaryCont);
                g.FillRectangle(brush, 246, _pnlTop.Height - 3, 300, 3);
            }

            // Bottom border line
            using var pen = new Pen(Border, 1);
            g.DrawLine(pen, 0, _pnlTop.Height - 1, _pnlTop.Width, _pnlTop.Height - 1);
        };

        _lblDbTab.Text = "Cơ sở Dữ liệu Nội bộ EPU";
        _lblDbTab.Font = SmallBd;
        _lblDbTab.ForeColor = Primary;
        _lblDbTab.Cursor = Cursors.Hand;
        _lblDbTab.AutoSize = true;
        _lblDbTab.Location = new Point(16, 11);
        _lblDbTab.Click += (s, e) => SelectTab(0);

        _lblDbCount.Text = "1,420";
        _lblDbCount.Font = MicroBold;
        _lblDbCount.ForeColor = PrimaryCont;
        _lblDbCount.BackColor = InfoTint;
        _lblDbCount.AutoSize = true;
        _lblDbCount.Location = new Point(176, 11);

        _lblExternalTab.Text = "Tra cứu CSDL Khoa học Quốc tế (Crossref / OpenAlex API)";
        _lblExternalTab.Font = Small;
        _lblExternalTab.ForeColor = TextSecond;
        _lblExternalTab.Cursor = Cursors.Hand;
        _lblExternalTab.AutoSize = true;
        _lblExternalTab.Location = new Point(246, 11);
        _lblExternalTab.Click += (s, e) => SelectTab(1);

        _pillLiveSync.Text = "Live Sync";
        _pillLiveSync.Back = TealTint;
        _pillLiveSync.Fore = Teal;
        _pillLiveSync.Size = new Size(68, 20);
        _pillLiveSync.Location = new Point(570, 9);

        _lblTime.Text = "Thời gian phản hồi: 0.28s";
        _lblTime.Font = Small;
        _lblTime.ForeColor = TextSecond;
        _lblTime.AutoSize = true;
        _lblTime.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _lblTime.Location = new Point(Width - 210, 11);

        _pnlTop.Controls.Add(_lblDbTab);
        _pnlTop.Controls.Add(_lblDbCount);
        _pnlTop.Controls.Add(_lblExternalTab);
        _pnlTop.Controls.Add(_pillLiveSync);
        _pnlTop.Controls.Add(_lblTime);

        // 2. Control & Sorting Ribbon (Height = 46)
        _pnlRibbon.Dock = DockStyle.Fill;
        _pnlRibbon.BackColor = Card;
        _pnlRibbon.Paint += (s, e) =>
        {
            using var pen = new Pen(Border, 1);
            e.Graphics.DrawLine(pen, 0, _pnlRibbon.Height - 1, _pnlRibbon.Width, _pnlRibbon.Height - 1);
        };

        _btnToggleFilter.Text = "Ẩn bộ lọc";
        _btnToggleFilter.Icon = IconId.Tune;
        _btnToggleFilter.Size = new Size(100, 28);
        _btnToggleFilter.Fill = SurfaceLow;
        _btnToggleFilter.TextColor = Primary;
        _btnToggleFilter.BorderColor = Border;
        _btnToggleFilter.Radius = 6;
        _btnToggleFilter.TextFont = SmallBd;
        _btnToggleFilter.Location = new Point(16, 9);
        _btnToggleFilter.Clicked += (s, e) => FilterToggleRequested?.Invoke(this, EventArgs.Empty);

        _lblChipsTitle.Text = "Đang lọc:";
        _lblChipsTitle.Font = SmallBd;
        _lblChipsTitle.ForeColor = TextMuted;
        _lblChipsTitle.AutoSize = true;
        _lblChipsTitle.Location = new Point(126, 14);

        _pnlChips.FlowDirection = FlowDirection.LeftToRight;
        _pnlChips.WrapContents = false;
        _pnlChips.AutoSize = true;
        _pnlChips.Location = new Point(190, 8);
        _pnlChips.Height = 32;
        _pnlChips.BackColor = Color.Transparent;

        _btnResetAll.Text = "Xóa tất cả";
        _btnResetAll.Size = new Size(76, 26);
        _btnResetAll.Fill = Card;
        _btnResetAll.TextColor = Secondary;
        _btnResetAll.BorderColor = Border;
        _btnResetAll.Radius = 4;
        _btnResetAll.TextFont = Small;
        _btnResetAll.Clicked += (s, e) => ResetFiltersRequested?.Invoke(this, EventArgs.Empty);

        // Sorting ComboBox
        var lblSort = new Label
        {
            Text = "Sắp xếp:",
            Font = Small,
            ForeColor = TextSecond,
            AutoSize = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(Width - 290, 14)
        };

        _cboSort.DropDownStyle = ComboBoxStyle.DropDownList;
        _cboSort.Font = Small;
        _cboSort.Size = new Size(220, 26);
        _cboSort.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _cboSort.Location = new Point(Width - 236, 10);
        _cboSort.Items.AddRange(new object[]
        {
            "Mức độ liên quan (Relevance)",
            "Mới nhất trước (Năm giảm dần)",
            "Cũ nhất trước (Năm tăng dần)",
            "Nhiều trích dẫn nhất (Citations)"
        });
        _cboSort.SelectedIndex = 0;
        _cboSort.SelectedIndexChanged += (s, e) =>
        {
            var sort = _cboSort.SelectedIndex switch
            {
                1 => PublicationSortBy.YearDesc,
                2 => PublicationSortBy.YearAsc,
                _ => PublicationSortBy.Relevance
            };
            SortChanged?.Invoke(this, sort);
        };

        _pnlRibbon.Controls.Add(_btnToggleFilter);
        _pnlRibbon.Controls.Add(_lblChipsTitle);
        _pnlRibbon.Controls.Add(_pnlChips);
        _pnlRibbon.Controls.Add(lblSort);
        _pnlRibbon.Controls.Add(_cboSort);

        Controls.Add(_pnlRibbon);
        Controls.Add(_pnlTop);
    }

    private void SelectTab(int index)
    {
        _selectedTab = index;
        if (_selectedTab == 0)
        {
            _lblDbTab.Font = SmallBd;
            _lblDbTab.ForeColor = Primary;
            _lblExternalTab.Font = Small;
            _lblExternalTab.ForeColor = TextSecond;
        }
        else
        {
            _lblExternalTab.Font = SmallBd;
            _lblExternalTab.ForeColor = Primary;
            _lblDbTab.Font = Small;
            _lblDbTab.ForeColor = TextSecond;
        }
        _pnlTop.Invalidate();
        TabChanged?.Invoke(this, index);
    }

    public void SetResponseTime(double seconds)
    {
        _lblTime.Text = $"Thời gian phản hồi: {seconds:0.00}s";
    }

    public void SetTotalCount(int count)
    {
        _lblDbCount.Text = $"{count:N0}";
    }

    public void UpdateFilterChips(FilterChipItem[] chips)
    {
        _pnlChips.Controls.Clear();
        foreach (var item in chips)
        {
            var chipControl = new FilterChipPill(item.Tag, item.DisplayText);
            using var g = CreateGraphics();
            int w = (int)Gfx.Measure(g, item.DisplayText, Small).Width + 38;
            chipControl.Size = new Size(Math.Max(84, w), 26);
            chipControl.DismissRequested += (s, tag) => ChipDismissed?.Invoke(this, tag);
            _pnlChips.Controls.Add(chipControl);
        }

        if (chips.Length > 0)
        {
            _pnlChips.Controls.Add(_btnResetAll);
            _lblChipsTitle.Visible = true;
            _pnlChips.Visible = true;
        }
        else
        {
            _lblChipsTitle.Visible = false;
            _pnlChips.Visible = false;
        }
    }

    public void SetFilterVisibilityState(bool isFilterVisible)
    {
        if (isFilterVisible)
        {
            _btnToggleFilter.Text = "Ẩn bộ lọc";
            _btnToggleFilter.Icon = IconId.Tune;
            _btnToggleFilter.Fill = SurfaceLow;
            _btnToggleFilter.TextColor = Primary;
        }
        else
        {
            _btnToggleFilter.Text = "Hiện bộ lọc";
            _btnToggleFilter.Icon = IconId.Tune;
            _btnToggleFilter.Fill = Card;
            _btnToggleFilter.TextColor = TextPrimary;
        }
        _btnToggleFilter.Invalidate();
    }
}

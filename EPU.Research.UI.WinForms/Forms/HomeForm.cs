using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Controls;
using EPU.Research.UI.WinForms.Data;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Forms;

/// <summary>
/// Màn hình Trang chủ — thành phần ghép: TopBar + SideNav + vùng nội dung cuộn
/// (breadcrumb &amp; tiêu đề, hero, 4 stat cards, danh sách ấn phẩm, cột phải, status bar).
/// Bố cục responsive: hẹp hơn 1180px thì stat cards xếp 2x2, hẹp hơn 1000px thì
/// cột phải được đẩy xuống dưới danh sách ấn phẩm.
/// </summary>
public class HomeForm : Form
{
    // Chrome controls
    private readonly TopBar _topBar = new();
    private readonly SideNav _nav = new();
    private readonly StatusBar _status = new();

    // View Switching Container
    private readonly EpuPanel _contentHost = new();
    private readonly Dictionary<NavView, Control> _viewCache = new();
    private Control? _activeControl;
    private NavView _currentView = NavView.Dashboard;

    // Dashboard View Components (NavView.Dashboard)
    private readonly EpuPanel _scrollHost = new();
    private readonly HeaderBlock _header = new();
    private readonly HeroBanner _hero = new();
    private readonly StatCard[] _stats;
    private readonly PubListBlock _pubList = new();
    private readonly RankingPanel _ranking = new();
    private readonly DataLinksPanel _links = new();
    private readonly NoticePanel _notices = new();

    public NavView CurrentView => _currentView;

    public HomeForm()
    {
        Text = "EPU Research Hub — Trung tâm Nghiên cứu Khoa học & Công nghệ EPU";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1536, 870);
        MinimumSize = new Size(1180, 720);
        BackColor = Surface;
        Font = Body;
        KeyPreview = true;

        _stats = DemoHomeData.Stats.Select(s => new StatCard(s)).ToArray();

        // Menu theo quyền: chỉ Admin / Quản lý KH thấy mục Quản lý người dùng
        SideNav.ConfigureForRole(AppSession.CurrentUser?.Role is
            EPU.Research.Domain.Enums.UserRole.Admin or EPU.Research.Domain.Enums.UserRole.Manager);

        // 1. Wire Navigation and Action Events
        WireEvents();

        // 2. Setup Layout & Chrome Z-order
        Controls.Add(_contentHost);
        Controls.Add(_nav);
        Controls.Add(_topBar);
        Controls.Add(_status);
        _contentHost.BringToFront();

        _contentHost.Dock = DockStyle.Fill;
        _contentHost.BackColor = Surface;

        // 3. Build Dashboard View inside _scrollHost
        _scrollHost.AutoScroll = true;
        _scrollHost.Dock = DockStyle.Fill;
        _scrollHost.Controls.Add(_header);
        _scrollHost.Controls.Add(_hero);
        foreach (var s in _stats) _scrollHost.Controls.Add(s);
        _scrollHost.Controls.Add(_pubList);
        _scrollHost.Controls.Add(_ranking);
        _scrollHost.Controls.Add(_links);
        _scrollHost.Controls.Add(_notices);

        // Pre-cache and activate Dashboard view
        _contentHost.Controls.Add(_scrollHost);
        _viewCache[NavView.Dashboard] = _scrollHost;
        _activeControl = _scrollHost;

        _scrollHost.Resize += (_, __) => { if (_currentView == NavView.Dashboard) Reflow(); };
        Resize += (_, __) => { if (_currentView == NavView.Dashboard) Reflow(); };
        Load += (_, __) => { Reflow(); };
    }

    private void WireEvents()
    {
        // Status bar hints from dashboard controls
        _pubList.Hint += s => _status.SetHint(s);
        _hero.Hint += s => _status.SetHint(s);
        _ranking.Hint += s => _status.SetHint(s);
        _links.Hint += s => _status.SetHint(s);
        _topBar.Hint += s => _status.SetHint(s);

        // A. SideNav Navigation Mapping
        _nav.Navigate += index =>
        {
            switch (index)
            {
                case SideNav.IdxDashboard: SwitchView(NavView.Dashboard); break;
                case SideNav.IdxSearch: SwitchView(NavView.Search); break;
                case SideNav.IdxRanking: SwitchView(NavView.Leaderboard); break;
                case SideNav.IdxReports: SwitchView(NavView.Reports); break;
                case SideNav.IdxEditor: SwitchView(NavView.Editor); break;
                case SideNav.IdxUsers: SwitchView(NavView.Users); break;
                default: SyncSideNavToActiveView(); break;
            }
        };

        // B. Hero Banner Actions
        _hero.SearchSubmitted += keyword => SwitchView(NavView.Search, keyword);
        _hero.ExploreClicked += () => SwitchView(NavView.Search, _hero.SearchKeyword);
        _hero.TopicPillClicked += topic => SwitchView(NavView.Search, topic);
        _hero.FilterClicked += () => SwitchView(NavView.Search, "filter:advanced");

        // C. Dashboard Cards & Buttons
        _pubList.ViewAllClicked += () => SwitchView(NavView.Search);
        _ranking.ViewLeaderboardClicked += () => SwitchView(NavView.Leaderboard);
        _header.AddPubClicked += () => SwitchView(NavView.Editor);
        _pubList.LayoutChanged += Reflow;
        _pubList.DetailRequested += key => SwitchView(NavView.Search, key);
        _header.SyncClicked += async () => await SyncAsync();
        _header.ExportClicked += () =>
        {
            SwitchView(NavView.Reports);
            if (_activeControl is ReportsControl rc) _ = rc.ExportAsync();
        };

        // D. TopBar Global Search & Actions
        _topBar.SearchSubmitted += query => SwitchView(NavView.Search, query);
        _topBar.NotificationClicked += ShowNotifications;
        _topBar.HelpClicked += ShowHelp;
        _topBar.ProfileClicked += ShowProfileMenu;
        _notices.ViewAllClicked += ShowNotifications;
        _links.LinkClicked += OpenExternal;

    }

    /// <summary>
    /// Phím tắt toàn cục. Dùng ProcessCmdKey (chạy trước mọi control con, kể cả ô nhập liệu)
    /// thay cho KeyDown vì KeyDown không tới form khi TextBox/Grid đang giữ focus.
    /// </summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Control | Keys.F:
                if (_activeControl is Controls.PublicationSearchControl) break; // trang Tra cứu tự xử lý (ô từ khóa bên trái)
                _topBar.FocusSearch();
                return true;
            case Keys.Control | Keys.N:
                SwitchView(NavView.Editor);
                return true;
            case Keys.F1:
                ShowHelp();
                return true;
            case Keys.F5:
                _ = SyncAsync();
                return true;
            case Keys.Control | Keys.E:
                SwitchView(NavView.Reports);
                if (_activeControl is ReportsControl rc) _ = rc.ExportAsync();
                return true;
            case Keys.Control | Keys.D1: SwitchView(NavView.Dashboard); return true;
            case Keys.Control | Keys.D2: SwitchView(NavView.Search); return true;
            case Keys.Control | Keys.D3: SwitchView(NavView.Leaderboard); return true;
            case Keys.Control | Keys.D4: SwitchView(NavView.Reports); return true;
            case Keys.Escape:
                if (_currentView != NavView.Dashboard) { SwitchView(NavView.Dashboard); return true; }
                break;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>True khi người dùng chọn Đăng xuất (LoginForm dùng để hiện lại thay vì thoát ứng dụng).</summary>
    public bool LoggingOut { get; private set; }

    private async Task SyncAsync()
    {
        var service = AppSession.GetService<EPU.Research.Application.Services.IPublicationService>();
        if (service is null)
        {
            _status.SetHint("Chế độ Demo: chưa có CSDL nên không có gì để đồng bộ.");
            return;
        }
        _status.SetHint("Đang cập nhật số trích dẫn từ OpenAlex...");
        try
        {
            int n = await service.UpdateCitationsFromOpenAlexAsync();
            _status.SetHint($"Đồng bộ xong: cập nhật {n} ấn phẩm lúc {DateTime.Now:HH:mm}");
        }
        catch (Exception ex)
        {
            _status.SetHint("Đồng bộ thất bại: " + ex.Message);
        }
    }

    private void ShowNotifications()
    {
        var text = string.Join("\n\n", DemoHomeData.Notices.Select(n => $"• {n.Title} [{n.Tag}]\n  {n.Body}"));
        MessageBox.Show(this, text, "Thông báo Quản lý NCKH", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void ShowHelp() => MessageBox.Show(this,
        "EPU Research Hub v1.0.0\n\n" +
        "Ctrl+F   Tìm kiếm toàn cục\n" +
        "Ctrl+N   Thêm bài báo mới\n" +
        "Ctrl+1..4 Trang chủ / Tra cứu / Xếp hạng / Báo cáo\n" +
        "Ctrl+E   Xuất báo cáo CSV\n" +
        "F5       Đồng bộ số trích dẫn\n" +
        "Esc      Quay về Trang chủ\n" +
        "F1       Trợ giúp\n\n" +
        "Tra cứu: dùng bộ lọc bên trái, sao chép trích dẫn APA/BibTeX ở mỗi ấn phẩm.\n" +
        "Xếp hạng: kéo thanh trọng số, bấm đúp một dòng để xem cách tính điểm.",
        "Trợ giúp", MessageBoxButtons.OK, MessageBoxIcon.Information);

    private void ShowProfileMenu()
    {
        var u = AppSession.CurrentUser;
        var menu = new ContextMenuStrip();
        menu.Items.Add("Hồ sơ cá nhân", null, (_, __) => MessageBox.Show(this,
            $"Họ tên: {u?.FullName ?? DemoHomeData.UserName}\nEmail: {u?.Email ?? "—"}\nMã số: {u?.EmployeeId ?? "—"}\n" +
            $"Vai trò: {(u is null ? "—" : DemoPagesData.RoleName(u.Role))}\nĐơn vị: {u?.DepartmentName ?? DemoHomeData.UserUnit}",
            "Hồ sơ cá nhân", MessageBoxButtons.OK, MessageBoxIcon.Information));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Đăng xuất", null, (_, __) => Logout());
        menu.Show(_topBar, new Point(_topBar.Width - 260, _topBar.Height - 4));
    }

    private void Logout()
    {
        if (MessageBox.Show(this, "Đăng xuất khỏi EPU Research Hub?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        LoggingOut = true;
        AppSession.CurrentUser = null;
        Close();
    }

    private void OpenExternal(string url)
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true }); }
        catch (Exception ex) { _status.SetHint("Không mở được liên kết: " + ex.Message); }
    }

    /// <summary>
    /// Chuyển đổi view mượt mà, chống rung nháy (anti-flicker double-buffered transition).
    /// </summary>
    public void SwitchView(NavView view, object? parameter = null, bool forceReload = false)
    {
        if (view == _currentView && !forceReload)
        {
            if (_activeControl is INavigatable curNav)
                curNav.OnNavigatedTo(parameter);
            UpdateStatusHint(view, parameter);
            return;
        }

        _contentHost.SuspendLayout();
        SuspendLayout();
        try
        {
            // 1. Thông báo cho view hiện tại khi rời đi
            if (_activeControl is INavigatable prevNav)
                prevNav.OnNavigatedFrom();

            // 2. Lấy hoặc tạo view mục tiêu
            var targetControl = GetOrCreateView(view, forceReload);

            // 3. Đảm bảo view được gắn vào _contentHost
            if (!_contentHost.Controls.Contains(targetControl))
            {
                targetControl.Dock = DockStyle.Fill;
                _contentHost.Controls.Add(targetControl);
            }

            // 4. Hiển thị view mới và ẩn view cũ (không Clear() để tránh nháy nền)
            targetControl.Visible = true;
            targetControl.BringToFront();

            if (_activeControl != null && _activeControl != targetControl)
            {
                _activeControl.Visible = false;
            }

            // 5. Cập nhật con trỏ trạng thái
            _activeControl = targetControl;
            _currentView = view;

            // 6. Đồng bộ trạng thái trên SideNav
            SyncSideNavToActiveView();

            // 7. Truyền tham số cho view mới
            if (targetControl is INavigatable targetNav)
            {
                targetNav.OnNavigatedTo(parameter);
            }

            // 8. Nếu là Dashboard, tính toán lại bố cục responsive
            if (view == NavView.Dashboard)
            {
                Reflow();
            }

            // 9. Cập nhật Status Bar
            UpdateStatusHint(view, parameter);
        }
        finally
        {
            _contentHost.ResumeLayout(true);
            ResumeLayout(true);
        }
    }

    private Control GetOrCreateView(NavView view, bool forceReload = false)
    {
        if (view == NavView.Dashboard)
            return _scrollHost;

        if (!forceReload && _viewCache.TryGetValue(view, out var cached) && !cached.IsDisposed)
            return cached;

        if (_viewCache.TryGetValue(view, out var old))
        {
            _contentHost.Controls.Remove(old);
            old.Dispose();
            _viewCache.Remove(view);
        }

        Control newView = view switch
        {
            NavView.Search => AppSession.GetService<PublicationSearchControl>() ?? new PublicationSearchControl(),
            NavView.Leaderboard => AppSession.GetService<RankingControl>() ?? new RankingControl(),
            NavView.Editor => AppSession.GetService<PublicationEditorControl>() ?? new PublicationEditorControl(),
            NavView.Reports => new ReportsControl(),
            NavView.Users => new UserManagementControl(),
            _ => throw new ArgumentOutOfRangeException(nameof(view), view, null)
        };

        if (newView is PublicationSearchControl search)
            search.PublicationDetailRequested += async (_, id) =>
            {
                if (!await PublicationDetailDialog.ShowForAsync(this, id))
                    _status.SetHint("Không tìm thấy chi tiết ấn phẩm này.");
            };

        newView.Dock = DockStyle.Fill;
        _viewCache[view] = newView;
        return newView;
    }

    private void SyncSideNavToActiveView()
    {
        int targetIndex = _currentView switch
        {
            NavView.Dashboard => SideNav.IdxDashboard,
            NavView.Search => SideNav.IdxSearch,
            NavView.Leaderboard => SideNav.IdxRanking,
            NavView.Reports => SideNav.IdxReports,
            NavView.Editor => SideNav.IdxEditor,
            NavView.Users => SideNav.IdxUsers,
            _ => SideNav.IdxDashboard
        };
        _nav.SelectIndex(targetIndex, triggerEvent: false);
    }

    private void UpdateStatusHint(NavView view, object? parameter)
    {
        string label = view switch
        {
            NavView.Dashboard => "Trang chủ & Khám phá",
            NavView.Search => "Tra cứu NCKH chuyên sâu" + (parameter is string kw && !string.IsNullOrWhiteSpace(kw) ? $" (Từ khóa: \"{kw}\")" : ""),
            NavView.Leaderboard => "Bảng xếp hạng MCDA toàn trường",
            NavView.Editor => "Thêm bài báo (Smart DOI)",
            NavView.Reports => "Báo cáo & Thống kê",
            NavView.Users => "Quản lý người dùng",
            _ => "Sẵn sàng"
        };
        _status.SetHint($"Đang hiển thị: {label}");
    }

    /// <summary>Tính lại vị trí toàn bộ section trong vùng cuộn theo bề rộng hiện có.</summary>
    private void Reflow()
    {
        if (!_scrollHost.Visible || _scrollHost.ClientSize.Width <= 0) return;

        int w = _scrollHost.ClientSize.Width;
        int cw = Math.Max(1000, w - 2 * ContentPad);
        int x = ContentPad + Math.Max(0, (w - 2 * ContentPad - cw) / 2);

        int y = 8;
        _header.SetBounds(x, y, cw, _header.Height); y += _header.Height + 14;
        _hero.SetBounds(x, y, cw, _hero.Height); y += _hero.Height + Gap;

        // 4 stat cards: 1 hàng nếu đủ rộng, ngược lại 2x2
        int statH = 122;
        if (cw >= 1180)
        {
            int scw = (cw - 3 * Gap) / 4;
            for (int i = 0; i < _stats.Length; i++)
                _stats[i].SetBounds(x + i * (scw + Gap), y, scw, statH);
            y += statH + Gap;
        }
        else
        {
            int scw = (cw - Gap) / 2;
            for (int i = 0; i < _stats.Length; i++)
                _stats[i].SetBounds(x + (i % 2) * (scw + Gap), y + (i / 2) * (statH + Gap), scw, statH);
            y += 2 * statH + 2 * Gap;
        }

        int railW = 424;
        bool twoCols = cw >= 1000;
        int leftW = twoCols ? cw - railW - Gap : cw;
        int pubH = _pubList.TotalHeight;

        _pubList.SetBounds(x, y, leftW, pubH);
        int leftH = pubH;

        if (twoCols)
        {
            int rx = x + leftW + Gap;
            _ranking.SetBounds(rx, y, railW, _ranking.Height);
            _links.SetBounds(rx, y + _ranking.Height + Gap, railW, _links.Height);
            _notices.SetBounds(rx, y + _ranking.Height + _links.Height + 2 * Gap, railW, _notices.Height);
            int railH = _ranking.Height + _links.Height + _notices.Height + 2 * Gap;
            y += Math.Max(leftH, railH) + 20;
        }
        else
        {
            _ranking.SetBounds(x, y + leftH + Gap, cw, _ranking.Height);
            _links.SetBounds(x, y + leftH + _ranking.Height + 2 * Gap, cw, _links.Height);
            _notices.SetBounds(x, y + leftH + _ranking.Height + _links.Height + 3 * Gap, cw, _notices.Height);
            y += leftH + _ranking.Height + _links.Height + _notices.Height + 4 * Gap;
        }

        _scrollHost.AutoScrollMargin = new Size(0, 24);
    }

    /// <summary>Breadcrumb + tiêu đề lớn + nhóm nút hành động bên phải.</summary>
    private class HeaderBlock : EpuPanel
    {
        private readonly FlatButton _sync = new()
        {
            Text = "Đồng bộ dữ liệu", Icon = IconId.Sync, TextFont = SmallBd,
            Fill = Color.White, BorderColor = Border, TextColor = TextSecond, Size = new Size(158, 34)
        };
        private readonly FlatButton _export = new()
        {
            Text = "Xuất báo cáo nhanh", Icon = IconId.Download, TextFont = SmallBd,
            Fill = Color.White, BorderColor = Border, TextColor = TextSecond, Size = new Size(176, 34)
        };
        private readonly FlatButton _add = new()
        {
            Text = "Thêm bài báo mới", Icon = IconId.Plus, TextFont = SmallBd,
            Fill = Secondary, TextColor = Color.White, RightBadge = "Ctrl+N", Size = new Size(206, 34)
        };

        public event Action? SyncClicked, ExportClicked, AddPubClicked;

        public HeaderBlock()
        {
            Height = 64;
            BackColor = Color.Transparent;
            _sync.Clicked += (_, __) => SyncClicked?.Invoke();
            _export.Clicked += (_, __) => ExportClicked?.Invoke();
            _add.Clicked += (_, __) => AddPubClicked?.Invoke();
            Controls.Add(_sync); Controls.Add(_export); Controls.Add(_add);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            _add.Location = new Point(Width - _add.Width, 4);
            _export.Location = new Point(_add.Left - _export.Width - 10, 4);
            _sync.Location = new Point(_export.Left - _sync.Width - 10, 4);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Breadcrumb: EPU Hub › Trang chủ & Khám phá
            Gfx.String(g, "EPU Hub", CaptionBd, Info, new Rectangle(0, 0, 70, 20), StringAlignment.Near);
            Icons.Draw(g, IconId.ChevronRight, 76, 2, 13, TextMuted);
            Gfx.String(g, "Trang chủ & Khám phá", Caption, TextMuted, new Rectangle(96, 0, 200, 20), StringAlignment.Near);

            // Tiêu đề + badge "Hệ thống trọng điểm"
            Gfx.String(g, "Trung tâm Nghiên cứu Khoa học & Công nghệ EPU", H2, TextPrimary,
                new Rectangle(0, 26, Width - 230, 34), StringAlignment.Near);
            int tw = (int)Gfx.Measure(g, "Trung tâm Nghiên cứu Khoa học & Công nghệ EPU", H2).Width;
            var badge = new Rectangle(tw + 18, 33, 150, 23);
            Gfx.FillRR(g, badge, 4, Primary);
            Gfx.String(g, "HỆ THỐNG TRỌNG ĐIỂM", MicroBold, Color.White, badge, StringAlignment.Center);
        }
    }

    /// <summary>
    /// Khối "Ấn phẩm Mới Công bố Gần nhất": tiêu đề + hàng tab lọc + thẻ ấn phẩm
    /// + nút xem toàn bộ (FR-PUB-03: danh sách phân trang OFFSET/FETCH).
    /// </summary>
    private class PubListBlock : EpuPanel
    {
        public event Action<string>? Hint;
        public event Action? ViewAllClicked;
        public event Action? LayoutChanged;
        public event Action<string>? DetailRequested;
        private readonly List<PublicationCard> _cards = new();
        private int _activeTab;

        private Rectangle ViewAllRect => new((Width - 340) / 2, ClientRectangle.Bottom - 50, 340, 38);

        public PubListBlock()
        {
            BackColor = Color.Transparent;
            foreach (var p in DemoHomeData.Publications)
            {
                var c = new PublicationCard(p);
                c.Hint += s => Hint?.Invoke(s);
                c.DetailRequested += id => DetailRequested?.Invoke(id);
                _cards.Add(c);
                Controls.Add(c);
            }
        }

        /// <summary>Tổng cao: header 64 + các thẻ (148 + 12 gap) + nút xem toàn bộ.</summary>
        public int TotalHeight => 84 + Math.Max(1, _cards.Count(c => c.Visible)) * 160 + 58;

        /// <summary>Điều kiện hiển thị thẻ theo tab đang chọn (tab 0 = tất cả).</summary>
        private static bool Matches(int tab, PublicationItem p) => tab switch
        {
            1 => p.Badge.Contains("Scopus") || p.Badge.Contains("ISI"),
            2 => p.FlagText.Contains("Đề tài") || p.FlagText.Contains("Trọng điểm"),
            3 => p.YearLabel.Contains("Kỳ yếu"),
            _ => true
        };

        private void ApplyTab()
        {
            foreach (var c in _cards) c.Visible = Matches(_activeTab, c.Item);
            LayoutCards();
            Invalidate();
            LayoutChanged?.Invoke();
        }

        private void LayoutCards()
        {
            int y = 84;
            foreach (var c in _cards.Where(c => c.Visible)) { c.Location = new Point(0, y); c.Width = Width; y += c.Height + 12; }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutCards();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool overBtn = ViewAllRect.Contains(e.Location);
            bool overTabs = e.Y is > 34 and < 62;
            Cursor = (overBtn || overTabs) ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            Cursor = Cursors.Default;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Icons.Draw(g, IconId.Doc, 2, 4, 18, Secondary);
            Gfx.String(g, "Ấn phẩm Mới Công bố Gần nhất", Title, TextPrimary, new Rectangle(28, 2, 340, 24), StringAlignment.Near);

            // Hàng tab lọc
            int x = 0;
            for (int i = 0; i < DemoHomeData.PubTabs.Length; i++)
            {
                var tab = DemoHomeData.PubTabs[i];
                bool active = i == _activeTab;
                int w = (int)Gfx.Measure(g, tab, SmallBd).Width + 26;
                var tr = new Rectangle(x, 34, w, 28);
                if (active)
                {
                    Gfx.FillRR(g, tr, 6, Primary);
                    Gfx.String(g, tab, SmallBd, Color.White, tr, StringAlignment.Center);
                }
                else
                {
                    Gfx.FillRR(g, tr, 6, Color.White);
                    Gfx.DrawRR(g, tr, 6, Border);
                    Gfx.String(g, tab, Small, TextSecond, tr, StringAlignment.Center);
                }
                x += w + 8;
            }

            if (!_cards.Any(c => c.Visible))
                Gfx.String(g, "Chưa có ấn phẩm nào thuộc nhóm này.", Body, TextMuted, new Rectangle(0, 90, Width, 40), StringAlignment.Center);

            // Nút "Xem toàn bộ" ở đáy block, căn giữa
            var btn = ViewAllRect;
            Gfx.FillRR(g, btn, 8, Color.White);
            Gfx.DrawRR(g, btn, 8, Border);
            string label = DemoHomeData.PubViewAll;
            int lw = (int)Gfx.Measure(g, label, SmallBd).Width;
            Gfx.String(g, label, SmallBd, TextPrimary, new Rectangle(btn.X, btn.Y, btn.Width - 30, btn.Height), StringAlignment.Center);
            Icons.Draw(g, IconId.ArrowRight, btn.Right - 28, btn.Y + 12, 15, TextPrimary);
            _ = lw;
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Y is > 34 and < 62)
            {
                using var mg = CreateGraphics();
                int x = 0;
                for (int i = 0; i < DemoHomeData.PubTabs.Length; i++)
                {
                    int w = (int)Gfx.Measure(mg, DemoHomeData.PubTabs[i], SmallBd).Width + 26;
                    if (e.X >= x && e.X <= x + w)
                    {
                        _activeTab = i;
                        ApplyTab();
                        Hint?.Invoke($"Bộ lọc: {DemoHomeData.PubTabs[i]} — {_cards.Count(c => c.Visible)} ấn phẩm");
                        break;
                    }
                    x += w + 8;
                }
            }
            else if (ViewAllRect.Contains(e.Location) || e.Y > ((Control)this).Height - 52)
            {
                ViewAllClicked?.Invoke();
                Hint?.Invoke("Xem toàn bộ ấn phẩm: danh sách phân trang FR-PUB-03");
            }
        }
    }
}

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
        _notices.Hint += s => _status.SetHint(s);
        _topBar.Hint += s => _status.SetHint(s);

        // A. SideNav Navigation Mapping
        _nav.Navigate += index =>
        {
            switch (index)
            {
                case 0: SwitchView(NavView.Dashboard); break;
                case 1: SwitchView(NavView.Search); break;
                case 2: SwitchView(NavView.Leaderboard); break;
                case 3: SwitchView(NavView.Reporting); break;
                case 4: SwitchView(NavView.Profile); break;
                case 5: SwitchView(NavView.Editor); break;
                case 6: SwitchView(NavView.Projects); break;
                case 7: SwitchView(NavView.Patents); break;
                case 8: SwitchView(NavView.AdvisorMatching); break;
                case 9: SwitchView(NavView.Workload); break;
                case 10: SwitchView(NavView.Approval); break;
                case 11: SwitchView(NavView.AlgorithmConfig); break;
                case 12: SwitchView(NavView.UserManagement); break;
                default:
                    SwitchView(NavView.Dashboard);
                    break;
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
        _header.SyncClicked += () => _status.SetHint("Đang kích hoạt đồng bộ nền Crossref/OpenAlex... — FR-INT-01..04");
        _header.ExportClicked += () => _status.SetHint("Mở hộp thoại xuất báo cáo nhanh CSV/JSON/BibTeX — FR-REPORT-02");

        // D. TopBar Global Search & Actions
        _topBar.SearchSubmitted += query => SwitchView(NavView.Search, query);
        _topBar.NotificationClicked += () => SwitchView(NavView.Notifications);
        _topBar.ProfileClicked += () => SwitchView(NavView.Profile);

        // E. Keyboard Shortcuts
        KeyDown += (_, e) =>
        {
            if (e.Control && e.KeyCode == Keys.F)
            {
                e.SuppressKeyPress = true;
                _topBar.FocusSearch();
            }
            else if (e.Control && e.KeyCode == Keys.N)
            {
                e.SuppressKeyPress = true;
                SwitchView(NavView.Editor);
            }
            else if (e.Control && e.KeyCode == Keys.S && _currentView == NavView.Editor)
            {
                // Màn hình 5: Ctrl+S lưu nháp vào Local Cache
                e.SuppressKeyPress = true;
                if (_viewCache.TryGetValue(NavView.Editor, out var ed) && ed is PublicationEditorControl editor)
                    editor.SaveDraft();
            }
            else if (e.Control && e.KeyCode == Keys.Enter && _currentView == NavView.Editor)
            {
                // Màn hình 5: Ctrl+Enter nộp thẩm định 2 cấp
                e.SuppressKeyPress = true;
                if (_viewCache.TryGetValue(NavView.Editor, out var ed2) && ed2 is PublicationEditorControl editor2)
                    editor2.Submit();
            }
            else if (e.KeyCode == Keys.F1)
            {
                _status.SetHint("F1: Trợ giúp EPU Research Hub v1.0.0");
            }
            else if (e.KeyCode == Keys.Escape)
            {
                // Màn hình 4: Esc quay lại Tra cứu; các view khác quay về Trang chủ
                if (_currentView == NavView.Detail) SwitchView(NavView.Search);
                else if (_currentView != NavView.Dashboard) SwitchView(NavView.Dashboard);
            }
        };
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
            NavView.Search => CreateSearchView(),
            NavView.Leaderboard => CreateLeaderboardView(),
            NavView.Editor => CreateEditorView(),
            NavView.Detail => CreateDetailView(),
            NavView.Profile => CreateProfileView(),
            NavView.Approval => CreateApprovalView(),
            NavView.Reporting => CreateReportingView(),
            NavView.AlgorithmConfig => CreateAlgorithmConfigView(),
            NavView.Projects => CreateProjectsView(),
            NavView.Patents => CreatePatentsView(),
            NavView.AdvisorMatching => CreateAdvisorMatchingView(),
            NavView.Workload => CreateWorkloadView(),
            NavView.Notifications => CreateNotificationsView(),
            NavView.UserManagement => CreateUserManagementView(),
            _ => throw new ArgumentOutOfRangeException(nameof(view), view, null)
        };

        newView.Dock = DockStyle.Fill;
        _viewCache[view] = newView;
        return newView;
    }

    /// <summary>Tạo view Tra cứu và nối sự kiện gợi ý trạng thái xuống StatusBar.
    /// Click “Chi tiết” trên thẻ ấn phẩm sẽ điều hướng sang Màn hình 4 (Hồ sơ chi tiết).</summary>
    private PublicationSearchControl CreateSearchView()
    {
        var search = AppSession.GetService<PublicationSearchControl>() ?? new PublicationSearchControl();
        search.StatusHint += (_, hint) => _status.SetHint(hint);
        search.PublicationDetailRequested += (_, pubId) => SwitchView(NavView.Detail, pubId);
        return search;
    }

    /// <summary>Tạo view Hồ sơ ấn phẩm chi tiết (Màn hình 4 — screen_04).</summary>
    private PublicationDetailControl CreateDetailView()
    {
        var detail = AppSession.GetService<PublicationDetailControl>() ?? new PublicationDetailControl();
        detail.StatusHint += (_, hint) => _status.SetHint(hint);
        detail.BackRequested += () => SwitchView(NavView.Search);
        detail.EditRequested += () => SwitchView(NavView.Editor);
        return detail;
    }

    /// <summary>Tạo view Trình biên soạn ấn phẩm (Màn hình 5 — screen_05).</summary>
    private PublicationEditorControl CreateEditorView()
    {
        var editor = AppSession.GetService<PublicationEditorControl>() ?? new PublicationEditorControl();
        editor.StatusHint += (_, hint) => _status.SetHint(hint);
        editor.CancelRequested += () => SwitchView(NavView.Search);
        // Liên kết chéo Màn hình 5 → 4: "Xem trước hồ sơ" mở Hồ sơ ấn phẩm chi tiết
        editor.PreviewRequested += () => SwitchView(NavView.Detail, editor.CurrentDoiOrTitle);
        return editor;
    }

    /// <summary>Tạo view Bảng xếp hạng MCDA (Màn hình 6 — screen_06).</summary>
    private RankingControl CreateLeaderboardView()
    {
        var ranking = AppSession.GetService<RankingControl>() ?? new RankingControl();
        ranking.StatusHint += (_, hint) => _status.SetHint(hint);
        ranking.ProfileRequested += e => SwitchView(NavView.Profile, $"{e.Name} • {e.EmployeeId}");
        return ranking;
    }

    /// <summary>Tạo view Hồ sơ nhà khoa học (Màn hình 7 — screen_07).</summary>
    private ProfileControl CreateProfileView()
    {
        var profile = AppSession.GetService<ProfileControl>() ?? new ProfileControl();
        profile.StatusHint += (_, hint) => _status.SetHint(hint);
        profile.NewPubRequested += () => SwitchView(NavView.Editor);
        // Liên kết chéo Màn hình 7 → 4: click "Chi tiết" trên danh sách ấn phẩm của hồ sơ
        profile.PublicationDetailRequested += (_, pubId) => SwitchView(NavView.Detail, pubId);
        return profile;
    }

    /// <summary>Tạo view Thẩm định bài nộp 2 cấp (Màn hình 8 — screen_08).</summary>
    private PublicationApprovalControl CreateApprovalView()
    {
        var approval = new PublicationApprovalControl();
        approval.StatusHint += (_, hint) => _status.SetHint(hint);
        approval.OpenDiffRequested += code =>
        {
            using var dlg = new VersionDiffViewerDialog(code);
            dlg.ShowDialog(this);
        };
        // Liên kết chéo Màn hình 8 → 4: mở Hồ sơ ấn phẩm chi tiết của bài đang thẩm định
        approval.OpenDetailRequested += code => SwitchView(NavView.Detail, code);
        return approval;
    }

    /// <summary>Tạo view Báo cáo & Thống kê NCKH (Màn hình 9 — screen_09).</summary>
    private ReportingAnalyticsControl CreateReportingView()
    {
        var reporting = new ReportingAnalyticsControl();
        reporting.StatusHint += (_, hint) => _status.SetHint(hint);
        return reporting;
    }

    /// <summary>Tạo view Cấu hình thuật toán xếp hạng MCDA (Màn hình 10 — screen_10).</summary>
    private AlgorithmConfigControl CreateAlgorithmConfigView()
    {
        var config = new AlgorithmConfigControl();
        config.StatusHint += (_, hint) => _status.SetHint(hint);
        return config;
    }

    /// <summary>Tạo view Quản lý Đề tài & Dự án NCKH (Màn hình 11 — screen_11).</summary>
    private ProjectsManagementControl CreateProjectsView()
    {
        var projects = new ProjectsManagementControl();
        projects.StatusHint += (_, hint) => _status.SetHint(hint);
        return projects;
    }

    /// <summary>Tạo view Sở hữu trí tuệ & Chuyển giao công nghệ (Màn hình 12 — screen_12).</summary>
    private PatentsTechTransferControl CreatePatentsView()
    {
        var patents = new PatentsTechTransferControl();
        patents.StatusHint += (_, hint) => _status.SetHint(hint);
        return patents;
    }

    /// <summary>Tạo view Cổng kết nối Giảng viên & Sinh viên NCKH (Màn hình 13 — screen_13).</summary>
    private AdvisorStudentMatchingControl CreateAdvisorMatchingView()
    {
        var advisor = new AdvisorStudentMatchingControl();
        advisor.StatusHint += (_, hint) => _status.SetHint(hint);
        return advisor;
    }

    /// <summary>Tạo view Tính đổi giờ chuẩn NCKH & Khen thưởng (Màn hình 14 — screen_14).</summary>
    private WorkloadIncentiveControl CreateWorkloadView()
    {
        var workload = new WorkloadIncentiveControl();
        workload.StatusHint += (_, hint) => _status.SetHint(hint);
        return workload;
    }

    /// <summary>Tạo view Thông báo & Phản hồi thẩm định (Màn hình 15 — screen_15).</summary>
    private NotificationsFeedbackControl CreateNotificationsView()
    {
        var notifications = new NotificationsFeedbackControl();
        notifications.StatusHint += (_, hint) => _status.SetHint(hint);
        return notifications;
    }

    /// <summary>Tạo view Quản lý người dùng & Phân quyền (FR-USER-01..04).</summary>
    private UserManagementControl CreateUserManagementView()
    {
        var control = new UserManagementControl();
        control.StatusHint += (_, hint) => _status.SetHint(hint);
        return control;
    }

    private void SyncSideNavToActiveView()
    {
        int targetIndex = _currentView switch
        {
            NavView.Dashboard => 0,
            NavView.Search => 1,
            NavView.Leaderboard => 2,
            NavView.Reporting => 3,
            NavView.Profile => 4,
            NavView.Editor => 5,
            NavView.Projects => 6,
            NavView.Patents => 7,
            NavView.AdvisorMatching => 8,
            NavView.Workload => 9,
            NavView.Approval => 10,
            NavView.AlgorithmConfig => 11,
            NavView.UserManagement => 12,
            NavView.Detail => 1, // hồ sơ chi tiết là view con của Tra cứu → giữ mục Tra cứu sáng
            NavView.Notifications => -1, // view thông báo từ TopBar
            _ => 0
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
            NavView.Reporting => "Báo cáo & Thống kê Khoa học Công nghệ (FR-REPORT-01..05)",
            NavView.Editor => "Trình biên soạn Ấn phẩm thông minh (FR-PUB-01/07)",
            NavView.Detail => "Hồ sơ Ấn phẩm chi tiết (FR-PUB-05/06)",
            NavView.Profile => "Hồ sơ nhà khoa học & Năng lực học thuật (FR-USER-03 // FR-STUD-01)",
            NavView.Approval => "Thẩm định bài nộp 2 cấp & Đối soát minh chứng (FR-PUB-02)",
            NavView.AlgorithmConfig => "Cấu hình thuật toán xếp hạng MCDA (FR-RANK-04/05)",
            NavView.Projects => "Quản lý Đề tài & Dự án NCKH các cấp (RPMS)",
            NavView.Patents => "Sở hữu trí tuệ, Sáng chế & Chuyển giao công nghệ (TTMS)",
            NavView.AdvisorMatching => "Cổng kết nối Giảng viên & Sinh viên NCKH (FR-STUD-01)",
            NavView.Workload => "Tính đổi giờ chuẩn NCKH & Khen thưởng theo QĐ 412 (FR-PUB-06)",
            NavView.Notifications => "Thông báo hệ thống & Phản hồi thẩm định (FR-NOTIF-01)",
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
                _cards.Add(c);
                Controls.Add(c);
            }
        }

        /// <summary>Tổng cao: header 64 + các thẻ (148 + 12 gap) + nút xem toàn bộ.</summary>
        public int TotalHeight => 84 + _cards.Count * 160 + 58;

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            int y = 84;
            foreach (var c in _cards) { c.Location = new Point(0, y); c.Width = Width; y += c.Height + 12; }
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
                        _activeTab = i; Invalidate();
                        Hint?.Invoke($"Bộ lọc: {DemoHomeData.PubTabs[i]} — FR-PUB-03 (OFFSET/FETCH paging)");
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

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
    private readonly TopBar _topBar = new();
    private readonly SideNav _nav = new();
    private readonly StatusBar _status = new();

    private readonly EpuPanel _scrollHost = new(); // host cuộn dọc
    private readonly HeaderBlock _header = new();  // breadcrumb + tiêu đề + nút hành động
    private readonly HeroBanner _hero = new();
    private readonly StatCard[] _stats;
    private readonly PubListBlock _pubList = new();
    private readonly RankingPanel _ranking = new();
    private readonly DataLinksPanel _links = new();
    private readonly NoticePanel _notices = new();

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
        _pubList.Hint += s => _status.SetHint(s);
        _hero.Hint += s => _status.SetHint(s);
        _ranking.Hint += s => _status.SetHint(s);
        _links.Hint += s => _status.SetHint(s);
        _notices.Hint += s => _status.SetHint(s);
        _topBar.Hint += s => _status.SetHint(s);
        _nav.Navigate += i => _status.SetHint($"Điều hướng: {SideNav.Items[i].Label} — màn hình sẽ được bổ sung ở giai đoạn UI tiếp theo");

        // Phím tắt (mô phỏng hành vi thiết kế)
        KeyDown += (_, e) =>
        {
            if (e.Control && e.KeyCode == Keys.F) _status.SetHint("Ctrl+F: ô tìm kiếm toàn cục đã sẵn sàng trên thanh trên");
            else if (e.Control && e.KeyCode == Keys.N) _status.SetHint("Ctrl+N: mở biểu mẫu Thêm bài báo (Smart DOI) — FR-PUB-01");
            else if (e.KeyCode == Keys.F1) _status.SetHint("F1: trợ giúp EPU Research Hub");
        };

        _header.SyncClicked += () => _status.SetHint("Đồng bộ dữ liệu Crossref/OpenAlex — FR-INT-01..04 chạy thủ công");
        _header.ExportClicked += () => _status.SetHint("Xuất báo cáo nhanh CSV/JSON/BibTeX — FR-REPORT-02");
        _header.AddPubClicked += () => _status.SetHint("Thêm bài báo mới (Smart DOI) — FR-PUB-01");

        // Thứ tự thêm: scrollHost trước (dưới cùng), sau đó nav/top/status (dock)
        Controls.Add(_scrollHost);
        Controls.Add(_nav);
        Controls.Add(_topBar);
        Controls.Add(_status);

        _scrollHost.AutoScroll = true;
        _scrollHost.Location = new Point(SideNavW, TopBarH);
        _scrollHost.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Bottom | AnchorStyles.Right;

        _scrollHost.Controls.Add(_header);
        _scrollHost.Controls.Add(_hero);
        foreach (var s in _stats) _scrollHost.Controls.Add(s);
        _scrollHost.Controls.Add(_pubList);
        _scrollHost.Controls.Add(_ranking);
        _scrollHost.Controls.Add(_links);
        _scrollHost.Controls.Add(_notices);

        Resize += (_, __) => Reflow();
        Load += (_, __) => { LayoutChrome(); Reflow(); };
    }

    /// <summary>Đặt vị trí host cuộn khớp giữa top bar / sidebar / status bar.</summary>
    private void LayoutChrome()
    {
        _scrollHost.SetBounds(SideNavW, TopBarH,
            ClientSize.Width - SideNavW, ClientSize.Height - TopBarH - StatusH);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (_scrollHost is { IsHandleCreated: true }) LayoutChrome();
    }

    /// <summary>Tính lại vị trí toàn bộ section trong vùng cuộn theo bề rộng hiện có.</summary>
    private void Reflow()
    {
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
        private readonly List<PublicationCard> _cards = new();
        private int _activeTab;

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
            var btn = new Rectangle((Width - 340) / 2, ClientRectangle.Bottom - 50, 340, 38);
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
            else if (e.Y > ((Control)this).Height - 52)
            {
                Hint?.Invoke("Xem toàn bộ ấn phẩm: danh sách phân trang FR-PUB-03");
            }
        }
    }
}

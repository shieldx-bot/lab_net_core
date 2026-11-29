using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EPU.Research.Application.DTOs;
using EPU.Research.Application.Services;
using EPU.Research.Domain.Enums;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Chi tiết ấn phẩm theo mẫu screen_04 (FR-PUB-06): huy hiệu hạng/trạng thái, tiêu đề, nguồn &amp; DOI,
/// thẻ tác giả, bảng metadata xuất bản, trích dẫn nhanh (APA/BibTeX), mở DOI.
/// Có CSDL → IPublicationService.GetByIdAsync; không → DemoPublicationStore.
/// </summary>
public sealed class PublicationDetailDialog : Form
{
    private sealed record Info(string Title, string[] Authors, string Venue, string Type, VenueQuartile? Quartile, int Year,
        int Citations, PublicationStatus Status, string? Doi, string? Volume, string? Issue, string? Pages, string? Department,
        string? ImpactFactor, string? Issn, string? Abstract);

    private readonly Info _i;

    /// <summary>Tải dữ liệu rồi hiển thị; trả về false nếu không tìm thấy.</summary>
    public static async Task<bool> ShowForAsync(IWin32Window owner, Guid pubId)
    {
        Info? info = null;
        var service = AppSession.GetService<IPublicationService>();
        try
        {
            if (service is not null)
            {
                var d = await service.GetByIdAsync(pubId);
                info = new Info(d.Title, d.Authors.OrderBy(a => a.AuthorOrder).Select(a => a.FullName + (a.IsCorresponding ? " *" : "")).ToArray(),
                    d.VenueName, TypeName(d.PubType), d.VenueQuartile, d.PublicationYear, d.CitationCount,
                    d.Status, d.Doi, d.Volume, d.Issue, d.Pages, null, d.ImpactFactor?.ToString("0.0"), d.Issn, d.Abstract);
            }
            else if (DemoPublicationStore.FindRecord(pubId) is { } r)
            {
                var s = r.Summary;
                var authors = s.AuthorsBrief.Split('•', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(a => a.Replace("[Chính]", "").Replace("(Corresponding)", " *").Trim()).ToArray();
                info = new Info(s.Title, authors, s.VenueName, TypeName(s.PubType), s.VenueQuartile,
                    s.PublicationYear, s.CitationCount, s.Status, r.Doi, r.Volume, r.Issue, r.Pages, r.Department,
                    r.ImpactFactor?.ToString("0.0"), null, null);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(owner, "Không tải được chi tiết ấn phẩm: " + ex.Message, "EPU Research Hub", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
        if (info is null) return false;
        using var dlg = new PublicationDetailDialog(info);
        dlg.ShowDialog(owner);
        return true;
    }

    private static string TypeName(PublicationType t) => t switch
    {
        PublicationType.JournalArticle => "Bài báo tạp chí", PublicationType.ConferencePaper => "Bài báo hội nghị",
        PublicationType.Book => "Sách", PublicationType.BookChapter => "Chương sách",
        PublicationType.Thesis => "Luận văn", _ => "Báo cáo kỹ thuật"
    };

    private static (string Text, Color Fore, Color Back) StatusBadge(PublicationStatus s) => s switch
    {
        PublicationStatus.Published => ("ĐÃ XUẤT BẢN CHÍNH THỨC", Color.White, Success),
        PublicationStatus.Pending => ("CHỜ THẨM ĐỊNH", Color.White, Warning),
        PublicationStatus.Rejected => ("BỊ TỪ CHỐI", Color.White, Error),
        _ => ("ĐÃ XÓA", Color.White, BadgeQ4)
    };

    private PublicationDetailDialog(Info i)
    {
        _i = i;
        Text = "Chi tiết ấn phẩm khoa học";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(980, 760);
        MinimumSize = new Size(820, 600);
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimizeBox = false;
        BackColor = Surface;
        Font = Body;
        KeyPreview = true;
        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) Close(); };

        var body = new DetailCanvas(i) { Dock = DockStyle.Fill };

        var apa = PageKit.Button("APA 7th", false, 96, IconId.Copy);
        var bib = PageKit.Button("BibTeX", false, 90, IconId.Copy);
        var open = new FlatButton { Text = "Mở DOI", Icon = IconId.Link, Fill = Primary, HoverFill = PrimaryCont, TextColor = Color.White, TextFont = SmallBd, Size = new Size(110, 34) };
        var close = new FlatButton { Text = "Quay lại (Esc)", Fill = Secondary, HoverFill = SecondaryHover, TextColor = Color.White, TextFont = SmallBd, Size = new Size(130, 34) };
        foreach (var b in new[] { apa, bib }) b.Height = 34;
        string authors = string.Join(", ", i.Authors.Select(a => a.TrimEnd('*', ' ')));
        apa.Clicked += (_, __) => Copy(CitationFormatter.FormatApa(i.Title, i.Venue, i.Year, authors, i.Volume, i.Issue, i.Pages, i.Doi), apa);
        bib.Clicked += (_, __) => Copy(CitationFormatter.FormatBibTeX(Guid.NewGuid(), i.Title, i.Venue, i.Year, authors, i.Volume, i.Issue, i.Pages, i.Doi), bib);
        open.Clicked += (_, __) => OpenDoi();
        close.Clicked += (_, __) => Close();

        var bar = new BarPanel { Dock = DockStyle.Bottom, Height = 58 };
        bar.Controls.AddRange(new Control[] { apa, bib, open, close });
        bar.Resize += (_, __) =>
        {
            apa.Location = new Point(150, 12); bib.Location = new Point(apa.Right + 8, 12);
            close.Location = new Point(bar.Width - close.Width - 20, 12); open.Location = new Point(close.Left - open.Width - 8, 12);
        };

        Controls.Add(body);
        Controls.Add(bar);
    }

    private sealed class BarPanel : EpuPanel
    {
        public BarPanel() { BackColor = Card; }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            using (var p = new Pen(Border)) g.DrawLine(p, 0, 0, Width, 0);
            Gfx.String(g, "❝ TRÍCH DẪN NHANH:", SmallBd, TextSecond, new Rectangle(20, 0, 130, Height));
        }
    }

    /// <summary>Phần nội dung vẽ tay, cuộn dọc khi cửa sổ thấp.</summary>
    private sealed class DetailCanvas : ScrollableControl
    {
        private readonly Info _i;
        public DetailCanvas(Info i)
        {
            _i = i;
            AutoScroll = true;
            BackColor = Surface;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            AutoScrollMinSize = new Size(0, 760);
        }

        protected override void OnScroll(ScrollEventArgs se) { base.OnScroll(se); Invalidate(); }
        protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.TranslateTransform(0, AutoScrollPosition.Y);
            int x = 20, w = ClientSize.Width - 40, y = 16;

            // ---- Thẻ đầu: huy hiệu + tiêu đề + nguồn ----
            var head = new Rectangle(x, y, w, 196);
            Gfx.FillRR(g, head, 8, Card); Gfx.DrawRR(g, head, 8, Border);
            int bx = head.X + 18;
            void Badge(string t, Color fore, Color back)
            {
                int bw = (int)Gfx.Measure(g, t, MicroBold).Width + 16;
                var r = new Rectangle(bx, head.Y + 16, bw, 22);
                Gfx.FillRR(g, r, 3, back);
                Gfx.String(g, t, MicroBold, fore, r, StringAlignment.Center);
                bx += bw + 6;
            }
            if (_i.Quartile is { } q)
                Badge($"◆ {q} • SCOPUS / WOS", Color.White, q switch { VenueQuartile.Q1 => BadgeQ1, VenueQuartile.Q2 => BadgeQ2, VenueQuartile.Q3 => BadgeQ3, _ => BadgeQ4 });
            Badge(_i.Type.ToUpper(), Primary, InfoTint);
            var st = StatusBadge(_i.Status);
            Badge(st.Text + (_i.Volume is null ? "" : $" (VOL. {_i.Volume}{(_i.Issue is null ? "" : ", ISSUE " + _i.Issue)})"), st.Fore, st.Back);
            if (_i.ImpactFactor is not null) Badge($"IF: {_i.ImpactFactor}", TextPrimary, SurfaceAlt);

            var titleRect = new Rectangle(head.X + 18, head.Y + 48, head.Width - 36, 84);
            Gfx.String(g, _i.Title, H2, Primary, titleRect, StringAlignment.Near, StringAlignment.Near);
            using (var p = new Pen(Border)) g.DrawLine(p, head.X + 18, head.Bottom - 46, head.Right - 18, head.Bottom - 46);
            Icons.Draw(g, IconId.Book, head.X + 18, head.Bottom - 34, 16, Primary);
            string src = $"{_i.Venue}   •   {_i.Year}" + (string.IsNullOrWhiteSpace(_i.Doi) ? "" : $"   •   DOI: {_i.Doi}");
            Gfx.String(g, src, SmallBd, TextPrimary, new Rectangle(head.X + 42, head.Bottom - 40, head.Width - 230, 28));
            var oa = new Rectangle(head.Right - 178, head.Bottom - 36, 160, 20);
            Gfx.FillRR(g, oa, 3, SuccessTint);
            Gfx.String(g, $"{_i.Citations} TRÍCH DẪN • CROSSREF", MicroBold, Success, oa, StringAlignment.Center);
            y = head.Bottom + 14;

            // ---- Tác giả ----
            var auth = new Rectangle(x, y, w, 156);
            Gfx.FillRR(g, auth, 8, Card); Gfx.DrawRR(g, auth, 8, Border);
            Icons.Draw(g, IconId.Group, auth.X + 18, auth.Y + 16, 18, Primary);
            Gfx.String(g, "HỘI ĐỒNG TÁC GIẢ & PHÂN ĐỊNH ĐÓNG GÓP HỌC THUẬT", Title, TextPrimary, new Rectangle(auth.X + 44, auth.Y + 12, auth.Width - 300, 24));
            Gfx.String(g, "Chuẩn quốc tế CRediT", Caption, TextMuted, new Rectangle(auth.Right - 230, auth.Y + 14, 212, 20), StringAlignment.Far);
            int n = Math.Max(1, Math.Min(4, _i.Authors.Length)), cw = (auth.Width - 36 - (n - 1) * 12) / n;
            for (int k = 0; k < n && k < _i.Authors.Length; k++)
            {
                string name = _i.Authors[k];
                bool corr = name.EndsWith('*');
                name = name.TrimEnd('*', ' ');
                var c = new Rectangle(auth.X + 18 + k * (cw + 12), auth.Y + 48, cw, 92);
                Gfx.FillRR(g, c, 6, k == 0 ? FromHex("#FFF7F7") : SurfaceLow);
                Gfx.DrawRR(g, c, 6, k == 0 ? WithAlpha(Secondary, 90) : Border);
                var tag = new Rectangle(c.Right - 104, c.Y - 1, 104, 18);
                Gfx.FillRR(g, tag, 3, k == 0 ? Secondary : Primary);
                Gfx.String(g, k == 0 ? "TÁC GIẢ CHÍNH" : $"ĐỒNG TÁC GIẢ {k + 1}", MicroBold, Color.White, tag, StringAlignment.Center);
                var av = new Rectangle(c.X + 12, c.Y + 24, 40, 40);
                Gfx.FillRR(g, av, 6, k == 0 ? Primary : InfoTint);
                Gfx.String(g, RankingControl.Stats.Initials(name), SmallBd, k == 0 ? Color.White : EpuTheme.Info, av, StringAlignment.Center);
                Gfx.String(g, name, SmallBd, TextPrimary, new Rectangle(av.Right + 10, c.Y + 22, c.Width - 66, 20));
                Gfx.String(g, k == 0 ? "First Author" + (corr ? " & Corresponding" : "") : corr ? "Corresponding Author" : "Co-author",
                    Caption, Secondary, new Rectangle(av.Right + 10, c.Y + 42, c.Width - 66, 16));
                Gfx.String(g, k == 0 ? _i.Department ?? "EPU" : "—", Caption, TextMuted, new Rectangle(av.Right + 10, c.Y + 58, c.Width - 66, 16));
            }
            if (_i.Authors.Length > 4)
                Gfx.String(g, $"+{_i.Authors.Length - 4} tác giả khác", Caption, TextMuted, new Rectangle(auth.X + 18, auth.Bottom - 16, 200, 14));
            y = auth.Bottom + 14;

            // ---- Metadata + chỉ số ----
            int mw = (int)(w * 0.64);
            var meta = new Rectangle(x, y, mw, 250);
            Gfx.FillRR(g, meta, 8, Card); Gfx.DrawRR(g, meta, 8, Border);
            Icons.Draw(g, IconId.Doc, meta.X + 18, meta.Y + 16, 18, Primary);
            Gfx.String(g, "THÔNG SỐ METADATA XUẤT BẢN CHI TIẾT", Title, TextPrimary, new Rectangle(meta.X + 44, meta.Y + 12, meta.Width - 60, 24));
            string D(string? s) => string.IsNullOrWhiteSpace(s) ? "—" : s!;
            var rows = new (string, string)[]
            {
                ("Tên tạp chí / Hội nghị", _i.Venue), ("Loại ấn phẩm", _i.Type), ("Tập (Volume) / Số (Issue)", $"{D(_i.Volume)} / {D(_i.Issue)}"),
                ("Khoảng trang (Pages)", D(_i.Pages)), ("Chỉ số ISSN", D(_i.Issn)), ("Đơn vị chủ quản", D(_i.Department)),
                ("Năm xuất bản", _i.Year.ToString())
            };
            int ry = meta.Y + 46;
            using (var p = new Pen(Border))
                foreach (var (k, v) in rows)
                {
                    Gfx.String(g, k, Small, TextMuted, new Rectangle(meta.X + 18, ry, 190, 26));
                    Gfx.String(g, v, SmallBd, TextPrimary, new Rectangle(meta.X + 210, ry, meta.Width - 228, 26), StringAlignment.Far);
                    g.DrawLine(p, meta.X + 18, ry + 27, meta.Right - 18, ry + 27);
                    ry += 28;
                }

            var kpi = new Rectangle(meta.Right + 14, y, w - mw - 14, 250);
            Gfx.FillRR(g, kpi, 8, Card); Gfx.DrawRR(g, kpi, 8, Border);
            Icons.Draw(g, IconId.Chart, kpi.X + 18, kpi.Y + 16, 18, Secondary);
            Gfx.String(g, "CHỈ SỐ TÁC ĐỘNG HỌC THUẬT", Title, TextPrimary, new Rectangle(kpi.X + 44, kpi.Y + 12, kpi.Width - 60, 24));
            var cells = new[] { ("TỔNG TRÍCH DẪN", _i.Citations.ToString(), "Crossref / OpenAlex"), ("IMPACT FACTOR", _i.ImpactFactor ?? "—", "Journal Citation Reports") };
            for (int k = 0; k < 2; k++)
            {
                var c = new Rectangle(kpi.X + 18, kpi.Y + 48 + k * 92, kpi.Width - 36, 82);
                Gfx.FillRR(g, c, 6, SurfaceLow);
                Gfx.String(g, cells[k].Item1, MicroBold, TextMuted, new Rectangle(c.X + 14, c.Y + 10, c.Width - 28, 14));
                Gfx.String(g, cells[k].Item2, StatNum, k == 0 ? Primary : Secondary, new Rectangle(c.X + 14, c.Y + 24, c.Width - 28, 36));
                Gfx.String(g, cells[k].Item3, Caption, TextSecond, new Rectangle(c.X + 14, c.Y + 60, c.Width - 28, 16));
            }
            y = meta.Bottom + 14;

            if (!string.IsNullOrWhiteSpace(_i.Abstract))
            {
                var ab = new Rectangle(x, y, w, 150);
                Gfx.FillRR(g, ab, 8, Card); Gfx.DrawRR(g, ab, 8, Border);
                Gfx.String(g, "TÓM TẮT HỌC THUẬT (ABSTRACT)", Title, TextPrimary, new Rectangle(ab.X + 18, ab.Y + 12, ab.Width - 36, 24));
                Gfx.String(g, _i.Abstract!, Small, TextBody, new Rectangle(ab.X + 18, ab.Y + 42, ab.Width - 36, ab.Height - 52), StringAlignment.Near, StringAlignment.Near);
                y = ab.Bottom + 14;
            }
            int need = y - AutoScrollPosition.Y + 10;
            if (AutoScrollMinSize.Height != need) BeginInvoke(() => AutoScrollMinSize = new Size(0, need));
        }
    }

    private static void Copy(string text, FlatButton btn)
    {
        try { Clipboard.SetText(text); } catch { /* clipboard đang bị khóa */ }
        var old = btn.Text;
        btn.Text = "✓ Đã chép";
        btn.Invalidate();
        var t = new System.Windows.Forms.Timer { Interval = 1500 };
        t.Tick += (_, __) => { btn.Text = old; btn.Invalidate(); t.Stop(); t.Dispose(); };
        t.Start();
    }

    private void OpenDoi()
    {
        if (string.IsNullOrWhiteSpace(_i.Doi)) { MessageBox.Show(this, "Ấn phẩm này chưa có DOI.", "EPU Research Hub"); return; }
        try { Process.Start(new ProcessStartInfo("https://doi.org/" + Uri.EscapeDataString(_i.Doi).Replace("%2F", "/")) { UseShellExecute = true }); }
        catch (Exception ex) { MessageBox.Show(this, "Không mở được trình duyệt: " + ex.Message, "EPU Research Hub"); }
    }
}

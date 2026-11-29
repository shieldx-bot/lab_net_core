using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using EPU.Research.Application.DTOs;
using EPU.Research.Application.Services;
using EPU.Research.Domain.Enums;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Chi tiết ấn phẩm (FR-PUB-06): metadata, tác giả, trạng thái; sao chép APA/BibTeX, mở DOI.
/// Có CSDL → IPublicationService.GetByIdAsync; không → DemoPublicationStore.
/// </summary>
public sealed class PublicationDetailDialog : Form
{
    private sealed record Info(string Title, string Authors, string Venue, string Type, string Quartile, int Year,
        int Citations, string Status, string? Doi, string? Volume, string? Issue, string? Pages, string? Department, string? ImpactFactor);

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
                info = new Info(d.Title, string.Join(", ", d.Authors.OrderBy(a => a.AuthorOrder).Select(a => a.FullName + (a.IsCorresponding ? " (liên hệ)" : ""))),
                    d.VenueName, TypeName(d.PubType), d.VenueQuartile?.ToString() ?? "—", d.PublicationYear, d.CitationCount,
                    StatusName(d.Status), d.Doi, d.Volume, d.Issue, d.Pages, null, d.ImpactFactor?.ToString("0.0"));
            }
            else if (DemoPublicationStore.FindRecord(pubId) is { } r)
            {
                var s = r.Summary;
                info = new Info(s.Title, s.AuthorsBrief, s.VenueName, TypeName(s.PubType), s.VenueQuartile?.ToString() ?? "—",
                    s.PublicationYear, s.CitationCount, StatusName(s.Status), r.Doi, r.Volume, r.Issue, r.Pages, r.Department,
                    r.ImpactFactor?.ToString("0.0"));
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

    private static string StatusName(PublicationStatus s) => s switch
    {
        PublicationStatus.Published => "Đã phê duyệt", PublicationStatus.Pending => "Chờ thẩm định",
        PublicationStatus.Rejected => "Bị từ chối", _ => "Đã xóa"
    };

    private PublicationDetailDialog(Info i)
    {
        _i = i;
        Text = "Chi tiết ấn phẩm";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(720, 540);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = MaximizeBox = false;
        BackColor = Surface;
        Font = Body;
        Padding = new Padding(20);

        var title = new Label { Text = i.Title, Font = H2, ForeColor = Primary, Dock = DockStyle.Top, Height = 84, UseMnemonic = false };

        var rows = new[]
        {
            ("Tác giả", i.Authors), ("Tạp chí / Hội nghị", i.Venue), ("Loại", i.Type),
            ("Hạng / IF", $"{i.Quartile}" + (i.ImpactFactor is null ? "" : $"  •  IF {i.ImpactFactor}")),
            ("Năm", i.Year.ToString()),
            ("Tập / Số / Trang", string.Join(" / ", new[] { i.Volume, i.Issue, i.Pages }.Select(x => string.IsNullOrWhiteSpace(x) ? "—" : x))),
            ("DOI", string.IsNullOrWhiteSpace(i.Doi) ? "—" : i.Doi!), ("Đơn vị", i.Department ?? "—"),
            ("Trích dẫn", i.Citations.ToString()), ("Trạng thái", i.Status)
        };
        var table = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 2, Height = rows.Length * 30 + 8, BackColor = Card, Padding = new Padding(14, 8, 14, 0) };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int r = 0; r < rows.Length; r++)
        {
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            table.Controls.Add(new Label { Text = rows[r].Item1, Font = SmallBd, ForeColor = TextMuted, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, r);
            table.Controls.Add(new Label { Text = rows[r].Item2, Font = Body, ForeColor = TextPrimary, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false, AutoEllipsis = true }, 1, r);
        }
        var card = new CardPanel { Dock = DockStyle.Top, Height = table.Height + 2, Padding = new Padding(1) };
        card.Controls.Add(table);

        var apa = PageKit.Button("Sao chép APA 7th", false, 150, IconId.Copy);
        var bib = PageKit.Button("Sao chép BibTeX", false, 140, IconId.Copy);
        var open = PageKit.Button("Mở DOI", false, 100);
        var close = PageKit.Button("Đóng", true, 90);
        apa.Clicked += (_, __) => Copy(CitationFormatter.FormatApa(i.Title, i.Venue, i.Year, i.Authors, i.Volume, i.Issue, i.Pages, i.Doi), apa);
        bib.Clicked += (_, __) => Copy(CitationFormatter.FormatBibTeX(Guid.NewGuid(), i.Title, i.Venue, i.Year, i.Authors, i.Volume, i.Issue, i.Pages, i.Doi), bib);
        open.Clicked += (_, __) => OpenDoi();
        close.Clicked += (_, __) => Close();
        var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(0, 10, 0, 0) };
        bar.Controls.AddRange(new Control[] { apa, bib, open, close });

        Controls.Add(bar);
        Controls.Add(card);
        Controls.Add(title);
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

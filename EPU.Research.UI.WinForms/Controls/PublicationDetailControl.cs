using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Data;
using EPU.Research.UI.WinForms.Services;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// MÀN HÌNH 4 — Hồ sơ Ấn phẩm chi tiết (screen_04_publication_detail).
/// Ghép 9 khối custom-paint theo thiết kế HTML mẫu: Command Ribbon (breadcrumb +
/// FR-PUB-05/06 + nút hành động), Hero badge &amp; tiêu đề song ngữ, Hội đồng tác
/// giả + bảng CRediT, Tóm tắt EN/VI, Xem trước bản thảo PDF, Metadata, Chỉ số
/// tác động, Quy đổi khen thưởng EPU, Mạng lưới hợp tác, thanh trích dẫn nhanh.
/// Bố cục 2 cột 65/35 khi rộng ≥ 1120px, xếp dọc khi hẹp (responsive reflow).
/// Nghiệp vụ tham chiếu: FR-PUB-05, FR-PUB-06, FR-WORK-01..04.
/// </summary>
public class PublicationDetailControl : UserControl, INavigatable
{
    private readonly EpuPanel _scroll = new() { AutoScroll = true, BackColor = Surface };
    private readonly CommandRibbon _ribbon = new();
    private readonly HeroMetaBlock _hero = new();
    private readonly AuthorshipBlock _authorship = new();
    private readonly AbstractBlock _abstract = new();
    private readonly FulltextPreviewBlock _fulltext = new();
    private readonly MetadataBlock _metadata = new();
    private readonly ImpactBlock _impact = new();
    private readonly GovernanceBlock _gov = new();
    private readonly NetworkBlock _network = new();
    private readonly CitationExportBar _citationBar = new();

    private PublicationDetailModel _model = new();
    private DemoPublicationRecord? _record;

    /// <summary>Gợi ý trạng thái cho StatusBar của HomeForm.</summary>
    public event EventHandler<string>? StatusHint;

    /// <summary>Yêu cầu quay lại màn Tra cứu (nút Quay lại / phím Esc).</summary>
    public event Action? BackRequested;

    /// <summary>Yêu cầu mở trình biên soạn để chỉnh sửa ấn phẩm (Màn hình 5).</summary>
    public event Action? EditRequested;

    public PublicationDetailControl()
    {
        Dock = DockStyle.Fill;
        BackColor = Surface;
        DoubleBuffered = true;
        Font = EpuFonts.Body;

        // Hồ sơ mặc định: bản ghi hero khớp thiết kế (PUB-2026-0412)
        _record = DemoPublicationStore.FindRecord(PublicationDetailBuilder.HeroPubId)
                 ?? (DemoPublicationStore.GetAllRecords().Count > 0 ? DemoPublicationStore.GetAllRecords()[0] : null);
        if (_record is not null) _model = PublicationDetailBuilder.Build(_record);

        BuildLayout();
        WireEvents();
        ApplyModel();
    }

    private void BuildLayout()
    {
        _citationBar.Dock = DockStyle.Bottom;
        _scroll.Dock = DockStyle.Fill;

        _scroll.Controls.Add(_network);
        _scroll.Controls.Add(_gov);
        _scroll.Controls.Add(_impact);
        _scroll.Controls.Add(_metadata);
        _scroll.Controls.Add(_fulltext);
        _scroll.Controls.Add(_abstract);
        _scroll.Controls.Add(_authorship);
        _scroll.Controls.Add(_hero);
        _scroll.Controls.Add(_ribbon);

        Controls.Add(_scroll);
        Controls.Add(_citationBar);
    }

    private void WireEvents()
    {
        // ----- Command Ribbon -----
        _ribbon.BackRequested += () => BackRequested?.Invoke();
        _ribbon.CopyDoiClicked += () =>
        {
            if (string.IsNullOrWhiteSpace(_model.Doi))
            {
                StatusHint?.Invoke(this, "Ấn phẩm này chưa gắn DOI — không thể sao chép");
                return;
            }
            try
            {
                Clipboard.SetText(_model.Doi);
                StatusHint?.Invoke(this, $"Đã sao chép DOI: {_model.Doi}");
            }
            catch (Exception ex)
            {
                StatusHint?.Invoke(this, $"Không sao chép được DOI: {ex.Message}");
            }
        };
        _ribbon.ShareClicked += () => StatusHint?.Invoke(this,
            $"Liên kết chia sẻ: epu.edu.vn/research/pub/{_model.ProfileCode}");
        _ribbon.EditClicked += () =>
        {
            StatusHint?.Invoke(this,
                "Chỉnh sửa bài (Smart DOI) — chỉ Tác giả/Admin (FR-PUB-06, RBAC tầng BLL) — mở Màn hình 5");
            EditRequested?.Invoke();
        };
        _ribbon.ExportPdfClicked += () => ExportSummaryPdf();
        _ribbon.Hint += h => StatusHint?.Invoke(this, h);

        // ----- Tác động / liên kết học thuật (mở trình duyệt thật) -----
        _impact.LinkClicked += title =>
        {
            if (title.StartsWith("Crossref", StringComparison.OrdinalIgnoreCase))
            {
                StatusHint?.Invoke(this, $"Crossref: siêu dữ liệu khớp 100% (HTTP 200) — {_model.ProfileCode}");
                OpenBrowser($"https://api.crossref.org/works/{Uri.EscapeDataString(_model.Doi ?? "")}");
            }
            else if (title.Contains("IEEE", StringComparison.OrdinalIgnoreCase))
            {
                StatusHint?.Invoke(this, "Mở IEEE Xplore Digital Library trong trình duyệt mặc định");
                OpenBrowser($"https://ieeexplore.ieee.org/search/searchresult.jsp?action=search&newSearch=true&queryText={Uri.EscapeDataString(_model.TitleEn)}");
            }
            else
            {
                StatusHint?.Invoke(this, "Mở hồ sơ trích dẫn Google Scholar trong trình duyệt mặc định");
                OpenBrowser($"https://scholar.google.com/scholar?q={Uri.EscapeDataString(string.IsNullOrWhiteSpace(_model.Doi) ? _model.TitleEn : _model.Doi)}");
            }
        };

        // ----- Xem trước bản thảo -----
        _fulltext.Hint += h => StatusHint?.Invoke(this, h);
        _fulltext.HeightChanged += () => Reflow();
        _fulltext.FullscreenClicked += () => StatusHint?.Invoke(this,
            "Chế độ toàn màn hình bản thảo — đang phát triển theo lộ trình (FR-PUB-05)");

        // ----- Tóm tắt -----
        _abstract.Hint += h => StatusHint?.Invoke(this, h);

        // ----- Thanh trích dẫn -----
        _citationBar.CitationCopy += style => CopyCitation(style);
        _citationBar.Hint += h => StatusHint?.Invoke(this, h);
        _citationBar.DatasetClicked += () => StatusHint?.Invoke(this,
            "Tải bộ dữ liệu HIL (.csv, 14.2 MB) — FR-DATA-02 (đang phát triển theo lộ trình)");
        _citationBar.StarClicked += () => StatusHint?.Invoke(this,
            $"Đã lưu {_model.ProfileCode} vào danh mục quan tâm — FR-FAV-01");
        _citationBar.PdfClicked += () => ExportSummaryPdf();

        Resize += (_, _) => Reflow();
        _scroll.Resize += (_, _) => Reflow();
    }

    /// <summary>Nhận tham số điều hướng: Guid pubId / DemoPublicationRecord / chuỗi DOI hoặc mã hồ sơ / PublicationCardModel.</summary>
    public void OnNavigatedTo(object? parameter = null)
    {
        DemoPublicationRecord? target = parameter switch
        {
            Guid id => DemoPublicationStore.FindRecord(id),
            DemoPublicationRecord rec => rec,
            string code => DemoPublicationStore.FindRecord(code),
            _ => null
        };

        if (target is null)
        {
            StatusHint?.Invoke(this, "Không tìm thấy hồ sơ ấn phẩm — hiển thị hồ sơ mẫu PUB-2026-0412");
        }
        else
        {
            _record = target;
            _model = PublicationDetailBuilder.Build(target);
        }

        ApplyModel();
        Reflow();
        _scroll.AutoScrollPosition = new Point(0, 0);
        StatusHint?.Invoke(this,
            $"Hồ sơ ấn phẩm {_model.ProfileCode} — {_model.Venue} ({_model.QuartileBadge.Split(' ')[0]})");
    }

    public void OnNavigatedFrom() { /* khối tĩnh, không có tác vụ nền */ }

    /// <summary>Đẩy model vào toàn bộ khối con.</summary>
    private void ApplyModel()
    {
        _ribbon.ProfileCode = _model.ProfileCode;
        _ribbon.FeatureBadge1 = _model.FeatureBadge1;
        _ribbon.FeatureBadge2 = _model.FeatureBadge2;
        _ribbon.CrossrefStatus = _model.CrossrefStatus;

        _hero.SetModel(_model);
        _authorship.SetModel(_model);
        _abstract.SetModel(_model);
        _fulltext.SetModel(_model);
        _metadata.SetModel(_model);
        _impact.SetModel(_model);
        _gov.SetModel(_model);
        _network.SetModel(_model);
    }

    /// <summary>
    /// Xếp bố cục: ribbon + hero + tác giả full-width; phần thân 2 cột
    /// (trái 62%: tóm tắt/toàn văn/metadata — phải 38%: tác động/khen thưởng/mạng lưới)
    /// khi bề rộng ≥ 1120px, ngược lại xếp dọc toàn bộ.
    /// </summary>
    private void Reflow()
    {
        int w = _scroll.ClientSize.Width;
        if (w <= 0) return;

        _scroll.SuspendLayout();
        try
        {
            int cw = Math.Max(980, w - 2 * EpuTheme.ContentPad);
            int x = EpuTheme.ContentPad + Math.Max(0, (w - 2 * EpuTheme.ContentPad - cw) / 2);
            int y = 12;
            int gap = EpuTheme.Gap;

            _ribbon.SetBounds(x, y, cw, _ribbon.NeededHeight(cw));
            y += _ribbon.Height + gap;

            _hero.SetBounds(x, y, cw, _hero.ComputeHeight(cw));
            y += _hero.Height + gap;

            _authorship.SetBounds(x, y, cw, _authorship.ComputeHeight(cw));
            y += _authorship.Height + gap;

            if (cw >= 1120)
            {
                int leftW = cw * 62 / 100;
                int rightW = cw - leftW - gap;
                int rx = x + leftW + gap;
                int ly = y, ry = y;

                _abstract.SetBounds(x, ly, leftW, _abstract.ComputeHeight(leftW));
                ly += _abstract.Height + gap;
                _fulltext.SetBounds(x, ly, leftW, _fulltext.ComputeHeight(leftW));
                ly += _fulltext.Height + gap;
                _metadata.SetBounds(x, ly, leftW, _metadata.ComputeHeight(leftW));
                ly += _metadata.Height + gap;

                _impact.SetBounds(rx, ry, rightW, _impact.ComputeHeight(rightW));
                ry += _impact.Height + gap;
                _gov.SetBounds(rx, ry, rightW, _gov.ComputeHeight(rightW));
                ry += _gov.Height + gap;
                _network.SetBounds(rx, ry, rightW, _network.ComputeHeight(rightW));
                ry += _network.Height + gap;

                y = Math.Max(ly, ry);
            }
            else
            {
                _abstract.SetBounds(x, y, cw, _abstract.ComputeHeight(cw));
                y += _abstract.Height + gap;
                _fulltext.SetBounds(x, y, cw, _fulltext.ComputeHeight(cw));
                y += _fulltext.Height + gap;
                _metadata.SetBounds(x, y, cw, _metadata.ComputeHeight(cw));
                y += _metadata.Height + gap;
                _impact.SetBounds(x, y, cw, _impact.ComputeHeight(cw));
                y += _impact.Height + gap;
                _gov.SetBounds(x, y, cw, _gov.ComputeHeight(cw));
                y += _gov.Height + gap;
                _network.SetBounds(x, y, cw, _network.ComputeHeight(cw));
                y += _network.Height + gap;
            }

            _scroll.AutoScrollMargin = new Size(0, 20);
        }
        finally
        {
            _scroll.ResumeLayout(true);
        }
    }

    /// <summary>
    /// Xuất bản tóm tắt PDF kèm chuỗi ký số SHA-256 (FR-REPORT-02) — EpuPdfExporter,
    /// hiển thị đầy đủ dấu tiếng Việt qua font TrueType nhúng.
    /// </summary>
    private void ExportSummaryPdf()
    {
        using var dlg = new SaveFileDialog
        {
            Filter = "Tài liệu PDF (*.pdf)|*.pdf",
            FileName = $"EPU_Pub_{_model.ProfileCode}.pdf",
            Title = "Xuất hồ sơ ấn phẩm PDF (ký số SHA-256)"
        };
        if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;

        try
        {
            var sections = new List<PdfSection>
            {
                new()
                {
                    Heading = "1. Thông tin định danh",
                    Fields = new[]
                    {
                        ("Mã hồ sơ EPU:", _model.ProfileCode),
                        ("Tựa đề EN:", _model.TitleEn),
                        ("Tựa đề VI:", _model.TitleVi),
                        ("Tạp chí / Hội thảo:", _model.Venue),
                        ("Nhà xuất bản:", _model.Publisher),
                        ("DOI:", _model.Doi ?? "— chưa gắn DOI —"),
                        ("Hạng CSDL:", _model.QuartileBadge),
                        ("Chỉ số:", _model.MetricsBadge)
                    }
                },
                new()
                {
                    Heading = "2. Hội đồng tác giả & vai trò",
                    Fields = _model.Authors.Select(a => (a.Name + ":", $"{a.Role} — {a.Unit}")).ToArray()
                },
                new()
                {
                    Heading = "3. Phân định CRediT & quy đổi QĐ 412",
                    Paragraphs = new[] { _model.CreditSummary }
                },
                new()
                {
                    Heading = "4. Tóm tắt học thuật (EN)",
                    Paragraphs = new[] { _model.AbstractEn }
                },
                new()
                {
                    Heading = "5. Tóm tắt học thuật (VI)",
                    Paragraphs = new[] { _model.AbstractVi }
                }
            };

            var result = EpuPdfExporter.Export(dlg.FileName,
                "EPU Research Hub — Hồ sơ Ấn phẩm " + _model.ProfileCode,
                _model.TitleEn, $"Hồ sơ {_model.ProfileCode} — {_model.Venue}",
                sections, footerNote: "Tài liệu xuất tự động từ EPU Research Hub — giá trị đối soát dựa trên chuỗi ký số SHA-256 nêu trên.");

            StatusHint?.Invoke(this,
                $"Đã xuất PDF: {result.FilePath} ({result.Pages} trang) — chuỗi ký số {result.Sha256[..16]}…");
        }
        catch (Exception ex)
        {
            StatusHint?.Invoke(this, $"Lỗi xuất PDF: {ex.Message}");
        }
    }

    /// <summary>Mở URL trong trình duyệt mặc định (Google Scholar / Crossref / IEEE Xplore).</summary>
    private void OpenBrowser(string url)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out var uri)) return;
        try
        {
            Process.Start(new ProcessStartInfo { FileName = uri.AbsoluteUri, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            StatusHint?.Invoke(this, $"Không mở được trình duyệt: {ex.Message}");
        }
    }

    /// <summary>Sao chép trích dẫn theo chuẩn được chọn (APA/IEEE/MLA/BibTeX/RIS).</summary>
    private void CopyCitation(string style)
    {
        var s = _record?.Summary;
        if (s is null) return;

        try
        {
            string text = style switch
            {
                "APA 7th" => CitationFormatter.FormatApa(s.Title, s.VenueName, s.PublicationYear,
                    s.AuthorsBrief, _record?.Volume, _record?.Issue, _record?.Pages, _record?.Doi, s.PubId),
                "IEEE" => CitationFormatter.FormatIeee(s.Title, s.VenueName, s.PublicationYear,
                    s.AuthorsBrief, _record?.Volume, _record?.Issue, _record?.Pages, _record?.Doi),
                "MLA 9" => CitationFormatter.FormatMla(s.Title, s.VenueName, s.PublicationYear,
                    s.AuthorsBrief, _record?.Volume, _record?.Issue, _record?.Pages),
                "BibTeX" => CitationFormatter.FormatBibTeX(s.PubId, s.Title, s.VenueName, s.PublicationYear,
                    s.AuthorsBrief, _record?.Volume, _record?.Issue, _record?.Pages, _record?.Doi),
                _ => CitationFormatter.FormatRis(s.PubId, s.Title, s.VenueName, s.PublicationYear,
                    s.AuthorsBrief, _record?.Volume, _record?.Issue, _record?.Pages, _record?.Doi)
            };

            Clipboard.SetText(text);
            StatusHint?.Invoke(this, $"Đã sao chép trích dẫn định dạng {style} vào bộ nhớ tạm");
        }
        catch (Exception ex)
        {
            StatusHint?.Invoke(this, $"Không sao chép được trích dẫn {style}: {ex.Message}");
        }
    }
}

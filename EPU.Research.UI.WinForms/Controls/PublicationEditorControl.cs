using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Data;
using EPU.Research.UI.WinForms.Services;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// MÀN HÌNH 5 — Trình biên soạn Ấn phẩm Khoa học Thông minh
/// (screen_05_publication_smart_editor). Ghép 6 khối custom-paint theo thiết kế
/// HTML mẫu: header + thanh trạng thái trùng lặp/dự báo quyền lợi, Multi-Source
/// Smart Ingestion (DOI/BibTeX/OCR), Bibliographic Metadata, CRediT Taxonomy,
/// Verification Dossier và thanh hành động dính đáy.
/// Nghiệp vụ tham chiếu: FR-PUB-01 (thêm mới), FR-PUB-07 (nộp thẩm định 2 cấp),
/// FR-WORK-01..03 (giờ NCKH QĐ 412).
/// </summary>
public class PublicationEditorControl : UserControl, INavigatable
{
    private readonly EpuPanel _scroll = new() { AutoScroll = true, BackColor = Surface };
    private readonly EditorHeaderBlock _header = new();
    private readonly EditorStatusRow _status = new();
    private readonly IngestionBlock _ingestion = new();
    private readonly BibliographicBlock _metadata = new();
    private readonly CreditTableBlock _credit = new();
    private readonly DossierBlock _dossier = new();
    private readonly EditorActionBar _actionBar = new();

    private EditorDraftModel _draft = EditorDraftBuilder.BuildDefault();

    /// <summary>Định danh bản nháp hiện tại (DOI hoặc tiêu đề) — dùng khi xem trước ở Màn hình 4.</summary>
    public string CurrentDoiOrTitle => !string.IsNullOrWhiteSpace(_draft.Doi) ? _draft.Doi : _draft.TitleEn;

    /// <summary>Gợi ý trạng thái cho StatusBar của HomeForm.</summary>
    public event EventHandler<string>? StatusHint;

    /// <summary>Yêu cầu hủy bỏ — quay về màn Tra cứu (phím Esc cũng dùng cho việc này).</summary>
    public event Action? CancelRequested;

    /// <summary>"Xem trước hồ sơ" → HomeForm chuyển sang Hồ sơ Ấn phẩm chi tiết (Màn hình 4).</summary>
    public event Action? PreviewRequested;

    public PublicationEditorControl()
    {
        Dock = DockStyle.Fill;
        BackColor = Surface;
        DoubleBuffered = true;
        Font = EpuFonts.Body;

        BuildLayout();
        WireEvents();
        ApplyDraft();
    }

    private void BuildLayout()
    {
        _actionBar.Dock = DockStyle.Bottom;
        _scroll.Dock = DockStyle.Fill;

        _scroll.Controls.Add(_dossier);
        _scroll.Controls.Add(_credit);
        _scroll.Controls.Add(_metadata);
        _scroll.Controls.Add(_ingestion);
        _scroll.Controls.Add(_status);
        _scroll.Controls.Add(_header);

        Controls.Add(_scroll);
        Controls.Add(_actionBar);
    }

    private void WireEvents()
    {
        // ----- Header -----
        _header.Hint += h => StatusHint?.Invoke(this, h);
        _header.GuideClicked += () => StatusHint?.Invoke(this, "Cẩm nang kê khai QĐ 412: giờ NCKH = % đóng góp × 2.5 h, thưởng = % × 400.000đ");
        _header.OpenDraftClicked += () => StatusHint?.Invoke(this, "3 bản nháp cục bộ: (1) Microgrid FLISR 10:28, (2) BESS Degradation 09:14, (3) PMU Telemetry Hôm qua");
        _header.ResetClicked += () =>
        {
            _draft = EditorDraftBuilder.BuildDefault();
            ApplyDraft();
            StatusHint?.Invoke(this, "Đã đặt lại biểu mẫu về bản nháp mẫu chuẩn (4 tác giả, 6 từ khóa, 3 minh chứng)");
        };

        // ----- Trạng thái -----
        _status.Hint += h => StatusHint?.Invoke(this, h);

        // ----- Section 1: Ingestion -----
        _ingestion.Hint += h => StatusHint?.Invoke(this, h);
        _ingestion.FetchDoiClicked += doi => _ = FetchDoiAsync(doi);
        _ingestion.ParseBibtexClicked += () =>
        {
            _draft = EditorDraftBuilder.ParseBibTeX(_ingestion.BibText);
            ApplyDraft();
            StatusHint?.Invoke(this, $"Bóc tách BibTeX thành công: {_draft.Authors.Count} tác giả, chia đều {100.0 / Math.Max(1, _draft.Authors.Count):0}%/người");
        };
        _ingestion.ChangeFileClicked += () =>
        {
            _ingestion.CyclePdfFile();
            StatusHint?.Invoke(this, "Đã thay tệp PDF nguồn cho OCR Header Parser");
        };
        _ingestion.OcrPreviewClicked += () =>
            StatusHint?.Invoke(this, "Xem trước OCR trang bìa: Tựa đề + Tác giả + Abstract + Funding Grant (độ tin cậy 98.2%)");

        // ----- Section 2: Metadata -----
        _metadata.Hint += h => StatusHint?.Invoke(this, h);
        _metadata.DraftDirty += () => StatusHint?.Invoke(this, "Bản nháp có thay đổi — nhấn Ctrl+S để lưu Local Cache");

        // ----- Section 3: CRediT -----
        _credit.Hint += h => StatusHint?.Invoke(this, h);
        _credit.RowMoveUp += i => SwapAuthors(i, i - 1);
        _credit.RowMoveDown += i => SwapAuthors(i, i + 1);
        _credit.RowDelete += i => RemoveAuthor(i);
        _credit.RowEdit += i => EditAuthor(i);
        _credit.AddEpuClicked += () => AddAuthor(external: false);
        _credit.AddExternalClicked += () => AddAuthor(external: true);
        _credit.AutoCalcClicked += () =>
        {
            foreach (var a in _draft.Authors)
            {
                a.Hours = Math.Round(a.Percent * 2.5, 1);
                a.Money = a.Percent * 400_000;
            }
            RefreshCredit();
            StatusHint?.Invoke(this, "QĐ 412: giờ NCKH = % đóng góp × 2.5h — thưởng nghiệm thu = % × 400.000đ (tác giả ngoài không tính)");
        };

        // ----- Section 4: Dossier -----
        _dossier.Hint += h => StatusHint?.Invoke(this, h);
        _dossier.AddDocClicked += () =>
        {
            _draft.Attachments.Add(new AttachmentModel
            {
                Icon = IconKind.Draw,
                FileName = "Funding_Grant_Declaration.pdf",
                MetaLine = "0.9 MB • Cam kết kinh phí đề tài",
                StatusLabel = "Tài liệu bổ sung",
                StatusKind = ColorKind.Warning
            });
            _dossier.SetFiles(_draft.Attachments);
            RecalcCompletion();
            StatusHint?.Invoke(this, "Đã thêm tài liệu minh chứng thứ 4 — dung lượng còn lại 46MB/tệp");
        };
        _dossier.FileEyeClicked += i =>
            StatusHint?.Invoke(this, $"Mở xem trước: {_draft.Attachments[i].FileName}");
        _dossier.FileDownloadClicked += i =>
            StatusHint?.Invoke(this, $"Đã tải xuống: {_draft.Attachments[i].FileName}");

        // ----- Action bar -----
        _actionBar.Hint += h => StatusHint?.Invoke(this, h);
        _actionBar.CancelClicked += () => CancelRequested?.Invoke();
        _actionBar.SaveClicked += SaveDraft;
        _actionBar.PreviewClicked += () =>
        {
            _metadata.CollectInto(_draft);
            StatusHint?.Invoke(this, "Xem trước hồ sơ dạng chỉ đọc — chuyển sang Hồ sơ chi tiết (Màn hình 4)");
            PreviewRequested?.Invoke();
        };
        _actionBar.SubmitClicked += Submit;

        _scroll.Resize += (_, _) => Reflow();
        Resize += (_, _) => Reflow();
    }

    /// <summary>Nội dung BibTeX người dùng đang dán (đọc từ vùng dán của Ingestion).</summary>
    private string IngestionBibText() => _ingestion.BibText;

    /// <summary>
    /// Trích nạp DOI bất đồng bộ (FR-PUB-01): gọi Crossref thật qua CrossrefClient
    /// (timeout 6s), offline → fallback kho DOI cục bộ; nạp metadata vào toàn bộ biểu mẫu.
    /// </summary>
    private async System.Threading.Tasks.Task FetchDoiAsync(string doi)
    {
        StatusHint?.Invoke(this, $"Đang kết nối Crossref để trích nạp {doi}...");
        var meta = await CrossrefClient.ResolveAsync(doi).ConfigureAwait(true);

        _draft = EditorDraftBuilder.FromDoiMetadata(meta);
        ApplyDraft();

        bool ok = !string.IsNullOrWhiteSpace(meta.Title);
        _ingestion.SetFetchResult(ok,
            ok
                ? $"Đã nạp 100% siêu dữ liệu ({meta.Source}) — {(meta.AuthorsBrief.Length > 0 ? meta.Authors.Length + " tác giả" : "chưa rõ tác giả")}"
                : "Không phân giải được DOI — kiểm tra lại kết nối/mã DOI",
            ok ? $"[✓ {meta.Source}: {meta.Journal}]" : "[✗ DOI không khả dụng]");
        StatusHint?.Invoke(this, ok
            ? $"Trích nạp {meta.Source} thành công — {Cut(meta.Title, 70)} ({meta.Journal})"
            : $"Không trích nạp được DOI: {doi} — dùng BibTeX hoặc nhập tay");
    }

    private static string Cut(string s, int max) => s.Length <= max ? s : s[..max] + "…";

    /// <summary>Mở dialog chỉnh sửa tác giả với 14 vai trò CRediT chuẩn (FR-PUB-01).</summary>
    private void EditAuthor(int idx)
    {
        if (idx < 0 || idx >= _draft.Authors.Count) return;
        var row = _draft.Authors[idx];
        StatusHint?.Invoke(this, $"Chỉnh sửa hồ sơ tác giả: {row.FullName} — chọn vai trò CRediT trong 14 vai trò chuẩn");

        using var dlg = new AuthorEditDialog(row, isFirstAuthor: idx == 0);
        if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
        {
            dlg.ApplyTo(row);
            RefreshCredit();
            RecalcCompletion();
            StatusHint?.Invoke(this,
                $"Đã cập nhật {row.FullName}: {row.Percent:0.#}% • " +
                $"{string.Join(", ", row.CreditRoles.Take(3))}{(row.CreditRoles.Count > 3 ? "…" : "")} — " +
                $"tổng CRediT = {_draft.TotalPercent:0.#}%");
        }
    }

    // ------------------------------------------------------------------
    // Áp dụng / thu thập dữ liệu
    // ------------------------------------------------------------------
    private void ApplyDraft()
    {
        _metadata.ApplyModel(_draft);
        _ingestion.DoiInput = _draft.Doi;
        _credit.SetRows(_draft.Authors);
        _dossier.SetFiles(_draft.Attachments);
        RecalcCompletion();
    }

    private void RefreshCredit() => _credit.SetRows(_draft.Authors);

    private void RecalcCompletion()
    {
        // Cụm 1: đã trích nạp DOI; cụm 2: metadata tối thiểu; cụm 3/4 do model tính
        _draft.DoiFetched = !string.IsNullOrWhiteSpace(_draft.Doi);
        _actionBar.SetCompletion(_draft.CompletionPercent, _draft.CompletedGroups);
    }

    // ------------------------------------------------------------------
    // Thao tác bảng tác giả
    // ------------------------------------------------------------------
    private void SwapAuthors(int a, int b)
    {
        if (a < 0 || b < 0 || a >= _draft.Authors.Count || b >= _draft.Authors.Count) return;
        (_draft.Authors[a], _draft.Authors[b]) = (_draft.Authors[b], _draft.Authors[a]);
        RefreshCredit();
    }

    private void RemoveAuthor(int idx)
    {
        if (idx < 0 || idx >= _draft.Authors.Count) return;
        if (idx == 0)
        {
            StatusHint?.Invoke(this, "First Author không thể gỡ — hãy chỉnh sửa hoặc thay thế");
            return;
        }
        var removed = _draft.Authors[idx];
        _draft.Authors.RemoveAt(idx);
        RefreshCredit();
        RecalcCompletion();
        StatusHint?.Invoke(this, $"Đã gỡ \"{removed.FullName}\" — tổng tỷ lệ còn lại {_draft.TotalPercent:0.0}%");
    }

    private void AddAuthor(bool external)
    {
        // Giữ nguyên tổng 100%: giảm bớt phần trăm của tác giả có tỷ lệ cao nhất
        var biggest = _draft.Authors.OrderByDescending(a => a.Percent).FirstOrDefault();
        int take = external ? 5 : 10;
        if (biggest is not null && biggest.Percent > take)
            biggest.Percent -= take;
        else if (biggest is not null)
            take = Math.Max(1, (int)biggest.Percent / 2);

        if (external)
        {
            _draft.Authors.Add(new AuthorRowModel
            {
                FullName = "Dr. Emily Chen", Badge = "QUỐC TẾ", BadgeKind = ColorKind.Info,
                IdLine = "Scopus ID: 57210483901",
                Affiliation = "Massachusetts Institute of Technology, USA", AffiliationSub = "Khoa Điện - Điện tử",
                CreditRoles = new System.Collections.Generic.List<string> { "Investigation" },
                Percent = take, IsExternal = true
            });
        }
        else
        {
            _draft.Authors.Add(new AuthorRowModel
            {
                FullName = "TS. Nguyễn Thị Minh",
                IdLine = "ORCID: 0000-0003-2210-8845",
                Affiliation = "Khoa Điện - Điện tử, EPU", StaffCode = "Mã CB: CB201755",
                CreditRoles = new System.Collections.Generic.List<string> { "Investigation", "Data Curation" },
                Percent = take, Hours = Math.Round(take * 2.5, 1), Money = take * 400_000
            });
        }
        RefreshCredit();
        RecalcCompletion();
        StatusHint?.Invoke(this, external
            ? $"Đã thêm tác giả ngoài trường (tỷ lệ {take}% — không tính giờ QĐ 412)"
            : $"Đã thêm tác giả EPU (tỷ lệ {take}% ≈ {take * 2.5:0.0} giờ NCKH)");
    }

    // ------------------------------------------------------------------
    // Hành động lưu / nộp
    // ------------------------------------------------------------------
    /// <summary>Lưu nháp vào Local Cache (Ctrl+S / nút Lưu nháp).</summary>
    public void SaveDraft()
    {
        _metadata.CollectInto(_draft);
        var now = DateTime.Now;
        _draft.AutoSavedAt = now.ToString("HH:mm:ss");
        _header.AutoSavedAt = _draft.AutoSavedAt;
        _actionBar.DraftTime = now.ToString("HH:mm");
        _header.Invalidate();
        _actionBar.Invalidate();
        RecalcCompletion();
        StatusHint?.Invoke(this, $"Đã lưu nháp cục bộ lúc {_draft.AutoSavedAt} (SQLite/Offline Ready) — {_draft.Authors.Count} tác giả, {_draft.Keywords.Count} từ khóa");
    }

    /// <summary>Nộp thẩm định 2 cấp (Ctrl+Enter / nút đỏ).</summary>
    public void Submit()
    {
        _metadata.CollectInto(_draft);
        RecalcCompletion();
        if (_draft.CompletedGroups < 4)
        {
            StatusHint?.Invoke(this, $"Chưa đủ điều kiện nộp: mới hoàn thành {_draft.CompletedGroups}/4 cụm bắt buộc (DOI, metadata, CRediT 100%, dossier)");
            return;
        }
        if (Math.Abs(_draft.TotalPercent - 100.0) > 0.001)
        {
            StatusHint?.Invoke(this, $"Tỷ lệ CRediT = {_draft.TotalPercent:0.0}% ≠ 100% — hãy dùng \"Tự động tính theo QĐ 412\"");
            return;
        }
        StatusHint?.Invoke(this, $"Đã nộp thẩm định 2 cấp: cấp Viện (ThS. Lê Thu Hà) → cấp Trường (PGS.TS. Trần Quốc Vượng) — hồ sơ {_draft.Doi}");
    }

    // ------------------------------------------------------------------
    // Bố cục responsive
    // ------------------------------------------------------------------
    private void Reflow()
    {
        if (!_scroll.Visible || _scroll.ClientSize.Width <= 0) return;

        int w = _scroll.ClientSize.Width;
        int cw = Math.Max(960, Math.Min(1480, w - 2 * ContentPad));
        int x = ContentPad + Math.Max(0, (w - 2 * ContentPad - cw) / 2);
        int y = 10;
        int gap = 16;

        _scroll.SuspendLayout();
        try
        {
            _header.SetBounds(x, y, cw, _header.NeededHeight(cw));
            y += _header.Height + gap;

            _status.SetBounds(x, y, cw, _status.Height);
            y += _status.Height + gap;

            _ingestion.SetBounds(x, y, cw, _ingestion.NeededHeight(cw));
            _ingestion.Reflow(cw);
            y += _ingestion.Height + gap;

            _metadata.SetBounds(x, y, cw, _metadata.NeededHeight(cw));
            _metadata.Reflow(cw);
            y += _metadata.Height + gap;

            _credit.SetBounds(x, y, cw, _credit.NeededHeight(cw));
            _credit.Reflow(cw);
            y += _credit.Height + gap;

            _dossier.SetBounds(x, y, cw, _dossier.NeededHeight(cw));
            _dossier.Reflow(cw);
            y += _dossier.Height + 30;
        }
        finally
        {
            _scroll.ResumeLayout(true);
        }
    }

    // ------------------------------------------------------------------
    // INavigatable
    // ------------------------------------------------------------------
    public void OnNavigatedTo(object? parameter = null)
    {
        _scroll.AutoScrollPosition = new Point(0, 0);
        Reflow();
        switch (parameter)
        {
            case string s when s.StartsWith("doi:", StringComparison.OrdinalIgnoreCase):
                var doi = s[4..].Trim();
                _ingestion.DoiInput = doi;
                StatusHint?.Invoke(this, $"Đã điền sẵn mã DOI từ màn Tra cứu: {doi} — bấm \"Lấy dữ liệu\" để trích nạp");
                break;
            case "preview":
                StatusHint?.Invoke(this, "Chế độ xem trước bản nháp — mọi thay đổi vẫn nằm trong Local Cache");
                break;
            default:
                StatusHint?.Invoke(this, "Trình biên soạn Ấn phẩm thông minh (FR-PUB-01/07) — Ctrl+S lưu nháp, Ctrl+Enter nộp thẩm định");
                break;
        }
    }

    public void OnNavigatedFrom()
    {
        // Rời màn: tự động lưu nháp im lặng (mô phỏng auto-save Local Cache)
        _metadata.CollectInto(_draft);
    }
}

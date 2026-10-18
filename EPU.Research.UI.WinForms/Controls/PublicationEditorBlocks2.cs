using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Data;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Section 2 — Thông tin Xuất bản Chuẩn hóa (Bibliographic Metadata):
/// lưới trường nhập (tiêu đề song ngữ, tạp chí, phân hạng, năm/tập/trang,
/// IF/CS, ISSN, DOI/URL/quyền truy cập), khối tóm tắt 2 ngôn ngữ và chips từ khóa.
/// </summary>
public sealed class BibliographicBlock : EpuPanel
{
    public event Action<string>? Hint;
    public event Action? DraftDirty;

    // ----- Trường nhập -----
    private readonly EditorFieldBox _titleEn, _titleVi, _journal, _publisher,
        _year, _vol, _pages, _if, _cs, _issn, _doi, _url;
    private readonly EditorSelectBox _pubType, _indexed, _access;
    private readonly MiniTab _tabEn, _tabVi;
    private readonly TextBox _abstractBox = new()
    {
        BorderStyle = BorderStyle.None, Multiline = true,
        Font = new Font("Segoe UI", 12f, FontStyle.Regular, GraphicsUnit.Pixel)
    };
    private readonly FlatButton _addKeyword = new()
    {
        Text = "Thêm từ khóa", Icon = IconId.Plus, TextFont = SmallBd,
        Fill = InfoTint, TextColor = Info, Size = new Size(136, 30), Radius = 15
    };
    private readonly List<TagChip> _chips = new();

    private bool _abstractEnMode = true;
    private string _absEn = "", _absVi = "";
    private string _wordCount = "0 từ", _tagCount = "0 tags";

    // Vùng hit cho nút "Kiểm tra trực tiếp" cạnh DOI
    private Rectangle _doiCheckRect;

    public BibliographicBlock()
    {
        BackColor = Card;

        _titleEn = new EditorFieldBox("Tiêu đề bài viết tiếng Anh (Original Title)", required: true);
        _titleVi = new EditorFieldBox("Tiêu đề tiếng Việt / Bản dịch tham chiếu", rightNote: "Dùng cho báo cáo Hội đồng Khoa");
        _pubType = new EditorSelectBox("Loại hình công bố", true, new[]
        {
            "Bài báo Tạp chí Quốc tế (Journal Article)",
            "Tạp chí Trong nước (VJOL / HĐGSNN)",
            "Kỷ yếu Hội thảo Quốc tế (Scopus/WoS indexed)",
            "Kỷ yếu Hội thảo Trong nước",
            "Sách chuyên khảo / Chương sách (Book Chapter)",
            "Bằng Độc quyền Sáng chế / GPHI"
        });
        _journal = new EditorFieldBox("Tên Tạp chí / Hội thảo", required: true);
        _publisher = new EditorFieldBox("Nhà xuất bản (Publisher)", required: true);
        _indexed = new EditorSelectBox("Phân hạng CSDL (Indexed)", true, new[]
        {
            "⯁ Q1 - Scopus / ISI (Top 5% Chuyên ngành)",
            "★ Q2 - Scopus / WoS",
            "● Q3 - Scopus",
            "■ Q4 - Scopus / ESCI",
            "HĐGSNN 0-1.0 điểm"
        });
        _year = new EditorFieldBox("Năm XB", required: true) { Centered = true };
        _vol = new EditorFieldBox("Tập / Số") { Centered = true };
        _pages = new EditorFieldBox("Khoảng trang (Pages)", rightNote: "(14 trang)") { Centered = true };
        _if = new EditorFieldBox("IF — Impact Factor", rightNote: "Clarivate 2025") { Centered = true };
        _cs = new EditorFieldBox("CS — CiteScore") { Centered = true };
        _issn = new EditorFieldBox("Mã ISSN / e-ISSN", rightIcon: IconId.CheckCircle);
        _doi = new EditorFieldBox("Mã định danh DOI điện tử", required: true, leftIcon: IconId.Link);
        _url = new EditorFieldBox("Đường dẫn bài báo hoàn chỉnh (Official URL)", leftIcon: IconId.Link);
        _access = new EditorSelectBox("Quyền truy cập", false, new[]
        {
            "Open Access (CC-BY 4.0)", "Open Access (CC-BY-NC)", "Closed Access", "Embargo 12 tháng"
        });

        _tabEn = new MiniTab("English (Default)") { Size = new Size(128, 26) };
        _tabVi = new MiniTab("Tiếng Việt") { Size = new Size(96, 26) };
        _tabEn.SetSelected(true);
        _tabEn.SelectedChanged += _ => SwitchAbstract(false);
        _tabVi.SelectedChanged += _ => SwitchAbstract(true);
        _tabEn.Hint += h => Hint?.Invoke(h);
        _tabVi.Hint += h => Hint?.Invoke(h);

        _abstractBox.TextChanged += (_, _) =>
        {
            _wordCount = CountWords(_abstractBox.Text) + " từ";
            Invalidate();
        };
        _addKeyword.Clicked += (_, _) =>
        {
            AddKeyword("Microgrid Control");
            Hint?.Invoke("Đã thêm từ khóa \"Microgrid Control\" — nhấp × trên chip để gỡ");
        };

        foreach (var c in new Control[]
        {
            _titleEn, _titleVi, _pubType, _journal, _publisher, _indexed,
            _year, _vol, _pages, _if, _cs, _issn, _doi, _url, _access,
            _tabEn, _tabVi, _abstractBox, _addKeyword
        })
            Controls.Add(c);

        foreach (var f in new[] { _titleEn, _titleVi, _journal, _publisher, _doi, _url })
            WireDirty(f);
        foreach (var s in new[] { _pubType, _indexed, _access })
        {
            s.Hint += h => Hint?.Invoke(h);
            s.ValueChanged += _ => DraftDirty?.Invoke();
        }
    }

    private void WireDirty(EditorFieldBox f)
    {
        // TextBox của FieldBox không expose_TextChanged → dùng vòng Invalidate khi paint
        // là đủ (giá trị đọc trực tiếp khi Collect). Nhả event Hint khi focus.
        f.Click += (_, _) => Hint?.Invoke($"Đang chỉnh sửa: {f.Label}");
    }

    private static int CountWords(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return 0;
        var parts = s.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length;
    }

    /// <summary>Chuyển ngôn ngữ tóm tắt (lưu lại bản hiện hành trước khi đổi).</summary>
    private void SwitchAbstract(bool toVi)
    {
        if (toVi == !_abstractEnMode) return; // đang ở chế độ đó rồi
        if (_abstractEnMode) _absEn = _abstractBox.Text; else _absVi = _abstractBox.Text;
        _abstractEnMode = !toVi;
        _abstractBox.Text = toVi ? _absVi : _absEn;
        _tabEn.SetSelected(!toVi);
        _tabVi.SetSelected(toVi);
        Invalidate();
    }

    /// <summary>Nạp dữ liệu từ bản nháp ra các trường.</summary>
    public void ApplyModel(EditorDraftModel d)
    {
        _titleEn.TextValue = d.TitleEn;
        _titleVi.TextValue = d.TitleVi;
        _pubType.SetValue(d.PubType);
        _journal.TextValue = d.Journal;
        _publisher.TextValue = d.Publisher;
        _indexed.SetValue(d.Indexed);
        _year.TextValue = d.Year;
        _vol.TextValue = d.VolumeIssue;
        _pages.TextValue = d.Pages;
        _if.TextValue = d.ImpactFactor;
        _cs.TextValue = d.CiteScore;
        _issn.TextValue = d.Issn;
        _doi.TextValue = d.Doi;
        _url.TextValue = d.Url;
        _access.SetValue(d.Access);
        _absEn = d.AbstractEn;
        _absVi = d.AbstractVi;
        _abstractEnMode = true;
        _abstractBox.Text = _absEn;
        _tabEn.SetSelected(true);
        _tabVi.SetSelected(false);
        SetKeywords(d.Keywords);
        Invalidate();
    }

    /// <summary>Đọc toàn bộ giá trị đang nhập vào bản nháp.</summary>
    public void CollectInto(EditorDraftModel d)
    {
        d.TitleEn = _titleEn.TextValue.Trim();
        d.TitleVi = _titleVi.TextValue.Trim();
        d.PubType = _pubType.Value;
        d.Journal = _journal.TextValue.Trim();
        d.Publisher = _publisher.TextValue.Trim();
        d.Indexed = _indexed.Value;
        d.Year = _year.TextValue.Trim();
        d.VolumeIssue = _vol.TextValue.Trim();
        d.Pages = _pages.TextValue.Trim();
        d.ImpactFactor = _if.TextValue.Trim();
        d.CiteScore = _cs.TextValue.Trim();
        d.Issn = _issn.TextValue.Trim();
        d.Doi = _doi.TextValue.Trim();
        d.Url = _url.TextValue.Trim();
        d.Access = _access.Value;
        if (_abstractEnMode) _absEn = _abstractBox.Text; else _absVi = _abstractBox.Text;
        d.AbstractEn = _absEn;
        d.AbstractVi = _absVi;
        d.Keywords = _chips.ConvertAll(c => c.Text);
    }

    public void SetKeywords(IReadOnlyList<string> keywords)
    {
        foreach (var chip in _chips) { Controls.Remove(chip); chip.Dispose(); }
        _chips.Clear();
        foreach (var kw in keywords)
        {
            var chip = new TagChip(kw);
            chip.Removed += () =>
            {
                Controls.Remove(chip);
                _chips.Remove(chip);
                _tagCount = $"{_chips.Count} tags";
                Invalidate();
            };
            chip.Hint += h => Hint?.Invoke(h);
            _chips.Add(chip);
            Controls.Add(chip);
        }
        _tagCount = $"{_chips.Count} tags";
        Invalidate();
    }

    public void AddKeyword(string kw)
    {
        if (_chips.Exists(c => c.Text == kw)) return;
        var chip = new TagChip(kw);
        chip.Removed += () =>
        {
            Controls.Remove(chip);
            _chips.Remove(chip);
            _tagCount = $"{_chips.Count} tags";
            Invalidate();
        };
        chip.Hint += h => Hint?.Invoke(h);
        _chips.Add(chip);
        Controls.Add(chip);
        _tagCount = $"{_chips.Count} tags";
        Reflow(Width);
    }

    // ------------------------------------------------------------------
    // Bố cục
    // ------------------------------------------------------------------
    public int NeededHeight(int width)
    {
        int h = 56;
        h += 66 * 3 + 12;       // R1, R2, R3
        h += 66 + 16;           // R4
        if (width < 1080)
            h += 210 + 150 + 14; // abstract + keywords xếp dọc
        else
            h += 210;
        return h + 18;
    }

    public void Reflow(int width)
    {
        Height = NeededHeight(width);
        int pad = 20;
        int w = width - pad * 2;
        int y = 56;
        int gap = 12;

        // R1: tiêu đề EN 60% + VI 40%
        int wEn = (int)(w * 0.58), wVi = w - wEn - gap;
        Place(_titleEn, pad, y, wEn, 62);
        Place(_titleVi, pad + wEn + gap, y, wVi, 62);
        y += 66 + 4;

        // R2: 4 cột 27/24/24/25
        var w2 = Weights(w, gap, 0.27, 0.24, 0.24, 0.25);
        Place(_pubType, pad, y, w2[0], 62);
        Place(_journal, pad + w2[0] + gap, y, w2[1], 62);
        Place(_publisher, pad + w2[0] + w2[1] + gap * 2, y, w2[2], 62);
        Place(_indexed, pad + w2[0] + w2[1] + w2[2] + gap * 3, y, w2[3], 62);
        y += 66 + 4;

        if (width < 1080)
        {
            // R3 hẹp: 3 cột × 2 hàng
            var w3 = Weights(w, gap, 0.34, 0.33, 0.33);
            Place(_year, pad, y, w3[0], 62);
            Place(_vol, pad + w3[0] + gap, y, w3[1], 62);
            Place(_pages, pad + w3[0] + w3[1] + gap * 2, y, w3[2], 62);
            y += 66;
            Place(_if, pad, y, w3[0], 62);
            Place(_cs, pad + w3[0] + gap, y, w3[1], 62);
            Place(_issn, pad + w3[0] + w3[1] + gap * 2, y, w3[2], 62);
            y += 66 + 4;
        }
        else
        {
            var w3 = Weights(w, gap, 0.09, 0.16, 0.18, 0.14, 0.13, 0.30);
            int x = pad;
            Place(_year, x, y, w3[0], 62); x += w3[0] + gap;
            Place(_vol, x, y, w3[1], 62); x += w3[1] + gap;
            Place(_pages, x, y, w3[2], 62); x += w3[2] + gap;
            Place(_if, x, y, w3[3], 62); x += w3[3] + gap;
            Place(_cs, x, y, w3[4], 62); x += w3[4] + gap;
            Place(_issn, x, y, w3[5], 62);
            y += 66 + 4;
        }

        // R4: DOI 38% + URL 38% + Access 24%
        var w4 = Weights(w, gap, 0.38, 0.38, 0.24);
        Place(_doi, pad, y, w4[0], 62);
        _doiCheckRect = new Rectangle(pad + w4[0] - 150, y + 22, 146, 16);
        Place(_url, pad + w4[0] + gap, y, w4[1], 62);
        Place(_access, pad + w4[0] + w4[1] + gap * 2, y, w4[2], 62);
        y += 66 + 16;

        // R5: tóm tắt + từ khóa
        if (width < 1080)
        {
            LayoutAbstract(pad, y, w, 190);
            y += 190 + 14;
            LayoutKeywords(pad, y, w, 136);
        }
        else
        {
            int wAbs = (int)(w * 0.62);
            LayoutAbstract(pad, y, wAbs, 190);
            LayoutKeywords(pad + wAbs + gap, y, w - wAbs - gap, 190);
        }
        _addKeyword.Visible = true;
        Invalidate();
    }

    private static int[] Weights(int total, int gap, params double[] fr)
    {
        int avail = total - gap * (fr.Length - 1);
        var result = new int[fr.Length];
        double sum = 0;
        foreach (var f in fr) sum += f;
        for (int i = 0; i < fr.Length; i++)
            result[i] = (int)(avail * fr[i] / sum);
        return result;
    }

    private static void Place(Control c, int x, int y, int w, int h)
    {
        c.SetBounds(x, y, Math.Max(60, w), h);
    }

    private void LayoutAbstract(int x, int y, int w, int h)
    {
        _abstractBox.SetBounds(x + 13, y + 44, w - 28, h - 58);
        _tabEn.Location = new Point(x + w - _tabEn.Width - _tabVi.Width - 12, y - 2);
        _tabVi.Location = new Point(x + w - _tabVi.Width, y - 2);
        _abstractRect = new Rectangle(x, y + 26, w, h - 26);
    }

    private void LayoutKeywords(int x, int y, int w, int h)
    {
        _keywordRect = new Rectangle(x, y + 26, w, h - 26);
        _addKeyword.Location = new Point(x + w - _addKeyword.Width, y + 32);
        int cx = x + 2, cy = y + 34;
        using (var g = CreateGraphics())
        {
            foreach (var chip in _chips)
            {
                int cw = chip.PreferredChipWidth(g);
                if (cx + cw > x + w && cx > x + 2) { cx = x + 2; cy += 36; }
                chip.SetBounds(cx, cy, cw, 30);
                cx += cw + 8;
            }
        }
    }

    private Rectangle _abstractRect, _keywordRect;

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        int used = EditorPainting.DrawSectionHeader(g, new Rectangle(20, 4, Width - 40, 48), "2",
            "THÔNG TIN XUẤT BẢN CHUẨN HÓA (BIBLIOGRAPHIC METADATA)",
            null, "(*) Trường bắt buộc kê khai theo quy định trường ĐH Điện Lực");

        // ----- Khung tóm tắt -----
        int labY = _abstractRect.Y - 24;
        Gfx.String(g, "Tóm tắt học thuật (Structured Abstract)", SmallBd, TextBody,
            new Rectangle(_abstractRect.X, labY, 300, 16), StringAlignment.Near);
        Gfx.String(g, _wordCount, Micro, TextMuted,
            new Rectangle(_abstractRect.X + 286, labY + 1, 80, 14), StringAlignment.Near);

        Gfx.FillRR(g, _abstractRect, 8, Color.White);
        Gfx.DrawRR(g, _abstractRect, 8, BorderStrong);

        // ----- Khung từ khóa -----
        Gfx.String(g, "Từ khóa học thuật (Keywords)", SmallBd, TextBody,
            new Rectangle(_keywordRect.X, _keywordRect.Y - 24, 260, 16), StringAlignment.Near);
        Gfx.String(g, _tagCount, Micro, TextMuted,
            new Rectangle(_keywordRect.X + 210, _keywordRect.Y - 23, 80, 14), StringAlignment.Near);
        Gfx.FillRR(g, _keywordRect, 8, SurfaceLow);
        Gfx.DrawRR(g, _keywordRect, 8, Border);

        // Ghi chú "Kiểm tra trực tiếp" cạnh DOI (màu Info)
        if (_doiCheckRect.Width > 0)
        {
            Gfx.String(g, "Kiểm tra trực tiếp ↗", MicroBold, Info, _doiCheckRect, StringAlignment.Near);
        }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (_doiCheckRect.Contains(e.Location))
            Hint?.Invoke($"Mở resolver Crossref cho DOI: {_doi.TextValue}");
    }
}

/// <summary>
/// Section 3 — Danh sách Tác giả &amp; Phân định Vai trò (CRediT Taxonomy):
/// bảng 8 cột với thao tác lên/xuống/xoá/sửa từng dòng, thanh tổng kết tỷ lệ,
/// giờ NCKH và tiền thưởng; nút thêm tác giả EPU / ngoài trường / tự động QĐ 412.
/// </summary>
public sealed class CreditTableBlock : EpuPanel
{
    public event Action<int>? RowMoveUp, RowMoveDown, RowDelete, RowEdit;
    public event Action? AddEpuClicked, AddExternalClicked, AutoCalcClicked;
    public event Action<string>? Hint;

    private readonly FlatButton _addEpu = new()
    {
        Text = "Thêm Tác giả EPU", Icon = IconId.Person, TextFont = SmallBd,
        Fill = Primary, TextColor = Color.White, Size = new Size(172, 32), Radius = 6
    };
    private readonly FlatButton _addExt = new()
    {
        Text = "Thêm Tác giả Ngoài trường", Icon = IconId.Globe, TextFont = SmallBd,
        Fill = Card, BorderColor = BorderStrong, TextColor = TextSecond, Size = new Size(226, 32), Radius = 6
    };
    private readonly FlatButton _auto = new()
    {
        Text = "Tự động tính theo QĐ 412", Icon = IconId.FactCheck, TextFont = SmallBd,
        Fill = Secondary, TextColor = Color.White, Size = new Size(228, 32), Radius = 6
    };

    private List<AuthorRowModel> _rows = new();
    private readonly List<(Rectangle up, Rectangle down, Rectangle del)> _hits = new();
    private int _rowH = 92;

    public CreditTableBlock()
    {
        BackColor = Card;
        _addEpu.Clicked += (_, _) => { AddEpuClicked?.Invoke(); Hint?.Invoke("Thêm tác giả nội bộ EPU — tra cứu theo mã CB / ORCID"); };
        _addExt.Clicked += (_, _) => { AddExternalClicked?.Invoke(); Hint?.Invoke("Thêm tác giả ngoài trường — không tính giờ NCKH theo QĐ 412"); };
        _auto.Clicked += (_, _) => { AutoCalcClicked?.Invoke(); Hint?.Invoke("Đã tự động chuẩn hóa phân bổ % theo QĐ 412 (tổng = 100%)"); };
        Controls.AddRange(new Control[] { _addEpu, _addExt, _auto });
    }

    public void SetRows(IReadOnlyList<AuthorRowModel> rows)
    {
        _rows = new List<AuthorRowModel>(rows);
        Invalidate();
    }

    public int NeededHeight(int width)
    {
        int n = Math.Max(_rows.Count, 1);
        return 56 + 40 + n * 92 + 12 + 44 + 20 + (width < 1240 ? 44 : 0);
    }

    public void Reflow(int width)
    {
        Height = NeededHeight(width);
        int right = width - 24;
        int by = width < 1240 ? 78 : 14;
        _auto.Location = new Point(right - _auto.Width, by); right -= _auto.Width + 8;
        _addExt.Location = new Point(right - _addExt.Width, by); right -= _addExt.Width + 8;
        _addEpu.Location = new Point(right - _addEpu.Width, by);
        _rowH = 92;
    }

    // Cột: STT | Họ tên | Đơn vị | Liên hệ | CRediT | Tỷ lệ | Quyền lợi | Thao tác
    private static readonly double[] ColFrac = { 0.055, 0.215, 0.215, 0.10, 0.175, 0.075, 0.115, 0.05 };

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        EditorPainting.DrawSectionHeader(g, new Rectangle(20, 4, Width - 40, 48), "3",
            "DANH SÁCH TÁC GIẢ & PHÂN ĐỊNH VAI TRÒ (CREDIT TAXONOMY)",
            "Theo tiêu chuẩn CRediT quốc tế & Quy định phân bổ giờ nghiên cứu QĐ 412/ĐHĐL");

        int pad = 20;
        int w = Width - pad * 2;
        int tableY = Width < 1240 ? 118 : 56;

        // ----- Header hàng tiêu đề cột -----
        var headRect = new Rectangle(pad, tableY, w, 40);
        Gfx.FillRR(g, headRect, 8, SurfaceLow);
        string[] cols =
        {
            "STT", "Họ và tên / Học hàm,\nhọc vị", "Đơn vị công tác\n& Mã số", "Tác giả\nliên hệ",
            "Vai trò theo chuẩn\nCRediT", "Tỷ lệ (%)", "Quy đổi\nquyền lợi", "Thao tác"
        };
        int x = pad + 8;
        for (int i = 0; i < cols.Length; i++)
        {
            int cw = (int)(w * ColFrac[i]);
            var lines = cols[i].Split('\n');
            for (int li = 0; li < lines.Length; li++)
                Gfx.String(g, lines[li], MicroBold, TextSecond,
                    new Rectangle(x, tableY + 7 + li * 13, cw - 6, 13), StringAlignment.Near);
            x += cw;
        }

        // ----- Các dòng tác giả -----
        _hits.Clear();
        int y = tableY + 40;
        for (int r = 0; r < _rows.Count; r++)
        {
            var row = _rows[r];
            var rowRect = new Rectangle(pad, y, w, _rowH - 2);
            Gfx.FillRR(g, rowRect, 0, r % 2 == 1 ? SurfaceLow : Color.White);
            using (var sp = new Pen(Border)) g.DrawLine(sp, pad, y + _rowH - 1, pad + w, y + _rowH - 1);

            int cx = pad + 8;
            int cwi = (int)(w * ColFrac[0]);
            // STT
            var st = new Rectangle(cx, y + (_rowH - 2) / 2 - 13, 26, 26);
            Gfx.FillRR(g, st, 13, r == 0 ? Primary : SurfaceAlt);
            Gfx.String(g, (r + 1).ToString(), CaptionBd, r == 0 ? Color.White : TextSecond, st, StringAlignment.Center);
            cx += cwi;

            // Họ tên + badge + ORCID
            cwi = (int)(w * ColFrac[1]);
            Gfx.String(g, row.FullName, SmallBd, TextPrimary, new Rectangle(cx, y + 14, cwi - 10, 16), StringAlignment.Near);
            int nx = cx + (int)Gfx.Measure(g, row.FullName, SmallBd).Width + 8;
            if (row.Badge is { } badge)
            {
                int bw = (int)Gfx.Measure(g, badge, MicroBold).Width + 12;
                var br = new Rectangle(nx, y + 12, bw, 17);
                var bColor = row.BadgeKind == ColorKind.Primary ? Primary : Info;
                Gfx.FillRR(g, br, 3, bColor);
                Gfx.String(g, badge, MicroBold, Color.White, br, StringAlignment.Center);
            }
            if (row.IdLine is { } id)
                Gfx.String(g, id, Micro, TextMuted, new Rectangle(cx, y + 34, cwi - 10, 13), StringAlignment.Near);
            cx += cwi;

            // Đơn vị công tác
            cwi = (int)(w * ColFrac[2]);
            var affLines = TextFlow.Wrap(g, row.Affiliation, Micro, cwi - 12);
            int ay = y + 14;
            foreach (var al in affLines.Take(2))
            {
                Gfx.String(g, al, Micro, TextSecond, new Rectangle(cx, ay, cwi - 12, 13), StringAlignment.Near);
                ay += 14;
            }
            if (row.AffiliationSub is { } sub)
                Gfx.String(g, sub, Micro, TextMuted, new Rectangle(cx, ay, cwi - 12, 13), StringAlignment.Near);
            if (row.StaffCode is { } code)
                Gfx.String(g, code, Micro, TextMuted, new Rectangle(cx, y + _rowH - 34, cwi - 12, 13), StringAlignment.Near);
            cx += cwi;

            // Tác giả liên hệ
            cwi = (int)(w * ColFrac[3]);
            if (row.Corresponding)
            {
                var cp = new Rectangle(cx, y + (_rowH - 2) / 2 - 10, (int)Gfx.Measure(g, "Corresponding", MicroBold).Width + 18, 20);
                Gfx.FillRR(g, cp, 10, InfoTint);
                Gfx.String(g, "Corresponding", MicroBold, Info, cp, StringAlignment.Center);
            }
            cx += cwi;

            // CRediT pills (xếp dọc tối đa 3)
            cwi = (int)(w * ColFrac[4]);
            int py = y + 12;
            foreach (var role in row.CreditRoles.Take(3))
            {
                int pw = Math.Min(cwi - 14, (int)Gfx.Measure(g, role, Micro).Width + 16);
                var pr = new Rectangle(cx, py, pw, 19);
                Gfx.FillRR(g, pr, 9, InfoTint);
                Gfx.String(g, role, Micro, Info, new Rectangle(pr.X + 8, pr.Y, pw - 10, pr.Height), StringAlignment.Near);
                py += 22;
            }
            cx += cwi;

            // Tỷ lệ %
            cwi = (int)(w * ColFrac[5]);
            var pctStr = row.Percent.ToString("0");
            var pctRect = new Rectangle(cx, y + (_rowH - 2) / 2 - 12, cwi - 8, 24);
            Gfx.String(g, pctStr, new Font("Segoe UI", 16f, FontStyle.Bold, GraphicsUnit.Pixel), TextPrimary,
                new Rectangle(pctRect.X, pctRect.Y, pctRect.Width - 14, 24), StringAlignment.Center);
            int pctW = (int)Gfx.Measure(g, pctStr, new Font("Segoe UI", 16f, FontStyle.Bold, GraphicsUnit.Pixel)).Width;
            Gfx.String(g, "%", MicroBold, TextMuted,
                new Rectangle(pctRect.X + (pctRect.Width - 14 + pctW) / 2, pctRect.Y + 8, 14, 14), StringAlignment.Near);
            cx += cwi;

            // Quy đổi quyền lợi
            cwi = (int)(w * ColFrac[6]);
            if (row.IsExternal)
            {
                Gfx.String(g, "Tác giả ngoài EPU", MicroBold, TextSecond,
                    new Rectangle(cx, y + (_rowH - 2) / 2 - 16, cwi - 8, 14), StringAlignment.Near);
                Gfx.String(g, "Không tính giờ", Micro, TextMuted,
                    new Rectangle(cx, y + (_rowH - 2) / 2 + 1, cwi - 8, 13), StringAlignment.Near);
            }
            else
            {
                Gfx.String(g, row.HoursLabel, MicroBold, TextPrimary,
                    new Rectangle(cx, y + (_rowH - 2) / 2 - 16, cwi - 8, 14), StringAlignment.Near);
                Gfx.String(g, row.MoneyLabel, MicroBold, Secondary,
                    new Rectangle(cx, y + (_rowH - 2) / 2 + 1, cwi - 8, 13), StringAlignment.Near);
            }
            cx += cwi;

            // Thao tác: ↑ ↓ 🗑 (dòng 1 không có xoá — theo mockup là ✎)
            cwi = (int)(w * ColFrac[7]);
            int ax = cx + 4, ayC = y + (_rowH - 2) / 2 - 8;
            var up = new Rectangle(ax, ayC, 18, 16);
            var down = new Rectangle(ax + 22, ayC, 18, 16);
            var del = new Rectangle(ax + 44, ayC, 18, 16);
            EditorPainting.DrawArrow(g, up, true, r > 0 ? Info : BorderStrong);
            EditorPainting.DrawArrow(g, down, false, r < _rows.Count - 1 ? Info : BorderStrong);
            if (r == 0)
                Icons.Draw(g, IconId.Pencil, del.X + 2, del.Y + 1, 13, TextMuted);
            else
            {
                // Vẽ thùng rác mini: nắp + thân
                using (var pen = new Pen(Secondary, 1.5f) { StartCap = LineCap.Round })
                {
                    g.DrawLine(pen, del.X + 3, del.Y + 4, del.X + 15, del.Y + 4);
                    g.DrawLine(pen, del.X + 6, del.Y + 4, del.X + 6, del.Y + 1);
                    g.DrawLine(pen, del.X + 12, del.Y + 4, del.X + 12, del.Y + 1);
                    g.DrawRectangle(pen, del.X + 5, del.Y + 6, 8, 9);
                    g.DrawLine(pen, del.X + 8, del.Y + 8, del.X + 8, del.Y + 13);
                    g.DrawLine(pen, del.X + 10, del.Y + 8, del.X + 10, del.Y + 13);
                }
            }
            _hits.Add((up, down, del));
            y += _rowH;
        }

        // ----- Thanh tổng kết -----
        y += 10;
        var sum = new Rectangle(pad, y, w, 44);
        Gfx.FillRR(g, sum, 8, SurfaceLow);

        bool match = Math.Abs(TotalPercent - 100.0) < 0.001;
        int sx = sum.X + 16;
        Icons.Draw(g, IconId.CheckCircle, sx, sum.Y + 14, 16, match ? Success : Warning);
        sx += 24;
        Gfx.String(g, "Tổng tỷ lệ đóng góp phân bổ:", Caption, TextSecond,
            new Rectangle(sx, sum.Y + 14, 200, 16), StringAlignment.Near);
        sx += 186;
        string matchText = match ? "100.0% (Khớp hợp lệ ✓)" : $"{TotalPercent:0.0}% (Chưa khớp — cần tổng 100%)";
        Gfx.String(g, matchText, CaptionBd, match ? Success : Warning,
            new Rectangle(sx, sum.Y + 14, 210, 16), StringAlignment.Near);
        sx += 224;
        using (var sp2 = new Pen(BorderStrong)) g.DrawLine(sp2, sx, sum.Y + 10, sx, sum.Bottom - 10);
        sx += 12;
        Gfx.String(g, "Tổng giờ EPU tính nhận:", Caption, TextSecond,
            new Rectangle(sx, sum.Y + 14, 150, 16), StringAlignment.Near);
        sx += 152;
        Gfx.String(g, $"{TotalHours:0.0} giờ", CaptionBd, TextPrimary,
            new Rectangle(sx, sum.Y + 14, 80, 16), StringAlignment.Near);
        sx += 92;
        using (var sp3 = new Pen(BorderStrong)) g.DrawLine(sp3, sx, sum.Y + 10, sx, sum.Bottom - 10);
        sx += 12;
        Gfx.String(g, "Tổng tiền thưởng phân bổ:", Caption, TextSecond,
            new Rectangle(sx, sum.Y + 14, 170, 16), StringAlignment.Near);
        sx += 156;
        Gfx.String(g, $"{TotalMoney:N0} VNĐ", CaptionBd, Secondary,
            new Rectangle(sx, sum.Y + 14, 150, 16), StringAlignment.Near);
        sx += (int)Gfx.Measure(g, $"{TotalMoney:N0} VNĐ", CaptionBd).Width + 8;
        Gfx.String(g, "(Ngoại trừ tác giả ngoài)", Micro, TextMuted,
            new Rectangle(sx, sum.Y + 16, 180, 14), StringAlignment.Near);
    }

    private double TotalPercent
    {
        get { double s = 0; foreach (var r in _rows) s += r.Percent; return s; }
    }
    private double TotalHours
    {
        get { double s = 0; foreach (var r in _rows) if (!r.IsExternal) s += r.Hours; return s; }
    }
    private double TotalMoney
    {
        get { double s = 0; foreach (var r in _rows) if (!r.IsExternal) s += r.Money; return s; }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        foreach (var (up, down, del) in _hits)
            if (up.Contains(e.Location) || down.Contains(e.Location) || del.Contains(e.Location))
            { Cursor = Cursors.Hand; return; }
        Cursor = Cursors.Default;
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        for (int i = 0; i < _hits.Count; i++)
        {
            var (up, down, del) = _hits[i];
            if (up.Contains(e.Location))
            {
                if (i > 0) { RowMoveUp?.Invoke(i); Hint?.Invoke($"Đã đưa \"{_rows[i].FullName}\" lên vị trí {i}"); }
                else Hint?.Invoke("Tác giả đầu tiên không thể di chuyển lên nữa");
                return;
            }
            if (down.Contains(e.Location))
            {
                if (i < _rows.Count - 1) { RowMoveDown?.Invoke(i); Hint?.Invoke($"Đã đưa \"{_rows[i].FullName}\" xuống vị trí {i + 2}"); }
                else Hint?.Invoke("Tác giả cuối cùng không thể di chuyển xuống nữa");
                return;
            }
            if (del.Contains(e.Location))
            {
                if (i == 0)
                {
                    RowEdit?.Invoke(0);
                    Hint?.Invoke("First Author không thể gỡ — đã mở trình chỉnh sửa hồ sơ tác giả chính");
                }
                else
                {
                    string name = _rows[i].FullName;
                    RowDelete?.Invoke(i);
                    Hint?.Invoke($"Đã gỡ \"{name}\" khỏi danh sách tác giả");
                }
                return;
            }
        }
    }
}

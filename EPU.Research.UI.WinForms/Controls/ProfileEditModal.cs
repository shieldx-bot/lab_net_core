using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Data;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// MÀN HÌNH 7b — Modal "Chỉnh sửa lý lịch khoa học &amp; thiết lập chỉ tiêu hướng dẫn"
/// (screen_07_profile_edit_modal). 4 khối: (1) Định danh học thuật &amp; ảnh đại diện,
/// (2) Định danh quốc tế &amp; liên lạc, (3) Hướng nghiên cứu &amp; từ khóa chuyên sâu,
/// (4) Chỉ tiêu hướng dẫn sinh viên FR-STUD-01 (stepper chỉ tiêu + toggle tiếp nhận).
/// Ctrl+Enter lưu, ESC hủy; đồng hồ tự động lưu nháp ở footer.
/// </summary>
public sealed class ProfileEditDialog : Form
{
    public const int ContentW = 1120;

    private readonly ProfileEditModel _model;
    private readonly EpuPanel _scrollHost = new() { AutoScroll = true };
    private readonly EditCanvas _canvas;
    private readonly FlatButton _closeBtn, _cancelBtn, _saveBtn, _orcidBtn, _uploadBtn, _deleteBtn;
    private readonly Label _autosave;

    /// <summary>Gợi ý trạng thái bắn về màn hình chủ.</summary>
    public event Action<string>? Hint;

    /// <summary>Bắn mô hình đã chỉnh khi người dùng lưu (FR-USER-03).</summary>
    public event Action<ProfileEditModel>? Saved;

    public ProfileEditDialog(ProfileEditModel model)
    {
        _model = model;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        KeyPreview = true;
        BackColor = Card;
        DoubleBuffered = true;
        int totalH = 78 + EditCanvas.ComputeHeight() + 56;
        Size = new Size(ContentW + 2 * 16, Math.Min(totalH, SystemInformation.VirtualScreen.Height - 50));

        // ----- Controls thật trên canvas -----
        _closeBtn = new FlatButton
        {
            Text = "", Icon = IconId.None, TextFont = SmallBd,
            Fill = WithAlpha(Color.White, 24), BorderColor = Color.Transparent, TextColor = Color.White,
            Size = new Size(38, 38), Radius = 8
        };
        _closeBtn.Clicked += (_, _) => Close();

        _cancelBtn = new FlatButton
        {
            Text = "Hủy bỏ (ESC)", TextFont = SmallBd,
            Fill = Card, BorderColor = Border, TextColor = TextSecond, Size = new Size(150, 40), Radius = 8
        };
        _cancelBtn.Clicked += (_, _) => Close();

        _saveBtn = new FlatButton
        {
            Text = "Lưu thay đổi & Cập nhật Hồ sơ (Ctrl+Enter)", Icon = IconId.FactCheck, TextFont = SmallBd,
            Fill = Primary, TextColor = Color.White, Size = new Size(352, 40), Radius = 8
        };
        _saveBtn.Clicked += (_, _) => Save();

        _orcidBtn = new FlatButton
        {
            Text = "Xác thực ORCID", Icon = IconId.Bolt, TextFont = SmallBd,
            Fill = Primary, TextColor = Color.White, Size = new Size(168, 34), Radius = 8
        };
        _orcidBtn.Clicked += (_, _) => Hint?.Invoke(
            "ORCID đã đồng bộ — kiểm tra thành công với Public API orcid.org (v3.0)");

        _uploadBtn = new FlatButton
        {
            Text = "Tải ảnh mới", TextFont = SmallBd,
            Fill = Card, BorderColor = Border, TextColor = TextSecond, Size = new Size(128, 30), Radius = 6
        };
        _uploadBtn.Clicked += (_, _) => Hint?.Invoke("Chọn ảnh đại diện JPG/PNG ≤ 2MB (Chuẩn 1:1) — FR-USER-03");

        _deleteBtn = new FlatButton
        {
            Text = "Xóa", TextFont = SmallBd,
            Fill = Card, BorderColor = Border, TextColor = TextSecond, Size = new Size(64, 30), Radius = 6
        };
        _deleteBtn.Clicked += (_, _) => Hint?.Invoke("Xóa ảnh đại diện tùy chỉnh, quay về ảnh chính quy TCCB");

        // ----- TextBox / ComboBox -----
        var nameBox = MakeBox(_model.FullName, readOnly: true);
        var cmbTitle = new ComboBox
        {
            Font = Small, DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = Color.White, FlatStyle = FlatStyle.Flat
        };
        cmbTitle.Items.AddRange(new object[]
        {
            "Phó Giáo sư, Tiến sĩ (PGS.TS)", "Giáo sư, Tiến sĩ (GS.TS)", "Tiến sĩ (TS)", "Thạc sĩ (ThS)", "Kỹ sư (KS)"
        });
        cmbTitle.SelectedItem = _model.AcademicTitle;

        var txtLab = MakeBox(_model.LabTitle);
        var txtUnit = MakeBox(_model.UnitLine);
        var txtOrcid = MakeBox(_model.Orcid);
        var txtScopus = MakeBox(_model.ScopusId);
        var txtScholar = MakeBox(_model.ScholarUrl);
        var txtWos = MakeBox(_model.WosId);
        var txtEmail = MakeBox(_model.Email, readOnly: true);
        var txtPhone = MakeBox(_model.Phone);
        var txtKeyword = MakeBox("", placeholder: "+ Thêm từ khóa mới...");
        var txtRequire = new TextBox
        {
            Font = Small, BorderStyle = BorderStyle.FixedSingle, Multiline = true,
            Text = _model.Requirements, BackColor = Color.White
        };

        _canvas = new EditCanvas(_model)
        {
            NameBox = nameBox, TitleCombo = cmbTitle, LabBox = txtLab, UnitBox = txtUnit,
            OrcidBox = txtOrcid, ScopusBox = txtScopus, ScholarBox = txtScholar, WosBox = txtWos,
            EmailBox = txtEmail, PhoneBox = txtPhone, KeywordBox = txtKeyword, RequireBox = txtRequire,
            Hint = h => Hint?.Invoke(h)
        };

        // Enter ở ô "+ Thêm từ khóa mới..." → tạo chip (FR-STUD-01: bắt cặp đề tài SV)
        txtKeyword.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            var kw = txtKeyword.Text.Trim();
            if (kw.Length == 0) return;
            if (_model.Keywords.Contains(kw, StringComparer.OrdinalIgnoreCase))
            {
                Hint?.Invoke($"Từ khóa \"{kw}\" đã tồn tại trong hồ sơ");
                return;
            }
            if (_model.Keywords.Count >= 8)
            {
                Hint?.Invoke("Tối đa 8 từ khóa chuyên sâu cho thuật toán MCDA bắt cặp");
                return;
            }
            _model.Keywords.Add(kw);
            txtKeyword.Text = "";
            _canvas.Invalidate();
            Hint?.Invoke($"Đã thêm từ khóa \"{kw}\" — MCDA sẽ cập nhật bảng bắt cặp đề tài SV");
        };

        _autosave = new Label
        {
            Font = SmallBd, ForeColor = TextSecond, BackColor = Color.Transparent,
            Text = "●  Tự động lưu nháp lúc: " + DateTime.Now.ToString("HH:mm:ss"),
            AutoSize = true
        };
        var clock = new System.Windows.Forms.Timer { Interval = 1000 };
        clock.Tick += (_, _) => _autosave.Text = "●  Tự động lưu nháp lúc: " + DateTime.Now.ToString("HH:mm:ss");
        clock.Start();

        _scrollHost.Controls.Add(_canvas);
        Controls.Add(_scrollHost);
        // Controls nhập liệu là con của CANVAS để cuộn theo nội dung
        _canvas.Controls.AddRange(new Control[] { nameBox, cmbTitle, txtLab, txtUnit, txtOrcid, txtScopus, txtScholar, txtWos, txtEmail, txtPhone, txtKeyword, txtRequire, _orcidBtn, _uploadBtn, _deleteBtn });
        Controls.AddRange(new Control[] { _autosave, _closeBtn, _cancelBtn, _saveBtn });

        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape) Close();
            else if (e.Control && e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Save();
            }
        };
        LayoutControls();
    }

    private static TextBox MakeBox(string text, bool readOnly = false, string? placeholder = null) => new()
    {
        Font = Small,
        BorderStyle = BorderStyle.FixedSingle,
        Text = text,
        ReadOnly = readOnly,
        BackColor = readOnly ? SurfaceLow : Color.White,
        PlaceholderText = placeholder ?? ""
    };

    /// <summary>Chép nội dung các control nhập liệu về mô hình (dùng trước khi lưu/kiểm thử).</summary>
    public void CollectModel() => _canvas.CollectModel();

    private void Save()
    {
        _canvas.CollectModel();
        Saved?.Invoke(_model);
        Hint?.Invoke("Hồ sơ đã được lưu thành công! Đã đồng bộ lại chỉ tiêu đồ án và mã định danh lên CSDL.");
        Close();
    }

    private void LayoutControls()
    {
        int footerH = 56;
        _scrollHost.SetBounds(1, 78, ClientSize.Width - 2, ClientSize.Height - 78 - footerH);
        _scrollHost.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

        _canvas.Location = new Point(0, 0);
        _canvas.Size = new Size(ContentW, EditCanvas.ComputeHeight());
        _canvas.LayoutChildren();

        _closeBtn.Location = new Point(ClientSize.Width - 54, 20);
        _autosave.Location = new Point(24, ClientSize.Height - footerH + 18);
        _cancelBtn.Location = new Point(ClientSize.Width - _cancelBtn.Width - _saveBtn.Width - 36, ClientSize.Height - footerH + 8);
        _saveBtn.Location = new Point(ClientSize.Width - _saveBtn.Width - 18, ClientSize.Height - footerH + 8);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        LayoutControls(); // DPI khác nhau → đặt lại sau khi hiển thị
    }

    // ----- Kéo cửa sổ bằng vùng header -----
    [DllImport("user32.dll")] private static extern bool ReleaseCapture();
    [DllImport("user32.dll")] private static extern int SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Y < 78)
        {
            ReleaseCapture();
            _ = SendMessage(Handle, 0xA1, 0x2, 0);
        }
    }
}

/// <summary>Canvas vẽ 4 khối nội dung của modal; control thật do dialog gắn vào.</summary>
public sealed class EditCanvas : EpuPanel
{
    private readonly ProfileEditModel _model;

    public Action<string>? Hint;

    // Controls thật (đặt vị trí bởi LayoutChildren)
    public TextBox NameBox = null!;
    public ComboBox TitleCombo = null!;
    public TextBox LabBox = null!, UnitBox = null!;
    public TextBox OrcidBox = null!, ScopusBox = null!, ScholarBox = null!, WosBox = null!;
    public TextBox EmailBox = null!, PhoneBox = null!, KeywordBox = null!, RequireBox = null!;

    // Vùng tương tác custom
    private Rectangle _toggleRect, _checkRect;
    private readonly List<(Rectangle chip, Rectangle close, string word)> _chips = new();
    private readonly List<(Rectangle minus, Rectangle plus, int idx)> _steppers = new();

    public EditCanvas(ProfileEditModel model)
    {
        _model = model;
        BackColor = Surface;
        DoubleBuffered = true;
        MouseClick += OnCanvasClick;
        MouseMove += OnCanvasMove;
        MouseLeave += (_, _) => Cursor = Cursors.Default;
    }

    // ------------------------------------------------------------------
    // Tọa độ
    // ------------------------------------------------------------------
    public const int Pad = 24;
    private static int S1Y => 20;
    private static int S1BoxY => S1Y + 34;
    private static int S1BoxH => 232;
    private static int S2Y => S1BoxY + S1BoxH + 22;
    private static int S2BoxY => S2Y + 34;
    private static int S2BoxH => 226;
    private static int S3Y => S2BoxY + S2BoxH + 22;
    private static int S3BoxY => S3Y + 34;
    private static int S3BoxH => 118;
    private static int S4Y => S3BoxY + S3BoxH + 22;
    private static int S4TopY => S4Y + 34;

    public static int ComputeHeight() => S4TopY + 176 + 16 + 100 + 26;

    private int InnerW => Width - Pad * 2;

    public void LayoutChildren()
    {
        int w = Width;

        // Section 1
        NameBox.SetBounds(184, S1BoxY + 40, w - 470 - 184, 30);
        TitleCombo.SetBounds(184, S1BoxY + 108, 300, 30);
        LabBox.SetBounds(504, S1BoxY + 108, w - 504 - 28, 30);
        UnitBox.SetBounds(184, S1BoxY + 176, w - 208 - 184, 30);

        // Section 2
        OrcidBox.SetBounds(Pad, S2BoxY + 44, 420, 30);
        ScopusBox.SetBounds(504, S2BoxY + 44, w - 504 - 28, 30);
        ScholarBox.SetBounds(Pad, S2BoxY + 104, 420, 30);
        WosBox.SetBounds(504, S2BoxY + 104, w - 504 - 28, 30);
        EmailBox.SetBounds(Pad, S2BoxY + 150, 420, 30);
        PhoneBox.SetBounds(504, S2BoxY + 150, w - 504 - 28, 30);

        // Section 3 & 4 — vị trí mặc định (Section 3 được vẽ lại theo chips khi paint)
        KeywordBox.SetBounds(Pad + 14, S3BoxY + 14, 200, 26);
        RequireBox.SetBounds(Pad + 16, S4TopY + 176 + 16 + 40, InnerW - 32, 56);
    }

    /// <summary>Chép nội dung control về mô hình trước khi lưu.</summary>
    public void CollectModel()
    {
        _model.AcademicTitle = TitleCombo.SelectedItem?.ToString() ?? _model.AcademicTitle;
        _model.LabTitle = LabBox.Text.Trim();
        _model.UnitLine = UnitBox.Text.Trim();
        _model.Orcid = OrcidBox.Text.Trim();
        _model.ScopusId = ScopusBox.Text.Trim();
        _model.ScholarUrl = ScholarBox.Text.Trim();
        _model.WosId = WosBox.Text.Trim();
        _model.Phone = PhoneBox.Text.Trim();
        _model.Requirements = RequireBox.Text.Trim();
        // _model.Keywords / PhoneInternalOnly / quotas đã cập nhật trực tiếp qua tương tác
    }

    // ------------------------------------------------------------------
    // Tương tác: toggle, checkbox, chips, stepper
    // ------------------------------------------------------------------
    private void OnCanvasMove(object? sender, MouseEventArgs e)
    {
        bool hand = _toggleRect.Contains(e.Location) || _checkRect.Contains(e.Location)
                 || _chips.Any(c => c.close.Contains(e.Location))
                 || _steppers.Any(s => s.minus.Contains(e.Location) || s.plus.Contains(e.Location));
        Cursor = hand ? Cursors.Hand : Cursors.Default;
    }

    private void OnCanvasClick(object? sender, MouseEventArgs e)
    {
        var p = e.Location;
        if (_toggleRect.Contains(p))
        {
            _model.AcceptingStudents = !_model.AcceptingStudents;
            Hint?.Invoke(_model.AcceptingStudents
                ? "Đã MỞ tiếp nhận sinh viên — hồ sơ hiển thị tại Cổng SV Đăng ký (FR-STUD-01)"
                : "Đã TẠM DỪNG tiếp nhận sinh viên cho học kỳ tới");
            Invalidate();
            return;
        }
        if (_checkRect.Contains(p))
        {
            _model.PhoneInternalOnly = !_model.PhoneInternalOnly;
            Hint?.Invoke(_model.PhoneInternalOnly
                ? "Số điện thoại chỉ hiển thị với Giảng viên nội bộ & Lãnh đạo Khoa"
                : "Số điện thoại hiển thị công khai trên Hồ sơ công khai");
            Invalidate();
            return;
        }
        foreach (var c in _chips)
        {
            if (c.close.Contains(p))
            {
                _model.Keywords.Remove(c.word);
                Hint?.Invoke($"Đã xóa từ khóa \"{c.word}\" — thuật toán MCDA sẽ cập nhật lại bảng bắt cặp");
                Invalidate();
                return;
            }
        }
        foreach (var s in _steppers)
        {
            if (s.minus.Contains(p) || s.plus.Contains(p))
            {
                bool plus = s.plus.Contains(p);
                if (s.idx == 0)
                    _model.QuotaThesisMax = Math.Clamp(_model.QuotaThesisMax + (plus ? 1 : -1), 0, 20);
                else
                    _model.QuotaProjectMax = Math.Clamp(_model.QuotaProjectMax + (plus ? 1 : -1), 0, 20);
                Invalidate();
                return;
            }
        }
    }

    // ------------------------------------------------------------------
    // Vẽ
    // ------------------------------------------------------------------
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Surface);

        DrawSection1(g);
        DrawSection2(g);
        DrawSection3(g);
        DrawSection4(g);
    }

    private void SectionHeader(Graphics g, int y, string title, string badge, Color badgeFg, Color badgeBg)
    {
        using (var db = new SolidBrush(Primary)) g.FillEllipse(db, Pad, y + 7, 9, 9);
        Gfx.String(g, title, new Font("Segoe UI", 12.5f, FontStyle.Bold, GraphicsUnit.Pixel), TextPrimary,
            new Rectangle(Pad + 18, y, InnerW - 200, 22), StringAlignment.Near);
        int bw = (int)Gfx.Measure(g, badge, MicroBold).Width + 20;
        var br = new Rectangle(Width - Pad - bw, y - 1, bw, 22);
        Gfx.FillRR(g, br, 4, badgeBg);
        Gfx.String(g, badge, MicroBold, badgeFg, br, StringAlignment.Center);
    }

    private Rectangle Box(Graphics g, int y, int h)
    {
        var r = new Rectangle(Pad, y, InnerW, h);
        Gfx.FillRR(g, r, 10, Card);
        Gfx.DrawRR(g, r, 10, Border);
        return r;
    }

    private void FieldLabel(Graphics g, int x, int y, string text, string req = "")
    {
        Gfx.String(g, text, MicroBold, TextSecond, new Rectangle(x, y, 320, 16), StringAlignment.Near);
        if (req.Length > 0) Gfx.String(g, req, MicroBold, Secondary, new Rectangle(x + (int)Gfx.Measure(g, text, MicroBold).Width + 2, y, 20, 16), StringAlignment.Near);
    }

    private void DrawSection1(Graphics g)
    {
        SectionHeader(g, S1Y, "1. ĐỊNH DANH HỌC THUẬT & ẢNH ĐẠI DIỆN", "MÃ CÁN BỘ: EPU-10492", TextSecond, SurfaceAlt);
        var box = Box(g, S1BoxY, S1BoxH);
        int by = box.Y;

        // Avatar cột trái
        var av = new Rectangle(Pad + 12, by + 18, 96, 96);
        using (var lgb = new LinearGradientBrush(av, Blend(SurfaceAlt, Info, 0.14f), SurfaceAlt, 55f))
            g.FillPath(lgb, Gfx.RoundRect(av, 10));
        Icons.Draw(g, IconId.Person, av.X + 26, av.Y + 22, 44, Blend(TextMuted, Info, 0.35f));
        var cq = new Rectangle(av.X, av.Bottom + 4, av.Width, 20);
        Gfx.FillRR(g, cq, 4, Primary);
        Gfx.String(g, "CHÍNH QUY", MicroBold, Color.White, cq, StringAlignment.Center);

        // Campos: họ tên (khóa) + badge xác thực
        int fx = 184;
        FieldLabel(g, fx, by + 18, "Họ và tên cán bộ", "*");
        var verified = new Rectangle(Width - 300, by + 15, 268, 22);
        Gfx.FillRR(g, verified, 4, SuccessTint);
        Icons.Draw(g, IconId.CheckCircle, verified.X + 8, verified.Y + 4, 13, Success);
        Gfx.String(g, "Đã xác thực Phòng TCCB", MicroBold, Success, new Rectangle(verified.X + 26, verified.Y, 240, verified.Height), StringAlignment.Center);

        // Ô tên bị khóa (vẽ khung + ổ khóa đè lên TextBox do dialog đặt)
        var nameRect = new Rectangle(NameBox.Left - 6, NameBox.Top - 4, NameBox.Width + 34, NameBox.Height + 8);
        Gfx.DrawRR(g, nameRect, 6, BorderStrong);
        Icons.Draw(g, IconId.Lock, nameRect.Right - 22, nameRect.Y + 8, 15, TextMuted);

        // Học hàm & chức danh
        FieldLabel(g, fx, by + 88, "Học hàm / Học vị");
        FieldLabel(g, 504, by + 88, "Chức danh nghiên cứu / Lab");

        // Đơn vị
        FieldLabel(g, fx, by + 156, "Đơn vị chuyên môn trực thuộc (Khoa / Bộ môn)");
        Icons.Draw(g, IconId.Grid, UnitBox.Right + 8, UnitBox.Top + 7, 15, TextMuted);
    }

    private void DrawSection2(Graphics g)
    {
        SectionHeader(g, S2Y, "2. ĐỊNH DANH HỌC THUẬT QUỐC TẾ & LIÊN LẠC", "Đồng bộ tự động Scopus/WOS", Info, InfoTint);
        var box = Box(g, S2BoxY, S2BoxH);
        int by = box.Y;

        // ORCID
        var idChip = new Rectangle(Pad + 14, by + 16, 30, 20);
        Gfx.FillRR(g, idChip, 4, Success);
        Gfx.String(g, "iD", MicroBold, Color.White, idChip, StringAlignment.Center);
        Gfx.String(g, "Mã ORCID", SmallBd, TextPrimary, new Rectangle(idChip.Right + 10, by + 16, 90, 20), StringAlignment.Center);
        var synced = new Rectangle(idChip.Right + 104, by + 17, 84, 19);
        Gfx.FillRR(g, synced, 4, SuccessTint);
        Gfx.String(g, "Đã đồng bộ", MicroBold, Success, synced, StringAlignment.Center);
        Icons.Draw(g, IconId.Lock, OrcidBox.Right + 10, OrcidBox.Top + 7, 15, TextMuted);

        // Scopus
        int sx = 504;
        var sc = new Rectangle(sx + 14, by + 16, 62, 20);
        Gfx.FillRR(g, sc, 4, Primary);
        Gfx.String(g, "SCOPUS", MicroBold, Color.White, sc, StringAlignment.Center);
        Gfx.String(g, "Scopus Author ID", SmallBd, TextPrimary, new Rectangle(sc.Right + 10, by + 16, 130, 20), StringAlignment.Center);
        var conn = new Rectangle(sc.Right + 146, by + 17, 150, 19);
        Gfx.FillRR(g, conn, 4, SuccessTint);
        Icons.Draw(g, IconId.CheckCircle, conn.X + 6, conn.Y + 3, 12, Success);
        Gfx.String(g, "Đã kết nối Elsevier", MicroBold, Success, new Rectangle(conn.X + 22, conn.Y, 128, conn.Height), StringAlignment.Center);

        // Scholar (trái) & WoS (phải) — hàng 2
        var grad = new Rectangle(Pad + 14, by + 76, 30, 20);
        Gfx.FillRR(g, grad, 4, Info);
        Icons.Draw(g, IconId.Grad, grad.X + 6, grad.Y + 3, 14, Color.White);
        Gfx.String(g, "Google Scholar Profile", SmallBd, TextPrimary, new Rectangle(grad.Right + 10, by + 76, 190, 20), StringAlignment.Center);
        Icons.Draw(g, IconId.Globe, ScholarBox.Right + 10, ScholarBox.Top + 7, 15, TextMuted);

        int wx = 504;
        var wos = new Rectangle(wx + 14, by + 76, 44, 20);
        Gfx.FillRR(g, wos, 4, Secondary);
        Gfx.String(g, "WoS", MicroBold, Color.White, wos, StringAlignment.Center);
        Gfx.String(g, "Web of Science ResearcherID", SmallBd, TextPrimary, new Rectangle(wos.Right + 10, by + 76, 210, 20), StringAlignment.Center);

        // Email & Phone (hàng 3)
        Icons.Draw(g, IconId.Mail, Pad + 14, by + 126, 15, TextMuted);
        Gfx.String(g, "Email công vụ EPU", SmallBd, TextPrimary, new Rectangle(Pad + 38, by + 124, 200, 20), StringAlignment.Center);
        Icons.Draw(g, IconId.Lock, EmailBox.Right + 10, EmailBox.Top + 7, 15, TextMuted);

        Icons.Draw(g, IconId.Bell, 504 + 14, by + 126, 15, TextMuted);
        Gfx.String(g, "Số điện thoại liên lạc", SmallBd, TextPrimary, new Rectangle(504 + 38, by + 124, 200, 20), StringAlignment.Center);

        // Checkbox quyền riêng tư
        _checkRect = new Rectangle(Pad + 14, by + 186, 20, 20);
        Gfx.FillRR(g, _checkRect, 4, _model.PhoneInternalOnly ? Primary : Card);
        if (!_model.PhoneInternalOnly) Gfx.DrawRR(g, _checkRect, 4, BorderStrong);
        if (_model.PhoneInternalOnly)
            Icons.Draw(g, IconId.FactCheck, _checkRect.X + 2, _checkRect.Y + 2, 16, Color.White);
        Gfx.String(g, "Chỉ hiển thị số điện thoại với Giảng viên nội bộ & Lãnh đạo Khoa", Small, TextSecond,
            new Rectangle(_checkRect.Right + 10, by + 185, 520, 20), StringAlignment.Center);
    }

    private void DrawSection3(Graphics g)
    {
        SectionHeader(g, S3Y, "3. HƯỚNG NGHIÊN CỨU & TỪ KHÓA CHUYÊN SÂU", "Hỗ trợ thuật toán MCDA bắt cặp đề tài SV", Purple, PurpleTint);
        var box = Box(g, S3BoxY, S3BoxH);
        int by = box.Y;

        // Vẽ chips từ khóa (đístย từ _model.Keywords) + ô nhập inline
        _chips.Clear();
        int cx = Pad + 14, cy = by + 14;
        int maxW = Width - Pad * 2 - 28;
        foreach (var kw in _model.Keywords.ToList())
        {
            int tw = (int)Gfx.Measure(g, kw, Small).Width;
            int w = tw + 46;
            if (cx + w > maxW) { cx = Pad + 14; cy += 34; }
            var chip = new Rectangle(cx, cy, w, 28);
            Gfx.FillRR(g, chip, 14, InfoTint);
            using (var db = new SolidBrush(Info)) g.FillEllipse(db, chip.X + 10, chip.Y + 11, 6, 6);
            Gfx.String(g, kw, Small, Info, new Rectangle(chip.X + 20, chip.Y, tw + 8, chip.Height), StringAlignment.Center);
            var close = new Rectangle(chip.Right - 22, chip.Y + 6, 16, 16);
            using (var xp = new Pen(TextSecond, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawLine(xp, close.X + 4, close.Y + 4, close.Right - 4, close.Bottom - 4);
                g.DrawLine(xp, close.Right - 4, close.Y + 4, close.X + 4, close.Bottom - 4);
            }
            _chips.Add((chip, close, kw));
            cx += w + 8;
        }
        // Ô "+ Thêm từ khóa mới..." ngay sau chip cuối
        KeywordBox.SetBounds(Math.Min(cx + 2, Width - Pad - 210), cy - 2, 200, 26);

        // Ghi chú dưới
        int ny = by + S3BoxH - 26;
        Gfx.String(g, "Gợi ý từ Scopus Topics: " + string.Join(", ", DemoProfileData.ScopusTopicHints), Micro, TextMuted,
            new Rectangle(Pad + 14, ny, 560, 16), StringAlignment.Near);
        Gfx.String(g, "Ấn Enter để tạo từ khóa", MicroBold, TextSecond,
            new Rectangle(Width - Pad - 190, ny, 176, 16), StringAlignment.Far);
    }

    private void DrawSection4(Graphics g)
    {
        int headerY = S4Y;
        using (var db = new SolidBrush(Primary)) g.FillEllipse(db, Pad, headerY + 7, 9, 9);
        Gfx.String(g, "4. Chỉ tiêu Hướng dẫn Sinh viên (FR-STUD-01)", new Font("Segoe UI", 12.5f, FontStyle.Bold, GraphicsUnit.Pixel),
            TextPrimary, new Rectangle(Pad + 18, headerY, InnerW - 460, 22), StringAlignment.Near);

        // Toggle mở tiếp nhận
        string st = _model.AcceptingStudents ? "ĐANG MỞ TIẾP NHẬN SINH VIÊN (HK2 2025-2026)" : "TẠM DỪNG TIẾP NHẬN SINH VIÊN";
        Color stFg = _model.AcceptingStudents ? Success : TextSecond;
        int stw = (int)Gfx.Measure(g, st, MicroBold).Width + 16;
        var stChip = new Rectangle(Width - Pad - stw - 62, headerY - 2, stw, 22);
        Gfx.FillRR(g, stChip, 4, _model.AcceptingStudents ? SuccessTint : SurfaceAlt);
        Gfx.String(g, st, MicroBold, stFg, stChip, StringAlignment.Center);

        _toggleRect = new Rectangle(stChip.X - 54, headerY - 4, 46, 24);
        Gfx.FillRR(g, _toggleRect, 12, _model.AcceptingStudents ? Success : Blend(TextMuted, Color.White, 0.55f));
        var knob = _model.AcceptingStudents
            ? new Rectangle(_toggleRect.Right - 20, _toggleRect.Y + 3, 18, 18)
            : new Rectangle(_toggleRect.X + 3, _toggleRect.Y + 3, 18, 18);
        using (var kb = new SolidBrush(Color.White)) g.FillEllipse(kb, knob);

        // ----- 2 thẻ chỉ tiêu -----
        _steppers.Clear();
        int cw = (InnerW - 16) / 2;
        DrawQuotaCard(g, Pad, S4TopY, cw, 0,
            "Đồ án Tốt nghiệp Đại học", "Sinh viên năm cuối K16, K17", "MAX 08", "Chỉ tiêu duyệt", "suất",
            _model.QuotaThesisMax, _model.QuotaThesisTaken, 2);
        DrawQuotaCard(g, Pad + cw + 16, S4TopY, cw, 1,
            "Đề tài NCKH Sinh viên", "Giải thưởng SV NCKH cấp Trường / Bộ", "MAX 04", "Chỉ tiêu đề tài", "nhóm",
            _model.QuotaProjectMax, _model.QuotaProjectTaken, 1);

        // ----- Yêu cầu xét duyệt -----
        int ry = S4TopY + 176 + 16;
        var box = new Rectangle(Pad, ry, InnerW, 100);
        Gfx.FillRR(g, box, 10, Card);
        Gfx.DrawRR(g, box, 10, Border);
        Gfx.String(g, DemoProfileData.QuotaRequirementTitle, SmallBd, TextPrimary,
            new Rectangle(Pad + 16, ry + 12, 560, 18), StringAlignment.Near);
        var note = new Rectangle(Width - Pad - 268, ry + 10, 252, 22);
        Gfx.FillRR(g, note, 4, InfoTint);
        Gfx.String(g, DemoProfileData.QuotaRequirementNote, MicroBold, Info, note, StringAlignment.Center);
        // RequireBox do dialog đặt vị trí (multiline)
    }

    private void DrawQuotaCard(Graphics g, int x, int y, int w, int idx,
        string title, string sub, string max, string capLabel, string unit,
        int value, int taken, int projectTaken)
    {
        var card = new Rectangle(x, y, w, 176);
        Gfx.FillRR(g, card, 10, Card);
        Gfx.DrawRR(g, card, 10, Border);

        Gfx.String(g, title, SmallBd, TextPrimary, new Rectangle(x + 16, y + 14, w - 100, 18), StringAlignment.Near);
        Gfx.String(g, sub, Micro, TextMuted, new Rectangle(x + 16, y + 34, w - 100, 15), StringAlignment.Near);
        var mx = new Rectangle(x + w - 92, y + 12, 76, 22);
        Gfx.FillRR(g, mx, 4, InfoTint);
        Gfx.String(g, max, MicroBold, Info, mx, StringAlignment.Center);

        // Stepper
        int sy = y + 62;
        var minus = new Rectangle(x + 16, sy, 34, 34);
        var plus = new Rectangle(x + 150, sy, 34, 34);
        Gfx.FillRR(g, minus, 6, SurfaceLow);
        Gfx.DrawRR(g, minus, 6, Border);
        Gfx.FillRR(g, plus, 6, SurfaceLow);
        Gfx.DrawRR(g, plus, 6, Border);
        using (var p2 = new Pen(TextSecond, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            g.DrawLine(p2, minus.X + 10, minus.Y + 17, minus.Right - 10, minus.Y + 17);
            g.DrawLine(p2, plus.X + 17, plus.Y + 10, plus.X + 17, plus.Bottom - 10);
            g.DrawLine(p2, plus.X + 10, plus.Y + 17, plus.Right - 10, plus.Y + 17);
        }
        Gfx.String(g, value.ToString(), new Font("Segoe UI", 22f, FontStyle.Bold, GraphicsUnit.Pixel), Primary,
            new Rectangle(x + 54, sy - 4, 92, 40), StringAlignment.Center);
        Gfx.String(g, capLabel, MicroBold, TextSecond, new Rectangle(x + 196, sy - 2, 110, 16), StringAlignment.Near);
        Gfx.String(g, unit, Micro, TextMuted, new Rectangle(x + 196, sy + 14, 110, 15), StringAlignment.Near);
        _steppers.Add((minus, plus, idx));

        // Đã nhận / còn trống
        using (var sep = new Pen(Border)) g.DrawLine(sep, x + 16, y + 116, x + w - 16, y + 116);
        int fy = y + 130;
        int free = Math.Max(0, value - taken);
        Gfx.String(g, "Đã nhận:", Small, TextSecond, new Rectangle(x + 16, fy, 62, 18), StringAlignment.Center);
        Gfx.String(g, taken.ToString(), SmallBd, Primary, new Rectangle(x + 78, fy, 22, 18), StringAlignment.Center);
        Gfx.String(g, unit, Micro, TextMuted, new Rectangle(x + 100, fy + 1, 44, 18), StringAlignment.Center);
        Gfx.String(g, "Còn trống:", Small, TextSecond, new Rectangle(x + w / 2 - 10, fy, 70, 18), StringAlignment.Center);
        Gfx.String(g, free.ToString(), SmallBd, Success, new Rectangle(x + w / 2 + 60, fy, 22, 18), StringAlignment.Center);
        Gfx.String(g, unit, Micro, TextMuted, new Rectangle(x + w / 2 + 82, fy + 1, 44, 18), StringAlignment.Center);
    }
}

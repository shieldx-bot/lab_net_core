using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EPU.Research.Application.DTOs;
using EPU.Research.Application.Exceptions;
using EPU.Research.Application.Validators;
using EPU.Research.Domain.Enums;
using EPU.Research.Infrastructure.Exceptions;
using EPU.Research.UI.WinForms.Controls;
using EPU.Research.UI.WinForms.Data;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Forms;

/// <summary>
/// Cổng Xác Thực Tập Trung — tái tạo thiết kế Stitch: panel trái navy (chỉ số + bảng công bố),
/// card xác thực bên phải với 2 tab ĐĂNG NHẬP / ĐĂNG KÝ TÀI KHOẢN MỚI, kết nối CSDL qua IAuthGateway.
/// Đăng nhập: FR-USER-02 (BCrypt + khoá 5 lần/15 phút). Đăng ký: FR-USER-01 ("Chờ xác nhận").
/// Lưu ý: thiết kế gốc không có ô Họ tên/Mật khẩu ở tab đăng ký — bổ sung để khớp
/// UserRegisterRequest của BLL (FullName/Password NOT NULL theo Mục 6.1 SRS).
/// </summary>
public class LoginForm : Form
{
    private readonly IAuthGateway _gateway;
    private readonly BrandPanel _brand = new();
    private readonly AuthCard _card;
    private readonly StatusBarLine _footer = new();

    public LoginForm(IAuthGateway gateway)
    {
        _gateway = gateway;
        AppSession.Gateway = gateway;

        Text = "Cổng Xác Thực Tập Trung — EPU Research Hub";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1300, 940);
        MinimumSize = new Size(1180, 926);
        BackColor = Surface;
        KeyPreview = true;
        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) Close(); };

        _card = new AuthCard(gateway);

        Controls.Add(_card);
        Controls.Add(_brand);
        Controls.Add(_footer);

        Resize += (_, __) => Reflow();
        Load += (_, __) => { Reflow(); _ = _card.LoadDepartmentsAsync(); };
    }

    private void Reflow()
    {
        _footer.SetBounds(0, ClientSize.Height - StatusH, ClientSize.Width, StatusH);
        int brandW = Math.Min(560, ClientSize.Width - 640);
        _brand.SetBounds(0, 0, Math.Max(0, brandW), ClientSize.Height - StatusH);
        int cardW = Math.Min(520, ClientSize.Width - _brand.Width - 2 * 24);
        int cardX = _brand.Width + Math.Max(24, (ClientSize.Width - _brand.Width - cardW) / 2);
        int cardH = Math.Min(872, ClientSize.Height - StatusH - 24);
        _card.SetBounds(cardX, Math.Max(12, (ClientSize.Height - StatusH - cardH) / 2), cardW, cardH);
    }

    // ================= Panel trái: thương hiệu + chỉ số + bảng công bố =================
    private class BrandPanel : EpuPanel
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (var lg = new LinearGradientBrush(ClientRectangle, PrimaryDeep, PrimaryCont, 65f))
                g.FillRectangle(lg, ClientRectangle);
            using (var gp = new Pen(WithAlpha(Color.White, 12)))
            {
                for (int x = 0; x < Width; x += 30) g.DrawLine(gp, x, 0, x, Height);
                for (int y = 0; y < Height; y += 30) g.DrawLine(gp, 0, y, Width, y);
            }

            // ----- Thương hiệu -----
            var logo = new Rectangle(32, 30, 42, 42);
            Gfx.FillRR(g, logo, 10, Color.White);
            Icons.Draw(g, IconId.Bolt, logo.X + 11, logo.Y + 8, 22, Primary);
            Gfx.String(g, "ĐẠI HỌC ĐIỆN LỰC", Title, Color.White, new Rectangle(86, 30, 360, 24), StringAlignment.Near);
            Gfx.String(g, "EPU RESEARCH HUB", MicroBold, OnPrimaryCont, new Rectangle(86, 56, 360, 16), StringAlignment.Near);
            Gfx.String(g, "Hệ thống Tra cứu & Đánh giá Năng lực Nghiên cứu Khoa học",
                Body, InversePrimary, new Rectangle(32, 92, Width - 64, 22), StringAlignment.Near);

            // ----- Nav chips -----
            int nx = 32, ny = 130;
            nx = Chip(g, "Cổng Xác thực", nx, ny, true); nx = Chip(g, "Dịch vụ Công NCKH", nx + 8, ny);
            nx = 32; ny += 36;
            nx = Chip(g, "Hướng dẫn & Biểu mẫu", nx, ny); nx = Chip(g, "Phòng QLKH & HTQT", nx + 8, ny);

            // ----- 4 chỉ số (2x2) -----
            int ty = 218, tw = (Width - 64 - 12) / 2, th = 92;
            Stat(g, IconId.Doc, "Tổng công bố quốc tế (ISI/Scopus)", "1,482", "+18.4% năm 2024", 32, ty, tw, th);
            Stat(g, IconId.Award, "Quartile Q1 Top-Tier", "428", "Tỷ trọng 28.8%", 32 + tw + 12, ty, tw, th);
            Stat(g, IconId.Group, "Giảng viên / Nghiên cứu viên", "685", "92.4% có ORCID/WoS", 32, ty + th + 12, tw, th);
            Stat(g, IconId.Chart, "H-index Toàn Trường", "46", "Citations: 19,830", 32 + tw + 12, ty + th + 12, tw, th);

            // ----- Bảng công bố nổi bật -----
            int py = ty + 2 * th + 12 + 34;
            Gfx.String(g, "Bảng Công Bố Khoa Học Nổi Bật Gần Đây (2023 - 2024)", SmallBd, Color.White,
                new Rectangle(32, py, Width - 64, 20), StringAlignment.Near);
            Gfx.String(g, "Hiển thị 10/1,482 kết quả", Micro, OnPrimaryCont,
                new Rectangle(32, py + 20, Width - 64, 16), StringAlignment.Near);

            int ry = py + 46;
            ry = Pub(g, ry, "Q1", BadgeQ1, "Deep Learning-Based Adaptive Islanding Detection for High-Penetration Photovoltaic Power Grids",
                "IEEE Transactions on Power Systems • 2024");
            ry = Pub(g, ry, "Q2", BadgeQ2, "Optimal Power Flow in Microgrids with Integrated Battery Energy Storage and Wind Generators",
                "Applied Energy (Elsevier) • 2023");
            ry = Pub(g, ry, "Q1", BadgeQ1, "Cybersecurity Vulnerabilities and Resilient Mitigation in Smart Grid Communication Infrastructures",
                "Renewable and Sustainable Energy Reviews • 2024");

            // ----- Đáy: định danh chuẩn -----
            Gfx.String(g, "Chuẩn định danh: ORCID / Scopus ID / WoS ResearcherID", Micro, OnPrimaryCont,
                new Rectangle(32, Height - 40, Width - 64, 16), StringAlignment.Near);
            Gfx.String(g, "© 2024 Đại học Điện Lực (EPU)", Micro, WithAlpha(Color.White, 130),
                new Rectangle(32, Height - 22, Width - 64, 16), StringAlignment.Near);
        }

        private int Chip(Graphics g, string text, int x, int y, bool active = false)
        {
            int w = (int)Gfx.Measure(g, text, Small).Width + 24;
            var r = new Rectangle(x, y, w, 28);
            Gfx.FillRR(g, r, 14, active ? Color.White : WithAlpha(Color.White, 18));
            Gfx.DrawRR(g, r, 14, active ? Color.White : WithAlpha(Color.White, 55));
            Gfx.String(g, text, Small, active ? Primary : WithAlpha(Color.White, 220), r, StringAlignment.Center);
            return x + w;
        }

        private void Stat(Graphics g, IconId icon, string label, string value, string delta, int x, int y, int w, int h)
        {
            var r = new Rectangle(x, y, w, h);
            Gfx.FillRR(g, r, 10, WithAlpha(Color.White, 22));
            Gfx.DrawRR(g, r, 10, WithAlpha(Color.White, 40));
            Gfx.String(g, label.ToUpperInvariant(), MicroBold, OnPrimaryCont, new Rectangle(x + 14, y + 10, w - 50, 26), StringAlignment.Near);
            Gfx.String(g, value, H2, Color.White, new Rectangle(x + 14, y + 30, w - 60, 28), StringAlignment.Near);
            Gfx.String(g, delta, Micro, FromHex("#6EE7A0"), new Rectangle(x + 14, y + h - 22, w - 24, 16), StringAlignment.Near);
            Icons.Draw(g, icon, x + w - 34, y + 12, 18, InversePrimary);
        }

        private int Pub(Graphics g, int y, string q, Color qc, string title, string venue)
        {
            var r = new Rectangle(32, y, Width - 64, 58);
            Gfx.FillRR(g, r, 8, WithAlpha(Color.White, 14));
            var badge = new Rectangle(r.X + 10, r.Y + 8, 30, 18);
            Gfx.FillRR(g, badge, 4, qc);
            Gfx.String(g, q, MicroBold, Color.White, badge, StringAlignment.Center);
            using (var b = new SolidBrush(WithAlpha(Color.White, 235)))
            using (var fmt = new StringFormat { Trimming = StringTrimming.EllipsisCharacter })
                g.DrawString(title, Small, b, new RectangleF(r.X + 50, r.Y + 7, r.Width - 62, 30), fmt);
            Gfx.String(g, venue, Micro, OnPrimaryCont, new Rectangle(r.X + 50, r.Y + 36, r.Width - 62, 14), StringAlignment.Near);
            return y + 66;
        }
    }

    // ================= Card xác thực trung tâm =================
    private class AuthCard : EpuPanel
    {
        private const int BodyTop = 156; // sau: caption + tiêu đề + mô tả + hàng tab

        private readonly IAuthGateway _gateway;
        private int _tab; // 0 = đăng nhập, 1 = đăng ký

        // ----- Controls tab Đăng nhập (FR-USER-02) -----
        private readonly FieldBox _email = new(
            "Email Trường hoặc Mã số Cán bộ / Sinh viên", "namnv@epu.edu.vn",
            "Ví dụ: namnv@epu.edu.vn hoặc CB201201", password: false, icon: IconId.Badge);
        private readonly FieldBox _password = new(
            "Mật khẩu CSDL Nghiên cứu", "", password: true, icon: IconId.Lock);
        private readonly CheckLine _remember = new() { Text = "Ghi nhớ phiên làm việc trên máy này (24 giờ)" };
        private readonly FlatButton _loginBtn = new()
        {
            Text = "ĐĂNG NHẬP HỆ THỐNG", TextFont = SmallBd, Fill = Primary, TextColor = Color.White,
            RightBadge = "Enter ↵"
        };

        // ----- Controls tab Đăng ký (FR-USER-01) -----
        private readonly OptionCard _lecturer = new() { Text = "Giảng viên / Nghiên cứu viên", Subtitle = "Cán bộ cơ hữu, thỉnh giảng, kiêm nhiệm EPU" };
        private readonly OptionCard _student = new() { Text = "Sinh viên / Học viên SĐH", Subtitle = "Học viên cao học, NCS, nhóm NCKH SV" };
        private readonly LockedUnit _level1 = new();
        private readonly LabeledCombo _khoa = new("Cấp 2: Khoa / Viện / Trung tâm");
        private readonly LabeledCombo _boMon = new("Cấp 3: Bộ môn / Nhóm");
        private readonly FieldBox _fullName = new("Họ và tên đầy đủ", "Nguyễn Văn Nam", icon: IconId.Person);
        private readonly FieldBox _regEmail = new("Email Học thuật EPU (@epu.edu.vn)", "namnv@epu.edu.vn", icon: IconId.Badge);
        private readonly FieldBox _regPassword = new("Mật khẩu CSDL Nghiên cứu", "", "Tối thiểu 8 ký tự, có chữ cái và chữ số",
            password: true, icon: IconId.Lock);
        private readonly FieldBox _orcid = new("Mã ORCID iD / WoS ResearcherID", "0000-0002-1825-0097",
            icon: IconId.Award, required: false);
        private readonly FlatButton _regBtn = new()
        {
            Text = "GỬI YÊU CẦU ĐĂNG KÝ HỒ SƠ HỌC THUẬT", TextFont = SmallBd,
            Fill = Primary, TextColor = Color.White
        };

        private bool _busy;
        private string? _bannerError;
        private IReadOnlyList<Domain.Entities.Department>? _deptCache;

        public AuthCard(IAuthGateway gateway)
        {
            _gateway = gateway;
            BackColor = Color.White;

            _loginBtn.Clicked += async (_, __) => await DoLoginAsync();
            _regBtn.Clicked += async (_, __) => await DoRegisterAsync();
            _lecturer.SelectedChanged += (_, __) => { if (_lecturer.Selected) _student.Selected = false; };
            _student.SelectedChanged += (_, __) => { if (_student.Selected) _lecturer.Selected = false; };
            _lecturer.Selected = true;
            _khoa.SelectedIndexChanged += (_, __) => FillBoMon();

            Controls.AddRange(new Control[]
            {
                _email, _password, _remember, _loginBtn,
                _lecturer, _student, _level1, _khoa, _boMon,
                _fullName, _regEmail, _regPassword, _orcid, _regBtn
            });
        }

        private Rectangle CardRect => new(0, 0, Width - 1, Height - 1);
        private Rectangle TabRect(int i) => new(28 + i * ((Width - 56) / 2), 108, (Width - 56) / 2, 40);
        private Rectangle CloseRect => new(Width - 46, 14, 28, 28);
        private Rectangle ForgotRect => new(Width - 28 - 110, BodyTop + 272, 110, 22);
        private int BodyW => Width - 56;

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            int w = BodyW;

            // ----- Đăng nhập -----
            _email.SetBounds(28, BodyTop + 84, w, 88);
            _password.SetBounds(28, BodyTop + 176, w, 88);
            _remember.SetBounds(28, BodyTop + 272, w - 120, 22);
            _loginBtn.SetBounds(28, BodyTop + 302, w, 44);

            // ----- Đăng ký -----
            _lecturer.SetBounds(28, BodyTop + 18, (w - 10) / 2, 58);
            _student.SetBounds(28 + (w - 10) / 2 + 10, BodyTop + 18, (w - 10) / 2, 58);
            _level1.SetBounds(28, BodyTop + 104, w, 50);
            _khoa.SetBounds(28, BodyTop + 156, w, 56);
            _boMon.SetBounds(28, BodyTop + 214, w, 56);
            _fullName.SetBounds(28, BodyTop + 276, w, 66);
            _regEmail.SetBounds(28, BodyTop + 348, w, 66);
            _regPassword.SetBounds(28, BodyTop + 420, w, 88);
            _orcid.SetBounds(28, BodyTop + 514, w, 66);
            _regBtn.SetBounds(28, BodyTop + 660, w, 44);
        }

        /// <summary>Đổ danh sách khoa/bộ môn từ CSDL (hoặc demo) vào dropdown.</summary>
        public async Task LoadDepartmentsAsync()
        {
            try
            {
                var depts = await _gateway.GetDepartmentsAsync();
                _deptCache = depts;
                _khoa.Fill(depts.Where(d => d.Level == 1).Select(d => d.DepartmentName).Distinct());
                FillBoMon();
            }
            catch (DataAccessException ex)
            {
                _bannerError = "Không tải được danh sách đơn vị: " + ex.Message;
                Invalidate();
            }
        }

        private void FillBoMon()
        {
            if (_deptCache is null) return;
            var khoa = _deptCache.FirstOrDefault(d => d.DepartmentName == _khoa.SelectedText);
            var children = khoa is null
                ? Enumerable.Empty<string>()
                : _deptCache.Where(d => d.ParentId == khoa.DepartmentId).Select(d => d.DepartmentName);
            _boMon.Fill(children);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Y is > 108 and < 148) // hàng tab
            {
                _tab = TabRect(1).Contains(e.Location) ? 1 : 0;
                _bannerError = null;
                Invalidate();
            }
            else if (CloseRect.Contains(e.Location))
            {
                FindForm()?.Close();
            }
            else if (_tab == 0 && ForgotRect.Contains(e.Location))
            {
                MessageBox.Show(this,
                    "Vui lòng liên hệ Phòng Quản lý Khoa học & Hợp tác quốc tế:\nHotline (024) 2218.5607 — qlkh@epu.edu.vn",
                    "Quên mật khẩu", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool hand = TabRect(0).Contains(e.Location) || TabRect(1).Contains(e.Location)
                     || CloseRect.Contains(e.Location)
                     || (_tab == 0 && ForgotRect.Contains(e.Location));
            Cursor = hand ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.White);
            Gfx.DrawRR(g, CardRect, 14, Border);

            // ----- Header: caption + SSO badge + X -----
            Gfx.String(g, "CỔNG XÁC THỰC TẬP TRUNG", MicroBold, TextMuted, new Rectangle(28, 16, 240, 16), StringAlignment.Near);
            var sso = new Rectangle(Width - 232, 12, 172, 24);
            Gfx.FillRR(g, sso, 12, _gateway.IsDbConnected ? SuccessTint : WarningTint);
            using (var b = new SolidBrush(_gateway.IsDbConnected ? Success : Warning))
                g.FillEllipse(b, sso.X + 10, sso.Y + 8, 8, 8);
            Gfx.String(g, _gateway.IsDbConnected ? "SSO Đang Hoạt Động" : "Chế độ DEMO",
                MicroBold, _gateway.IsDbConnected ? Success : FromHex("#773200"),
                new Rectangle(sso.X + 24, sso.Y, sso.Width - 26, sso.Height), StringAlignment.Center);

            // X đóng
            var cx = CloseRect;
            using (var p = new Pen(TextMuted, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawLine(p, cx.X + 8, cx.Y + 8, cx.Right - 8, cx.Bottom - 8);
                g.DrawLine(p, cx.Right - 8, cx.Y + 8, cx.X + 8, cx.Bottom - 8);
            }

            // ----- Tiêu đề + mô tả -----
            Gfx.String(g, "HỆ THỐNG TRA CỨU & ĐÁNH GIÁ NCKH EPU",
                new Font("Segoe UI", 17.5f, FontStyle.Bold, GraphicsUnit.Pixel),
                Primary, new Rectangle(28, 38, Width - 90, 26), StringAlignment.Near);
            using (var b = new SolidBrush(TextMuted))
            using (var fmt = new StringFormat { Trimming = StringTrimming.EllipsisCharacter })
                g.DrawString("Cổng xác thực định danh tập trung (Single Sign-On SSO) dành cho Cán bộ, Giảng viên & Sinh viên Đại học Điện Lực.",
                    Caption, b, new RectangleF(28, 66, Width - 56, 36), fmt);

            // ----- Tabs -----
            for (int i = 0; i < 2; i++)
            {
                var r = TabRect(i);
                bool active = _tab == i;
                Gfx.FillRR(g, new Rectangle(r.X, r.Y, r.Width - 4, r.Height - 3), 8, active ? InfoTint : Surface);
                var icon = i == 0 ? IconId.Person : IconId.Plus;
                string label = i == 0 ? "ĐĂNG NHẬP" : "ĐĂNG KÝ TÀI KHOẢN MỚI";
                int tw = (int)Gfx.Measure(g, label, SmallBd).Width + 26;
                int sx = r.X + Math.Max(0, (r.Width - 4 - tw) / 2);
                Icons.Draw(g, icon, sx, r.Y + 12, 15, active ? Primary : TextMuted);
                Gfx.String(g, label, SmallBd, active ? Primary : TextMuted,
                    new Rectangle(sx + 21, r.Y, r.Width - 4 - (sx - r.X) - 16, r.Height - 3), StringAlignment.Near);
                using (var p = new Pen(active ? Primary : Border, active ? 2.4f : 1f))
                    g.DrawLine(p, r.X, r.Bottom - 2, r.Right - 4, r.Bottom - 2);
            }

            if (_tab == 0) PaintLoginExtras(g);
            else PaintRegisterExtras(g);

            // ----- Banner lỗi chung (đáy card) -----
            if (_bannerError is not null)
            {
                var br = new Rectangle(28, Height - 34, Width - 56, 26);
                Gfx.FillRR(g, br, 6, ErrorCont);
                Gfx.String(g, _bannerError, MicroBold, OnErrorCont, br, StringAlignment.Center);
            }
        }

        private void PaintLoginExtras(Graphics g)
        {
            // Banner SSO (EPU-SSO + OAUTH 2.0)
            var sb = new Rectangle(28, BodyTop, BodyW, 56);
            Gfx.FillRR(g, sb, 8, InfoTint);
            Gfx.DrawRR(g, sb, 8, Blend(InfoTint, Info, 0.35f));
            Icons.Draw(g, IconId.Shield, sb.X + 12, sb.Y + 18, 18, Info);
            Gfx.String(g, "Đăng nhập một lần qua EPU-SSO", SmallBd, Primary,
                new Rectangle(sb.X + 40, sb.Y + 9, sb.Width - 170, 18), StringAlignment.Near);
            Gfx.String(g, "Sử dụng tài khoản Cổng Đào tạo, Cán bộ & Email Office 365 EPU", Micro, TextSecond,
                new Rectangle(sb.X + 40, sb.Y + 29, sb.Width - 170, 15), StringAlignment.Near);
            var oauth = new Rectangle(sb.Right - 118, sb.Y + 14, 104, 28);
            Gfx.FillRR(g, oauth, 6, Primary);
            Gfx.String(g, "OAUTH 2.0  ›", MicroBold, Color.White, oauth, StringAlignment.Center);

            Divider(g, BodyTop + 66, "HOẶC ĐĂNG NHẬP BẰNG TÀI KHOẢN CSDL NGHIÊN CỨU");

            Gfx.String(g, "Quên mật khẩu?", SmallBd, Info, ForgotRect, StringAlignment.Near);

            // Ghi chú bảo mật (FR-USER-02: khoá 5 lần/15 phút)
            var note = new InfoNote("Cơ chế an toàn thông tin EPU",
                "Hệ thống tự động khóa tài khoản tạm thời 15 phút nếu nhập sai mật khẩu quá 5 lần liên tiếp. Mọi truy cập đều được ghi nhật ký bảo mật chuẩn ISO/IEC 27001.",
                IconId.Shield, Warning, WarningTint)
            { Size = new Size(BodyW, 88) };
            PaintVirtual(g, note, 28, BodyTop + 356);

            Gfx.String(g, _gateway.ConnectionLabel, Micro, _gateway.IsDbConnected ? Success : FromHex("#773200"),
                new Rectangle(28, BodyTop + 456, Width - 56, 16), StringAlignment.Near);
        }

        private void PaintRegisterExtras(Graphics g)
        {
            Gfx.String(g, "Nhóm đối tượng đăng ký định danh", SmallBd, TextBody,
                new Rectangle(28, BodyTop, BodyW, 16), StringAlignment.Near);
            Gfx.String(g, "Xác nhận Đơn vị Công tác & Học thuật (Liên kết 3 Cấp)", SmallBd, TextBody,
                new Rectangle(28, BodyTop + 86, BodyW, 16), StringAlignment.Near);

            var note = new InfoNote("Quy trình thẩm định hồ sơ 2 bước",
                "Hệ thống gửi thư xác nhận tới email @epu.edu.vn; Trợ lý NCKH Khoa & Phòng QLKH phê duyệt cấp quyền trong 24 giờ làm việc.",
                IconId.FactCheck, Info, InfoTint)
            { Size = new Size(BodyW, 60) };
            PaintVirtual(g, note, 28, BodyTop + 590);
        }

        /// <summary>Vẽ control "ảo" (không thêm vào Controls) tại vị trí cho trước.</summary>
        private void PaintVirtual(Graphics g, Control c, int x, int y)
        {
            if (c is not InfoNote note) return;
            var state = g.Save();
            g.TranslateTransform(x, y);
            note.PaintSelf(g);
            g.Restore(state);
        }

        private void Divider(Graphics g, int y, string text)
        {
            int tw = (int)Gfx.Measure(g, text, MicroBold).Width;
            int cx = Width / 2;
            using (var p = new Pen(Border))
            {
                g.DrawLine(p, 28, y + 8, cx - tw / 2 - 12, y + 8);
                g.DrawLine(p, cx + tw / 2 + 12, y + 8, Width - 28, y + 8);
            }
            Gfx.String(g, text, MicroBold, TextMuted, new Rectangle(0, y, Width, 16), StringAlignment.Center);
        }

        // ================= Nghiệp vụ =================

        private async Task DoLoginAsync()
        {
            if (_busy) return;
            ClearErrors();
            if (_email.TextValue == "") { _email.SetError("Vui lòng nhập email trường hoặc mã số."); return; }
            if (_password.TextValue == "") { _password.SetError("Vui lòng nhập mật khẩu."); return; }

            SetBusy(_loginBtn, "ĐANG ĐĂNG NHẬP...");
            try
            {
                var result = await _gateway.LoginAsync(_email.TextValue, _password.TextValue);
                AppSession.CurrentUser = result.User;
                OnLoginSuccess();
            }
            catch (AccountLockedException ex) { _password.SetError(ex.Message); }
            catch (InvalidCredentialsException ex) { _password.SetError(ex.Message); }
            catch (ValidationException ex) { _email.SetError(ex.Message); }
            catch (DataAccessException ex) { ShowBanner("Lỗi CSDL: " + ex.Message); }
            catch (Exception ex) { ShowBanner("Lỗi không xác định: " + ex.Message); }
            finally { SetBusy(_loginBtn, "ĐĂNG NHẬP HỆ THỐNG"); }
        }

        private async Task DoRegisterAsync()
        {
            if (_busy) return;
            ClearErrors();

            if (_fullName.TextValue == "") { _fullName.SetError("Vui lòng nhập họ và tên đầy đủ."); return; }
            if (!BasicValidators.IsValidEmail(_regEmail.TextValue))
            { _regEmail.SetError("Email không hợp lệ (ví dụ: namnv@epu.edu.vn)."); return; }
            if (!BasicValidators.IsValidPassword(_regPassword.TextValue))
            { _regPassword.SetError("Mật khẩu tối thiểu 8 ký tự, có chữ cái và chữ số."); return; }
            if (_khoa.SelectedText is null)
            { ShowBanner("Vui lòng chọn Cấp 2: Khoa / Viện / Trung tâm."); return; }

            var role = _student.Selected ? UserRole.Student : UserRole.Lecturer;
            var request = new UserRegisterRequest(
                FullName: _fullName.TextValue,
                Email: _regEmail.TextValue,
                Password: _regPassword.TextValue,
                Role: role,
                DepartmentId: ResolveDepartmentId(_khoa.SelectedText!, _boMon.SelectedText),
                EmployeeId: null,
                AcademicTitle: role == UserRole.Lecturer ? "Giảng viên" : null,
                ResearchFields: null,
                OrcidId: _orcid.TextValue == "" ? null : _orcid.TextValue);

            SetBusy(_regBtn, "ĐANG GỬI YÊU CẦU...");
            try
            {
                await _gateway.RegisterAsync(request);
                var activateNote = _gateway.IsDbConnected
                    ? "Tài khoản đang ở trạng thái CHỜ XÁC NHẬN — Quản trị viên kích hoạt sau khi thẩm định hồ sơ (FR-USER-01)."
                    : "(Chế độ demo: tài khoản đã kích hoạt sẵn — bạn có thể đăng nhập ngay.)";
                MessageBox.Show(this,
                    $"Đã gửi yêu cầu đăng ký hồ sơ học thuật cho {_regEmail.TextValue}.\n\n{activateNote}",
                    "Đăng ký thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);

                // Về tab đăng nhập để tiện đăng nhập ngay sau khi được kích hoạt
                _password.Reset();
                _tab = 0;
                _bannerError = null;
                Invalidate();
            }
            catch (DuplicateUserException ex) { _regEmail.SetError(ex.Message); }
            catch (ValidationException ex) { ShowBanner(ex.Message); }
            catch (DataAccessException ex) { ShowBanner("Lỗi CSDL: " + ex.Message); }
            catch (Exception ex) { ShowBanner("Lỗi không xác định: " + ex.Message); }
            finally { SetBusy(_regBtn, "GỬI YÊU CẦU ĐĂNG KÝ HỒ SƠ HỌC THUẬT"); }
        }

        private Guid? ResolveDepartmentId(string khoaName, string? boMonName)
        {
            if (_deptCache is null) return null;
            if (!string.IsNullOrEmpty(boMonName))
            {
                var bm = _deptCache.FirstOrDefault(d => d.DepartmentName == boMonName);
                if (bm is not null) return bm.DepartmentId;
            }
            return _deptCache.FirstOrDefault(d => d.DepartmentName == khoaName)?.DepartmentId;
        }

        private void ClearErrors()
        {
            _email.ClearError(); _password.ClearError();
            _fullName.ClearError(); _regEmail.ClearError(); _regPassword.ClearError(); _orcid.ClearError();
            _bannerError = null;
            Invalidate();
        }

        private void ShowBanner(string message)
        {
            _bannerError = message;
            Invalidate();
        }

        /// <summary>Đổi nhãn nút khi đang xử lý + chặn click (busy guard).</summary>
        private void SetBusy(FlatButton btn, string busyText)
        {
            _busy = !_busy; // gọi lần 1: busy=true; lần 2 (finally): busy=false
            btn.Text = _busy ? busyText : btn.Text;
        }

        private void OnLoginSuccess()
        {
            var form = FindForm();
            if (form is null) return;
            var home = new HomeForm();
            form.Hide();
            home.Show();
            home.FormClosed += (_, __) => form.Close();
        }
    }

    // ================= Footer trạng thái =================
    private class StatusBarLine : EpuPanel
    {
        public StatusBarLine()
        {
            Dock = DockStyle.Bottom;
            Height = StatusH;
            BackColor = PrimaryDeep;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(PrimaryDeep);
            Gfx.String(g, "EPU Identity Core v2.4  •  " + (AppSession.Gateway?.ConnectionLabel ?? "...") +
                "  •  v1.0.0-PROD  •  Hotline QLKH: (024) 2218.5607  •  qlkh@epu.edu.vn",
                Micro, WithAlpha(Color.White, 190), new Rectangle(14, 0, Width - 340, StatusH), StringAlignment.Near);
            Gfx.String(g, "Tab chuyển ô  •  Enter đăng nhập  •  Esc đóng", Micro, WithAlpha(Color.White, 140),
                new Rectangle(Width - 340, 0, 326, StatusH), StringAlignment.Far);
        }
    }
}

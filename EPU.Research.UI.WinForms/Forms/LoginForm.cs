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
/// Cổng đăng nhập EPU Research Hub — WinForms tinh gọn, chuyên nghiệp.
/// Sửa triệt để lỗi đè chữ: dùng 2 Panel độc lập (pnlLogin và pnlRegister).
/// </summary>
public class LoginForm : Form
{
    private readonly IAuthGateway _gateway;
    private readonly BrandPanel _brand;
    private readonly AuthCard _card;

    public LoginForm(IAuthGateway gateway)
    {
        _gateway = gateway;
        AppSession.Gateway = gateway;

        Text = "Đại học Điện Lực — Cổng đăng nhập EPU Research Hub";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(920, 620);
        MinimumSize = new Size(880, 580);
        BackColor = Surface;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        KeyPreview = true;
        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) Close(); };

        _brand = new BrandPanel();
        _card = new AuthCard(gateway);

        Controls.Add(_card);
        Controls.Add(_brand);

        Resize += (_, __) => Reflow();
        Load += (_, __) => { Reflow(); _ = _card.LoadDepartmentsAsync(); };
    }

    private void Reflow()
    {
        int brandW = 340;
        _brand.SetBounds(0, 0, brandW, ClientSize.Height);
        _card.SetBounds(brandW, 0, ClientSize.Width - brandW, ClientSize.Height);
    }

    // ================= Panel trái: Logo chính thức EPU & Nhận diện thương hiệu =================
    private class BrandPanel : EpuPanel
    {
        private static Image? _epuLogo;

        static BrandPanel()
        {
            var logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "epu_logo.png");
            if (File.Exists(logoPath))
            {
                try { _epuLogo = Image.FromFile(logoPath); } catch { }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (var brush = new SolidBrush(PrimaryCont)) // #1A365D
                g.FillRectangle(brush, ClientRectangle);

            // 1. Logo trường EPU
            int logoBoxSize = 110;
            int logoBoxX = (Width - logoBoxSize) / 2;
            int logoBoxY = 48;
            var logoRect = new Rectangle(logoBoxX, logoBoxY, logoBoxSize, logoBoxSize);
            Gfx.FillRR(g, logoRect, 14, Color.White);

            if (_epuLogo is not null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(_epuLogo, new Rectangle(logoRect.X + 8, logoRect.Y + 8, logoBoxSize - 16, logoBoxSize - 16));
            }
            else
            {
                Icons.Draw(g, IconId.Bolt, logoRect.X + 35, logoRect.Y + 30, 40, PrimaryCont);
            }

            // 2. Chữ thương hiệu
            int ty = logoBoxY + logoBoxSize + 22;
            Gfx.String(g, "TRƯỜNG ĐẠI HỌC ĐIỆN LỰC", SmallBd, FromHex("#A5BBE3"),
                new Rectangle(16, ty, Width - 32, 20), StringAlignment.Center);

            Gfx.String(g, "EPU RESEARCH HUB", Title, Color.White,
                new Rectangle(16, ty + 22, Width - 32, 26), StringAlignment.Center);

            using (var b = new SolidBrush(FromHex("#CBD5E0")))
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near })
            {
                g.DrawString("Hệ thống Quản lý & Đánh giá Năng lực Nghiên cứu Khoa học",
                    Small, b, new RectangleF(24, ty + 56, Width - 48, 38), fmt);
            }

            // 3. Hai thẻ điểm nhấn
            int by = ty + 110;
            int badgeW = Width - 48;
            DrawFeaturePill(g, 24, by, badgeW, 38, IconId.Shield, "Đăng nhập một lần (EPU-SSO)");
            DrawFeaturePill(g, 24, by + 48, badgeW, 38, IconId.Badge, "Đồng bộ CSDL Khoa học Quốc tế");

            // 4. Bản quyền
            Gfx.String(g, "© 2024 Trường Đại học Điện Lực", Micro, FromHex("#718096"),
                new Rectangle(16, Height - 32, Width - 32, 20), StringAlignment.Center);
        }

        private void DrawFeaturePill(Graphics g, int x, int y, int w, int h, IconId icon, string text)
        {
            var r = new Rectangle(x, y, w, h);
            Gfx.FillRR(g, r, 8, FromHex("#203E6B"));
            Icons.Draw(g, icon, x + 12, y + 10, 18, FromHex("#86A0CD"));
            Gfx.String(g, text, SmallBd, Color.White,
                new Rectangle(x + 38, y, w - 46, h), line: StringAlignment.Center);
        }
    }

    // ================= Card bên phải: Quản lý 2 Tab bằng 2 Panel riêng biệt =================
    private class AuthCard : EpuPanel
    {
        private readonly IAuthGateway _gateway;
        private int _tab = 0; // 0 = Đăng nhập, 1 = Đăng ký

        // Hai Panel vùng chứa hoàn toàn tách biệt, ngăn chặn tuyệt đối lỗi đè lấn
        private readonly Panel _pnlLogin = new() { BackColor = Color.White };
        private readonly Panel _pnlRegister = new() { BackColor = Color.White, AutoScroll = true };

        // Controls Tab Đăng nhập
        private readonly FieldBox _email = new("Email hoặc Mã số cán bộ", "namnv@epu.edu.vn", "", password: false, icon: IconId.Badge);
        private readonly FieldBox _password = new("Mật khẩu", "", "", password: true, icon: IconId.Lock);
        private readonly CheckLine _remember = new() { Text = "Ghi nhớ phiên làm việc trên máy này" };
        private readonly FlatButton _loginBtn = new() { Text = "ĐĂNG NHẬP", TextFont = SmallBd, Fill = PrimaryCont, TextColor = Color.White };

        // Controls Tab Đăng ký
        private readonly OptionCard _lecturer = new() { Text = "Giảng viên / Nghiên cứu viên", Subtitle = "Cán bộ cơ hữu, thỉnh giảng" };
        private readonly OptionCard _student = new() { Text = "Sinh viên / Học viên SĐH", Subtitle = "Học viên cao học, nhóm SV" };
        private readonly LabeledCombo _khoa = new("Khoa / Viện / Trung tâm");
        private readonly LabeledCombo _boMon = new("Bộ môn / Nhóm nghiên cứu");
        private readonly FieldBox _fullName = new("Họ và tên đầy đủ", "Nguyễn Văn Nam", icon: IconId.Person);
        private readonly FieldBox _regEmail = new("Email học thuật (@epu.edu.vn)", "namnv@epu.edu.vn", icon: IconId.Badge);
        private readonly FieldBox _regPassword = new("Mật khẩu tạo mới", "", "Tối thiểu 8 ký tự", password: true, icon: IconId.Lock);
        private readonly FlatButton _regBtn = new() { Text = "GỬI YÊU CẦU ĐĂNG KÝ", TextFont = SmallBd, Fill = PrimaryCont, TextColor = Color.White };

        private bool _busy;
        private string? _bannerError;
        private IReadOnlyList<Domain.Entities.Department>? _deptCache;

        public AuthCard(IAuthGateway gateway)
        {
            _gateway = gateway;
            BackColor = Color.White;

            // 1. Thêm controls vào Panel Đăng nhập
            _pnlLogin.Controls.Add(_email);
            _pnlLogin.Controls.Add(_password);
            _pnlLogin.Controls.Add(_remember);
            _pnlLogin.Controls.Add(_loginBtn);

            // 2. Thêm controls vào Panel Đăng ký
            _pnlRegister.Controls.Add(_lecturer);
            _pnlRegister.Controls.Add(_student);
            _pnlRegister.Controls.Add(_khoa);
            _pnlRegister.Controls.Add(_boMon);
            _pnlRegister.Controls.Add(_fullName);
            _pnlRegister.Controls.Add(_regEmail);
            _pnlRegister.Controls.Add(_regPassword);
            _pnlRegister.Controls.Add(_regBtn);

            // 3. Thêm 2 panel vào Card
            Controls.Add(_pnlLogin);
            Controls.Add(_pnlRegister);

            _loginBtn.Clicked += async (_, __) => await DoLoginAsync();
            _regBtn.Clicked += async (_, __) => await DoRegisterAsync();
            _lecturer.SelectedChanged += (_, __) => { if (_lecturer.Selected) _student.Selected = false; };
            _student.SelectedChanged += (_, __) => { if (_student.Selected) _lecturer.Selected = false; };
            _lecturer.Selected = true;
            _khoa.SelectedIndexChanged += (_, __) => FillBoMon();

            LoadRememberedCredentials();

            SwitchTab(0);
        }

        private Rectangle TabRect(int i) => new(32 + i * ((Width - 64) / 2), 85, (Width - 64) / 2, 38);
        private Rectangle SsoBtnRect => new(0, 0, _pnlLogin.Width, 46);
        private Rectangle ForgotRect => new(_pnlLogin.Width - 110, 222, 110, 22);

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);

            int contentY = 135;
            int contentW = Width - 64;
            // Dành 65px lề đáy để banner lỗi (Height - 58) và dòng trạng thái CSDL (Height - 26) không bị che khuất
            int contentH = Height - contentY - 65;

            _pnlLogin.SetBounds(32, contentY, contentW, contentH);
            _pnlRegister.SetBounds(32, contentY, contentW, contentH);

            // Bố cục trong Panel Đăng nhập
            // Vị trí 0..46 dành cho SsoBtn vẽ trên Paint
            _email.SetBounds(0, 76, contentW, 68);
            _password.SetBounds(0, 148, contentW, 68);
            _remember.SetBounds(0, 222, contentW - 120, 22);
            _loginBtn.SetBounds(0, 252, contentW, 40);

            // Bố cục trong Panel Đăng ký
            int halfW = (contentW - 12) / 2;
            _lecturer.SetBounds(0, 4, halfW, 54);
            _student.SetBounds(halfW + 12, 4, halfW, 54);
            _khoa.SetBounds(0, 66, halfW, 56);
            _boMon.SetBounds(halfW + 12, 66, halfW, 56);
            _fullName.SetBounds(0, 128, contentW, 66);
            _regEmail.SetBounds(0, 198, halfW, 66);
            _regPassword.SetBounds(halfW + 12, 198, halfW, 66);
            _regBtn.SetBounds(0, 272, contentW, 40);
        }

        private void SwitchTab(int tabIndex)
        {
            _tab = tabIndex;
            _bannerError = null;

            // Ẩn hiện hoàn toàn 2 panel vùng chứa, không bao giờ bị đè lấn
            _pnlLogin.Visible = (_tab == 0);
            _pnlRegister.Visible = (_tab == 1);

            if (_tab == 0) _pnlLogin.BringToFront();
            else _pnlRegister.BringToFront();

            Invalidate();
        }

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
                _bannerError = "Lỗi CSDL nạp danh mục đơn vị: " + ex.Message;
                Invalidate();
            }
            catch (Exception ex)
            {
                _bannerError = "Lỗi nạp đơn vị: " + ex.Message;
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
            if (e.Y is >= 85 and <= 123)
            {
                int clickedTab = TabRect(1).Contains(e.Location) ? 1 : 0;
                if (clickedTab != _tab)
                {
                    SwitchTab(clickedTab);
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool hand = TabRect(0).Contains(e.Location) || TabRect(1).Contains(e.Location);
            Cursor = hand ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.White);

            // Đường chỉ đỏ phía trên cùng
            using (var redBrush = new SolidBrush(Secondary))
                g.FillRectangle(redBrush, 0, 0, Width, 3);

            // Tiêu đề & phụ đề
            Gfx.String(g, "ĐĂNG NHẬP HỆ THỐNG", H2, PrimaryCont, new Rectangle(32, 22, Width - 64, 28), StringAlignment.Near);
            Gfx.String(g, "Cổng xác thực định danh dành cho Cán bộ & Nghiên cứu sinh EPU",
                Small, TextSecond, new Rectangle(32, 52, Width - 64, 20), StringAlignment.Near);

            // Tab bar
            for (int i = 0; i < 2; i++)
            {
                var r = TabRect(i);
                bool active = _tab == i;
                Gfx.FillRR(g, r, 6, active ? InfoTint : Surface);
                string title = i == 0 ? "ĐĂNG NHẬP" : "ĐĂNG KÝ TÀI KHOẢN";
                Gfx.String(g, title, SmallBd, active ? PrimaryCont : TextMuted, r, StringAlignment.Center);
                if (active)
                {
                    using var p = new Pen(PrimaryCont, 2.5f);
                    g.DrawLine(p, r.X + 8, r.Bottom - 1, r.Right - 8, r.Bottom - 1);
                }
            }

            // Ghi chú trạng thái CSDL / Demo
            var statusText = _gateway.IsDbConnected ? "CSDL: Đã kết nối SQL Server" : "Chế độ: Demo cục bộ";
            Gfx.String(g, statusText, Micro, _gateway.IsDbConnected ? Success : Warning,
                new Rectangle(32, Height - 26, Width - 64, 18), StringAlignment.Near);

            // Banner lỗi nếu có
            if (_bannerError is not null)
            {
                var br = new Rectangle(32, Height - 58, Width - 64, 26);
                Gfx.FillRR(g, br, 6, ErrorCont);
                Gfx.String(g, _bannerError, SmallBd, OnErrorCont, br, StringAlignment.Center);
            }
        }

        // Vẽ bổ sung cho Panel Đăng nhập (Nút SSO + Divider + Quên mật khẩu)
        private void OnPaintLoginPanel(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Nút EPU-SSO
            var sb = SsoBtnRect;
            Gfx.FillRR(g, sb, 8, InfoTint);
            Gfx.DrawRR(g, sb, 8, Blend(InfoTint, PrimaryCont, 0.25f));
            Icons.Draw(g, IconId.Shield, sb.X + 14, sb.Y + 14, 18, PrimaryCont);
            Gfx.String(g, "Đăng nhập một lần qua EPU-SSO", SmallBd, PrimaryCont,
                new Rectangle(sb.X + 40, sb.Y + 6, sb.Width - 60, 18), StringAlignment.Near);
            Gfx.String(g, "Sử dụng tài khoản Email trường (@epu.edu.vn)", Micro, TextSecond,
                new Rectangle(sb.X + 40, sb.Y + 24, sb.Width - 60, 16), StringAlignment.Near);

            // Đường kẻ phân cách
            int divY = 56;
            using (var pen = new Pen(Border))
            {
                g.DrawLine(pen, 0, divY + 8, _pnlLogin.Width / 2 - 70, divY + 8);
                g.DrawLine(pen, _pnlLogin.Width / 2 + 70, divY + 8, _pnlLogin.Width, divY + 8);
            }
            Gfx.String(g, "HOẶC DÙNG MẬT KHẨU", MicroBold, TextMuted,
                new Rectangle(0, divY, _pnlLogin.Width, 16), StringAlignment.Center);

            // Link Quên mật khẩu
            Gfx.String(g, "Quên mật khẩu?", SmallBd, PrimaryCont, ForgotRect, StringAlignment.Far);
        }

        protected override void OnCreateControl()
        {
            base.OnCreateControl();
            _pnlLogin.Paint += OnPaintLoginPanel;
            _pnlLogin.MouseClick += (s, e) =>
            {
                if (SsoBtnRect.Contains(e.Location))
                {
                    _email.Reset();
                    _password.Reset();
                    _ = DoLoginAsync(isSso: true);
                }
                else if (ForgotRect.Contains(e.Location))
                {
                    MessageBox.Show(this,
                        "Vui lòng liên hệ Phòng Quản lý Khoa học:\nHotline: (024) 2218.5607\nEmail: qlkh@epu.edu.vn",
                        "Hỗ trợ tài khoản", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };
            _pnlLogin.MouseMove += (s, e) =>
            {
                bool hand = SsoBtnRect.Contains(e.Location) || ForgotRect.Contains(e.Location);
                _pnlLogin.Cursor = hand ? Cursors.Hand : Cursors.Default;
            };
        }

        private async Task DoLoginAsync(bool isSso = false)
        {
            if (_busy) return;
            ClearErrors();

            // Luồng SSO mô phỏng (FR-USER-02): định danh được IdP trường "trả về" sau redirect.
            // Khi tích hợp IdP thật (OAuth2/OIDC), thay 2 biến môi trường dưới bằng code flow
            // EPU_SSO_AUTHORITY → authorize → token → userinfo; giữ nguyên phần còn lại.
            string email = isSso
                ? (Environment.GetEnvironmentVariable("EPU_SSO_EMAIL") ?? "namnv@epu.edu.vn")
                : _email.TextValue;
            string pass = isSso
                ? (Environment.GetEnvironmentVariable("EPU_SSO_PASSWORD") ?? "Epu@2024")
                : _password.TextValue;

            if (!isSso)
            {
                if (string.IsNullOrWhiteSpace(email)) { _email.SetError("Vui lòng nhập Email hoặc Mã số."); return; }
                if (string.IsNullOrWhiteSpace(pass)) { _password.SetError("Vui lòng nhập Mật khẩu."); return; }
            }

            SetBusy(_loginBtn, "ĐANG ĐĂNG NHẬP...", true);
            try
            {
                var result = await _gateway.LoginAsync(email, pass);
                AppSession.CurrentUser = result.User;
                OnLoginSuccess();
            }
            catch (AccountLockedException ex)
            {
                // FR-USER-02: Tài khoản bị khóa tạm thời 15 phút do nhập sai 5 lần
                ShowBanner(ex.Message);
                _password.SetError("Tài khoản đang bị tạm khóa.");
            }
            catch (InvalidCredentialsException ex)
            {
                // Thông tin đăng nhập sai (email hoặc mật khẩu)
                _password.SetError(ex.Message);
            }
            catch (ValidationException ex)
            {
                // Dữ liệu không hợp lệ từ tầng Application Validator
                _email.SetError(ex.Message);
            }
            catch (DataAccessException ex)
            {
                // Lỗi kết nối CSDL SQL Server hoặc DAL query (Câu 40 SRS) -> Hiển thị trên Banner
                ShowBanner("Lỗi kết nối cơ sở dữ liệu: " + ex.Message);
            }
            catch (Exception ex)
            {
                // Lỗi hệ thống không mong đợi khác
                ShowBanner("Lỗi không xác định: " + ex.Message);
            }
            finally
            {
                SetBusy(_loginBtn, "ĐĂNG NHẬP", false);
            }
        }

        private async Task DoRegisterAsync()
        {
            if (_busy) return;
            ClearErrors();

            if (string.IsNullOrWhiteSpace(_fullName.TextValue)) { _fullName.SetError("Vui lòng nhập họ tên."); return; }
            if (!BasicValidators.IsValidEmail(_regEmail.TextValue)) { _regEmail.SetError("Email không hợp lệ."); return; }
            if (!BasicValidators.IsValidPassword(_regPassword.TextValue)) { _regPassword.SetError("Mật khẩu tối thiểu 8 ký tự."); return; }
            if (_khoa.SelectedText is null) { ShowBanner("Vui lòng chọn Khoa / Viện."); return; }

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
                OrcidId: null);

            SetBusy(_regBtn, "ĐANG GỬI...", true);
            try
            {
                await _gateway.RegisterAsync(request);
                MessageBox.Show(this,
                    $"Đã gửi yêu cầu đăng ký cho tài khoản: {_regEmail.TextValue}\n(Chế độ demo: tài khoản đã kích hoạt sẵn để bạn đăng nhập ngay).",
                    "Đăng ký thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);

                SwitchTab(0);
            }
            catch (DuplicateUserException ex)
            {
                // FR-USER-01: Email đã tồn tại trong hệ thống
                _regEmail.SetError(ex.Message);
            }
            catch (ValidationException ex)
            {
                ShowBanner(ex.Message);
            }
            catch (DataAccessException ex)
            {
                ShowBanner("Lỗi kết nối cơ sở dữ liệu: " + ex.Message);
            }
            catch (Exception ex)
            {
                ShowBanner("Lỗi không xác định: " + ex.Message);
            }
            finally
            {
                SetBusy(_regBtn, "GỬI YÊU CẦU ĐĂNG KÝ", false);
            }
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
            _fullName.ClearError(); _regEmail.ClearError(); _regPassword.ClearError();
            _bannerError = null;
            Invalidate();
        }

        private void ShowBanner(string msg) { _bannerError = msg; Invalidate(); }

        private void SetBusy(FlatButton btn, string text, bool busy)
        {
            _busy = busy;
            btn.Text = text;
            btn.Invalidate();
        }

        private void OnLoginSuccess()
        {
            SaveOrClearRememberedCredentials();

            var form = FindForm();
            if (form is null) return;
            var home = new HomeForm();
            form.Hide();
            home.Show();
            home.FormClosed += (_, __) => form.Close();
        }

        private static string RememberFilePath =>
            System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EPU.Research", "auth_remember.dat");

        private void LoadRememberedCredentials()
        {
            try
            {
                var file = RememberFilePath;
                if (!System.IO.File.Exists(file)) return;
                var lines = System.IO.File.ReadAllLines(file);
                if (lines.Length >= 2)
                {
                    _email.TextValue = lines[0];
                    _password.TextValue = lines[1];
                    _remember.Checked = true;
                }
            }
            catch
            {
                // Bỏ qua lỗi đọc file nhớ mật khẩu
            }
        }

        private void SaveOrClearRememberedCredentials()
        {
            try
            {
                var dir = System.IO.Path.GetDirectoryName(RememberFilePath);
                if (!string.IsNullOrEmpty(dir) && !System.IO.Directory.Exists(dir))
                {
                    System.IO.Directory.CreateDirectory(dir);
                }

                if (_remember.Checked)
                {
                    System.IO.File.WriteAllLines(RememberFilePath, new[] { _email.TextValue, _password.TextValue });
                }
                else
                {
                    if (System.IO.File.Exists(RememberFilePath))
                    {
                        System.IO.File.Delete(RememberFilePath);
                    }
                }
            }
            catch
            {
                // Bỏ qua lỗi ghi file
            }
        }
    }
}

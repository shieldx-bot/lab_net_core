using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using EPU.Research.Application.DTOs;
using EPU.Research.Application.Services;
using EPU.Research.Domain.Enums;
using EPU.Research.UI.WinForms.Data;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Màn hình Quản lý Người dùng & Phân quyền Hệ thống (FR-USER-01, FR-USER-03, FR-USER-04).
/// Dành cho Quản trị viên (Admin) / Quản lý khoa học:
/// Tra cứu, lọc theo vai trò / trạng thái, kích hoạt tài khoản, khóa / mở khóa, phân quyền.
/// </summary>
public class UserManagementControl : UserControl, INavigatable
{
    private readonly EpuPanel _header = new();
    private readonly EpuPanel _filterBar = new();
    private readonly DataGridView _grid = new();
    private readonly EpuPanel _footer = new();

    private readonly TextBox _txtSearch = new();
    private readonly ComboBox _cbRole = new();
    private readonly ComboBox _cbStatus = new();
    private readonly FlatButton _btnSearch = new();
    private readonly FlatButton _btnActivate = new();
    private readonly FlatButton _btnToggleLock = new();
    private readonly FlatButton _btnRefresh = new();

    private readonly Label _lblTotal = new();

    // Dữ liệu bộ nhớ tạm hiển thị
    private readonly List<UserRowItem> _allUsers = new();
    private readonly List<UserRowItem> _filteredUsers = new();

    public event EventHandler<string>? StatusHint;

    public UserManagementControl()
    {
        Dock = DockStyle.Fill;
        BackColor = Surface;
        DoubleBuffered = true;
        Font = Body;

        BuildUI();
        WireEvents();
        LoadInitialSeedData();
    }

    private void BuildUI()
    {
        // 1. Header
        _header.Dock = DockStyle.Top;
        _header.Height = 76;
        _header.BackColor = Color.White;
        _header.Padding = new Padding(24, 16, 24, 16);

        var lblTitle = new Label
        {
            Text = "QUẢN LÝ NGƯỜI DÙNG & PHÂN QUYỀN HỆ THỐNG",
            Font = H2,
            ForeColor = Primary,
            AutoSize = true,
            Location = new Point(24, 14)
        };
        var lblDesc = new Label
        {
            Text = "Tra cứu danh sách cán bộ, giảng viên, sinh viên; xét duyệt kích hoạt tài khoản và quản trị quyền RBAC (FR-USER-01..04)",
            Font = Small,
            ForeColor = TextSecond,
            AutoSize = true,
            Location = new Point(24, 44)
        };
        _header.Controls.AddRange(new Control[] { lblTitle, lblDesc });

        // 2. Filter Bar
        _filterBar.Dock = DockStyle.Top;
        _filterBar.Height = 56;
        _filterBar.BackColor = Surface;
        _filterBar.Padding = new Padding(24, 10, 24, 10);

        var lblSearch = new Label
        {
            Text = "Tìm kiếm:",
            Font = SmallBd,
            ForeColor = TextBody,
            AutoSize = true,
            Location = new Point(24, 18)
        };

        _txtSearch.Font = Small;
        _txtSearch.Location = new Point(90, 15);
        _txtSearch.Width = 220;
        _txtSearch.PlaceholderText = "Họ tên, email, MSCB/MSSV...";

        var lblRole = new Label
        {
            Text = "Vai trò:",
            Font = SmallBd,
            ForeColor = TextBody,
            AutoSize = true,
            Location = new Point(325, 18)
        };

        _cbRole.DropDownStyle = ComboBoxStyle.DropDownList;
        _cbRole.Font = Small;
        _cbRole.Location = new Point(378, 15);
        _cbRole.Width = 140;
        _cbRole.Items.AddRange(new object[] { "Tất cả vai trò", "Admin", "Manager", "Lecturer", "Student" });
        _cbRole.SelectedIndex = 0;

        var lblStatus = new Label
        {
            Text = "Trạng thái:",
            Font = SmallBd,
            ForeColor = TextBody,
            AutoSize = true,
            Location = new Point(535, 18)
        };

        _cbStatus.DropDownStyle = ComboBoxStyle.DropDownList;
        _cbStatus.Font = Small;
        _cbStatus.Location = new Point(608, 15);
        _cbStatus.Width = 140;
        _cbStatus.Items.AddRange(new object[] { "Tất cả trạng thái", "Đang hoạt động", "Chờ kích hoạt", "Bị khóa" });
        _cbStatus.SelectedIndex = 0;

        _btnSearch.Text = "Lọc dữ liệu";
        _btnSearch.Icon = IconId.Search;
        _btnSearch.Fill = Primary;
        _btnSearch.TextColor = Color.White;
        _btnSearch.Size = new Size(110, 30);
        _btnSearch.Location = new Point(765, 13);

        _btnRefresh.Text = "Làm mới";
        _btnRefresh.Icon = IconId.Sync;
        _btnRefresh.Fill = Card;
        _btnRefresh.BorderColor = Border;
        _btnRefresh.TextColor = TextSecond;
        _btnRefresh.Size = new Size(100, 30);
        _btnRefresh.Location = new Point(885, 13);

        _filterBar.Controls.AddRange(new Control[]
        {
            lblSearch, _txtSearch, lblRole, _cbRole, lblStatus, _cbStatus, _btnSearch, _btnRefresh
        });

        // 3. Grid Data
        _grid.Dock = DockStyle.Fill;
        _grid.BackgroundColor = Color.White;
        _grid.BorderStyle = BorderStyle.None;
        _grid.RowHeadersVisible = false;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.ReadOnly = true;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.RowTemplate.Height = 42;
        _grid.Font = Small;
        _grid.ColumnHeadersHeight = 36;
        _grid.EnableHeadersVisualStyles = false;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = PrimaryCont;
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        _grid.ColumnHeadersDefaultCellStyle.Font = SmallBd;

        SetupGridColumns();

        // 4. Footer Action Bar
        _footer.Dock = DockStyle.Bottom;
        _footer.Height = 56;
        _footer.BackColor = Color.White;
        _footer.Padding = new Padding(24, 10, 24, 10);

        _lblTotal.AutoSize = true;
        _lblTotal.Font = SmallBd;
        _lblTotal.ForeColor = TextSecond;
        _lblTotal.Location = new Point(24, 19);

        _btnActivate.Text = "Kích hoạt tài khoản";
        _btnActivate.Icon = IconId.CheckCircle;
        _btnActivate.Fill = Success;
        _btnActivate.TextColor = Color.White;
        _btnActivate.Size = new Size(160, 34);

        _btnToggleLock.Text = "Khóa / Mở khóa";
        _btnToggleLock.Icon = IconId.Lock;
        _btnToggleLock.Fill = Warning;
        _btnToggleLock.TextColor = Color.White;
        _btnToggleLock.Size = new Size(150, 34);

        _footer.Controls.AddRange(new Control[] { _lblTotal, _btnActivate, _btnToggleLock });
        _footer.Resize += (_, _) =>
        {
            int rx = _footer.Width - 24;
            _btnToggleLock.Location = new Point(rx - _btnToggleLock.Width, 11);
            rx -= _btnToggleLock.Width + 12;
            _btnActivate.Location = new Point(rx - _btnActivate.Width, 11);
        };

        Controls.Add(_grid);
        Controls.Add(_footer);
        Controls.Add(_filterBar);
        Controls.Add(_header);
    }

    private void SetupGridColumns()
    {
        _grid.Columns.Clear();
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "UserId", HeaderText = "ID", Visible = false });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "FullName", HeaderText = "Họ và tên", FillWeight = 22 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Email", HeaderText = "Email đăng nhập", FillWeight = 24 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "EmployeeId", HeaderText = "MSCB / MSSV", FillWeight = 14 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Role", HeaderText = "Vai trò (RBAC)", FillWeight = 14 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Department", HeaderText = "Đơn vị / Khoa", FillWeight = 20 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Status", HeaderText = "Trạng thái", FillWeight = 16 });
    }

    private void WireEvents()
    {
        _btnSearch.Clicked += (_, _) => ApplyFilter();
        _btnRefresh.Clicked += (_, _) =>
        {
            _txtSearch.Text = "";
            _cbRole.SelectedIndex = 0;
            _cbStatus.SelectedIndex = 0;
            ApplyFilter();
            StatusHint?.Invoke(this, "Đã làm mới danh sách tài khoản người dùng.");
        };

        _txtSearch.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                ApplyFilter();
            }
        };

        _btnActivate.Clicked += (_, _) =>
        {
            var selected = GetSelectedUser();
            if (selected == null)
            {
                MessageBox.Show("Vui lòng chọn một người dùng từ danh sách.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (selected.IsActive)
            {
                MessageBox.Show($"Tài khoản {selected.FullName} đã được kích hoạt trước đó.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            selected.IsActive = true;
            RefreshGrid();
            StatusHint?.Invoke(this, $"Đã duyệt kích hoạt tài khoản: {selected.FullName} ({selected.Email})");
            MessageBox.Show($"Đã kích hoạt thành công tài khoản cho {selected.FullName}!", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
        };

        _btnToggleLock.Clicked += (_, _) =>
        {
            var selected = GetSelectedUser();
            if (selected == null)
            {
                MessageBox.Show("Vui lòng chọn một người dùng từ danh sách.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            selected.IsLocked = !selected.IsLocked;
            RefreshGrid();
            string statusStr = selected.IsLocked ? "khóa tạm thời" : "mở khóa";
            StatusHint?.Invoke(this, $"Đã {statusStr} tài khoản: {selected.FullName} ({selected.Email})");
        };

        _grid.CellFormatting += (s, e) =>
        {
            if (e.RowIndex < 0 || e.RowIndex >= _filteredUsers.Count) return;
            var item = _filteredUsers[e.RowIndex];

            if (_grid.Columns[e.ColumnIndex].Name == "Status")
            {
                if (item.IsLocked)
                {
                    e.Value = "🔒 Đang bị khóa";
                    e.CellStyle.ForeColor = Secondary;
                    e.CellStyle.Font = SmallBd;
                }
                else if (item.IsActive)
                {
                    e.Value = "✓ Hoạt động";
                    e.CellStyle.ForeColor = Success;
                    e.CellStyle.Font = SmallBd;
                }
                else
                {
                    e.Value = "⏳ Chờ kích hoạt";
                    e.CellStyle.ForeColor = Warning;
                    e.CellStyle.Font = SmallBd;
                }
            }
            else if (_grid.Columns[e.ColumnIndex].Name == "Role")
            {
                e.CellStyle.Font = SmallBd;
                e.CellStyle.ForeColor = item.Role switch
                {
                    UserRole.Admin => Primary,
                    UserRole.Manager => Info,
                    UserRole.Lecturer => Secondary,
                    _ => TextSecond
                };
            }
        };
    }

    private UserRowItem? GetSelectedUser()
    {
        if (_grid.SelectedRows.Count == 0) return null;
        int idx = _grid.SelectedRows[0].Index;
        if (idx >= 0 && idx < _filteredUsers.Count)
        {
            return _filteredUsers[idx];
        }
        return null;
    }

    private void LoadInitialSeedData()
    {
        _allUsers.Clear();

        // 1. Quản trị hệ thống
        _allUsers.Add(new UserRowItem
        {
            UserId = Guid.NewGuid(),
            FullName = "Quản trị viên EPU",
            Email = "admin@epu.edu.vn",
            EmployeeId = "CB000001",
            Role = UserRole.Admin,
            Department = "Phòng Quản lý Khoa học & Hợp tác Quốc tế",
            AcademicTitle = "TS",
            IsActive = true,
            IsLocked = false
        });

        // 2. Tài khoản test 123
        _allUsers.Add(new UserRowItem
        {
            UserId = Guid.NewGuid(),
            FullName = "Tài khoản kiểm thử",
            Email = "123",
            EmployeeId = "CB000123",
            Role = UserRole.Admin,
            Department = "Khoa Công nghệ Thông tin",
            AcademicTitle = "TS",
            IsActive = true,
            IsLocked = false
        });

        // 3. Giảng viên EPU
        _allUsers.Add(new UserRowItem
        {
            UserId = Guid.NewGuid(),
            FullName = "TS. Nguyễn Văn Nam",
            Email = "namnv@epu.edu.vn",
            EmployeeId = "CB201402",
            Role = UserRole.Lecturer,
            Department = "Khoa Công nghệ Thông tin",
            AcademicTitle = "TS",
            IsActive = true,
            IsLocked = false
        });

        _allUsers.Add(new UserRowItem
        {
            UserId = Guid.NewGuid(),
            FullName = "PGS.TS. Trần Quốc Vượng",
            Email = "vuongtq@epu.edu.vn",
            EmployeeId = "CB200811",
            Role = UserRole.Manager,
            Department = "Hội đồng Khoa học & Đào tạo EPU",
            AcademicTitle = "PGS.TS",
            IsActive = true,
            IsLocked = false
        });

        _allUsers.Add(new UserRowItem
        {
            UserId = Guid.NewGuid(),
            FullName = "TS. Lê Thu Hà",
            Email = "halt@epu.edu.vn",
            EmployeeId = "CB201944",
            Role = UserRole.Lecturer,
            Department = "Khoa Năng lượng Tái tạo",
            AcademicTitle = "TS",
            IsActive = true,
            IsLocked = false
        });

        _allUsers.Add(new UserRowItem
        {
            UserId = Guid.NewGuid(),
            FullName = "ThS. Phạm Tuấn Anh",
            Email = "anhpt@epu.edu.vn",
            EmployeeId = "CB202109",
            Role = UserRole.Lecturer,
            Department = "Khoa Điện - Điện tử",
            AcademicTitle = "ThS",
            IsActive = false,
            IsLocked = false
        });

        _allUsers.Add(new UserRowItem
        {
            UserId = Guid.NewGuid(),
            FullName = "Đỗ Hoàng Long",
            Email = "longdh.d16cnpm@epu.edu.vn",
            EmployeeId = "21810310052",
            Role = UserRole.Student,
            Department = "Khoa Công nghệ Thông tin",
            AcademicTitle = "Sinh viên D16",
            IsActive = true,
            IsLocked = false
        });

        _allUsers.Add(new UserRowItem
        {
            UserId = Guid.NewGuid(),
            FullName = "Nguyễn Hải Yến",
            Email = "yennh.d17kt@epu.edu.vn",
            EmployeeId = "22810310118",
            Role = UserRole.Student,
            Department = "Khoa Kinh tế & Quản lý",
            AcademicTitle = "Sinh viên D17",
            IsActive = false,
            IsLocked = false
        });

        ApplyFilter();
    }

    private void ApplyFilter()
    {
        string kw = _txtSearch.Text.Trim().ToLowerInvariant();
        string roleFilter = _cbRole.SelectedItem?.ToString() ?? "Tất cả vai trò";
        string statusFilter = _cbStatus.SelectedItem?.ToString() ?? "Tất cả trạng thái";

        _filteredUsers.Clear();

        foreach (var u in _allUsers)
        {
            bool matchKw = string.IsNullOrEmpty(kw)
                || u.FullName.ToLowerInvariant().Contains(kw)
                || u.Email.ToLowerInvariant().Contains(kw)
                || (u.EmployeeId != null && u.EmployeeId.ToLowerInvariant().Contains(kw))
                || u.Department.ToLowerInvariant().Contains(kw);

            if (!matchKw) continue;

            if (roleFilter != "Tất cả vai trò" && u.Role.ToString() != roleFilter)
                continue;

            if (statusFilter == "Đang hoạt động" && (!u.IsActive || u.IsLocked))
                continue;
            if (statusFilter == "Chờ kích hoạt" && (u.IsActive || u.IsLocked))
                continue;
            if (statusFilter == "Bị khóa" && !u.IsLocked)
                continue;

            _filteredUsers.Add(u);
        }

        RefreshGrid();
    }

    private void RefreshGrid()
    {
        _grid.Rows.Clear();
        foreach (var u in _filteredUsers)
        {
            _grid.Rows.Add(
                u.UserId,
                u.FullName,
                u.Email,
                u.EmployeeId ?? "—",
                u.Role.ToString(),
                u.Department,
                "" // handled in CellFormatting
            );
        }

        _lblTotal.Text = $"Tổng số tài khoản: {_filteredUsers.Count} / {_allUsers.Count} (Hiển thị {_filteredUsers.Count} kết quả)";
    }

    public void OnNavigatedTo(object? parameter = null)
    {
        ApplyFilter();
        StatusHint?.Invoke(this, "Quản lý người dùng: Đã nạp danh sách tài khoản toàn trường (FR-USER-01..04).");
    }

    private class UserRowItem
    {
        public Guid UserId { get; set; }
        public string FullName { get; set; } = "";
        public string Email { get; set; } = "";
        public string? EmployeeId { get; set; }
        public UserRole Role { get; set; }
        public string Department { get; set; } = "";
        public string? AcademicTitle { get; set; }
        public bool IsActive { get; set; }
        public bool IsLocked { get; set; }
    }
}

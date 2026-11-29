using System.Windows.Forms;
using EPU.Research.Application.DTOs;
using EPU.Research.Application.Services;
using EPU.Research.Domain.Enums;
using EPU.Research.UI.WinForms.Data;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Quản lý người dùng (FR-USER-04, chỉ Admin/Quản lý KH): tìm theo tên/email/mã, lọc vai trò,
/// kích hoạt hoặc khóa tài khoản. Có CSDL → IUserService; không → danh sách demo trong bộ nhớ.
/// </summary>
public class UserManagementControl : UserControl, INavigatable
{
    private const int PageSize = 50;
    private readonly TextBox _txtKeyword = new() { Width = 260, Font = Body, PlaceholderText = "Họ tên, email hoặc mã số...", Margin = new Padding(0, 2, 8, 0) };
    private readonly ComboBox _cboRole = PageKit.Combo(150, "Tất cả vai trò", "Quản trị", "Quản lý KH", "Giảng viên", "Sinh viên");
    private readonly DataGridView _grid = PageKit.Grid();
    private readonly Label _lblCount = PageKit.Text("", SmallBd, TextMuted);
    private List<UserDto> _users = new();
    private bool _loaded;

    public UserManagementControl()
    {
        Dock = DockStyle.Fill;
        BackColor = Surface;
        Font = Body;
        Padding = PageKit.PagePadding;

        var search = PageKit.Button("Tìm", true, 80, IconId.Search);
        search.Clicked += async (_, __) => await LoadAsync();
        _txtKeyword.KeyDown += async (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await LoadAsync(); } };
        _cboRole.SelectedIndexChanged += async (_, __) => { if (_loaded) await LoadAsync(); };

        var activate = PageKit.Button("Kích hoạt", false, 110);
        var lockBtn = PageKit.Button("Khóa tài khoản", false, 130);
        activate.Clicked += async (_, __) => await SetActiveAsync(true);
        lockBtn.Clicked += async (_, __) => await SetActiveAsync(false);

        _grid.Col("Họ và tên", 180); _grid.Col("Email", 170); _grid.Col("Mã số", 80); _grid.Col("Vai trò", 80);
        _grid.Col("Đơn vị", 170); _grid.Col("Trạng thái", 90);
        _grid.CellFormatting += (_, e) =>
        {
            if (e.ColumnIndex == 5 && e.Value is string s && e.CellStyle is { } st)
                st.ForeColor = s == "Hoạt động" ? Success : Error;
        };
        var card = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(1) };
        card.Controls.Add(_grid);

        Controls.Add(PageKit.Header("Quản lý người dùng", "Tra cứu tài khoản, kích hoạt người dùng mới đăng ký hoặc khóa tài khoản."));
        Controls.Add(PageKit.Toolbar(_txtKeyword, _cboRole, search, PageKit.Text("   "), activate, lockBtn, _lblCount));
        Controls.Add(card);
        PageKit.FinishLayout(this);
    }

    private UserRole? SelectedRole => _cboRole.SelectedIndex switch
    {
        1 => UserRole.Admin, 2 => UserRole.Manager, 3 => UserRole.Lecturer, 4 => UserRole.Student, _ => null
    };

    private async Task LoadAsync()
    {
        var keyword = _txtKeyword.Text.Trim();
        var role = SelectedRole;
        var service = AppSession.GetService<IUserService>();
        try
        {
            if (service is not null && AppSession.CurrentUser is { } me)
            {
                var page = await service.SearchUsersAsync(me.UserId, keyword.Length == 0 ? null : keyword, role, null, 1, PageSize);
                _users = page.Items.ToList();
                _lblCount.Text = $"{page.TotalCount} người dùng";
            }
            else
            {
                _users = DemoPagesData.Users
                    .Where(u => role is null || u.Role == role)
                    .Where(u => keyword.Length == 0
                        || u.FullName.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                        || u.Email.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                        || (u.EmployeeId?.Contains(keyword, StringComparison.OrdinalIgnoreCase) ?? false))
                    .ToList();
                _lblCount.Text = $"{_users.Count} người dùng (demo)";
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Không tải được danh sách: " + ex.Message, "EPU Research Hub", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        _loaded = true;
        Fill();
    }

    private void Fill()
    {
        _grid.Rows.Clear();
        foreach (var u in _users)
            _grid.Rows.Add(u.FullName, u.Email, u.EmployeeId ?? "—", DemoPagesData.RoleName(u.Role),
                u.DepartmentName ?? "—", u.IsActive ? "Hoạt động" : "Đã khóa");
    }

    private async Task SetActiveAsync(bool active)
    {
        if (_grid.CurrentRow is not { Index: var i } || i >= _users.Count)
        {
            MessageBox.Show(this, "Hãy chọn một người dùng trong bảng.", "EPU Research Hub", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var target = _users[i];
        if (target.IsActive == active) return;
        if (!active && target.UserId == AppSession.CurrentUser?.UserId)
        {
            MessageBox.Show(this, "Không thể tự khóa tài khoản đang đăng nhập.", "EPU Research Hub", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (MessageBox.Show(this, $"{(active ? "Kích hoạt" : "Khóa")} tài khoản {target.FullName}?", "Xác nhận",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

        var service = AppSession.GetService<IUserService>();
        try
        {
            if (service is not null && AppSession.CurrentUser is { } me)
                await service.SetUserActiveAsync(me.UserId, target.UserId, active);
            else
            {
                int idx = DemoPagesData.Users.FindIndex(u => u.UserId == target.UserId);
                if (idx >= 0) DemoPagesData.Users[idx] = target with { IsActive = active };
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Thao tác thất bại: " + ex.Message, "EPU Research Hub", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        await LoadAsync();
    }

    public void OnNavigatedFrom() { }

    public void OnNavigatedTo(object? parameter = null)
    {
        if (!_loaded) _ = LoadAsync();
    }
}

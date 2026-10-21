namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Các màn hình chính được điều hướng trong HomeForm.
/// Tương ứng với danh mục chức năng 26 màn hình trong sample_interface/README.md.
/// </summary>
public enum NavView
{
    Dashboard = 0,
    Search = 1,
    Leaderboard = 2,
    Editor = 3,
    Detail = 4,
    Profile = 5,
    Approval = 6,
    Reporting = 7,
    AlgorithmConfig = 8,
    Projects = 9,
    Patents = 10,
    AdvisorMatching = 11,
    Workload = 12,
    Notifications = 13,
    UserManagement = 14
}

/// <summary>
/// Giao diện cho các view con được nhúng vào _contentHost trong HomeForm.
/// Hỗ trợ truyền tham số ngữ cảnh khi chuyển view.
/// </summary>
public interface INavigatable
{
    /// <summary>Được gọi khi view được hiển thị và kích hoạt.</summary>
    void OnNavigatedTo(object? parameter = null);

    /// <summary>Được gọi khi người dùng chuyển sang view khác (dọn dẹp/hủy tác vụ nền nếu cần).</summary>
    void OnNavigatedFrom() { }
}

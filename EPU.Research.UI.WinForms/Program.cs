using System.Windows.Forms;
using EPU.Research.UI.WinForms.Forms;

namespace EPU.Research.UI.WinForms;

/// <summary>
/// Điểm vào ứng dụng desktop EPU Research Hub (policy.md Mục 3: tầng Presentation).
/// Dùng API WinForms kinh điển thay vì ApplicationConfiguration.Initialize()
/// để build cross-OS trên Linux CI không phụ thuộc source generator.
/// </summary>
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Dùng tên đầy đủ System.Windows.Forms.Application vì namespace EPU.Research.Application
        // (BLL tham chiếu) gây mơ hồ khi phân giải tên "Application".
        System.Windows.Forms.Application.EnableVisualStyles();
        System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);
        System.Windows.Forms.Application.SetHighDpiMode(HighDpiMode.PerMonitorV2); // sắc nét trên màn scaling cao
        System.Windows.Forms.Application.Run(new HomeForm());
    }
}

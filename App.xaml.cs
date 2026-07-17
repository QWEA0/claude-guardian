using System.Windows;
using WpfApplication = System.Windows.Application;

namespace ClaudeGuardian;

public partial class App : WpfApplication
{
    private void Application_Startup(object sender, StartupEventArgs e)
    {
        var startMinimized = e.Args.Contains("--minimized", StringComparer.OrdinalIgnoreCase);

        var window = new MainWindow();
        MainWindow = window;

        if (startMinimized)
        {
            // 不调用 Show()：窗口保持隐藏，仅托盘图标常驻，避免开机自启动时弹出主界面打扰用户。
            window.WindowState = WindowState.Minimized;
        }
        else
        {
            window.Show();
        }
    }
}

using System.IO;
using System.Windows;
using ClaudeGuardian.Services;
using WpfApplication = System.Windows.Application;

namespace ClaudeGuardian;

public partial class App : WpfApplication
{
    private void Application_Startup(object sender, StartupEventArgs e)
    {
        // --clean-standby 是提权子进程专用入口（见 StandbyListCleaner.CleanViaElevatedChildAsync）：
        // 只执行一次清理动作就退出，不创建任何窗口，不走常规启动流程。
        if (StandbyListCleaner.IsCleanStandbyArg(e.Args))
        {
            var ok = StandbyListCleaner.CleanNow();
            Shutdown(ok ? 0 : 1);
            return;
        }

        // 常驻托盘应用一旦被未捕获异常带崩，用户毫无预兆——托盘图标直接消失，
        // 后台监控和自动清理规则也随之停摆。兜底记录日志而不是让进程终止，
        // 只有明确无法恢复的场景才应该真正崩溃。
        DispatcherUnhandledException += (_, args) =>
        {
            TryLogCrash(args.Exception);
            args.Handled = true;
        };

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

    private static void TryLogCrash(Exception ex)
    {
        try
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ClaudeGuardian");
            Directory.CreateDirectory(dir);
            var logPath = Path.Combine(dir, "crash.log");
            File.AppendAllText(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex}\n\n");
        }
        catch
        {
            // 连日志都写不了就放弃，不能让日志记录本身再引发一次异常
        }
    }
}

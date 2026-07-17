using System.Drawing;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using ClaudeGuardian.ViewModels;

namespace ClaudeGuardian;

/// <summary>
/// 常驻托盘图标：显示当前监控进程总内存占用，双击打开主窗口，
/// 右键弹出自绘 iOS 风格菜单（而非系统原生 ContextMenuStrip）。
/// </summary>
public sealed class TrayIconHost : IDisposable
{
    private readonly System.Windows.Forms.NotifyIcon _icon;
    private readonly MainWindow _window;
    private readonly MainViewModel _vm;
    private readonly DispatcherTimer _tooltipTimer;
    private TrayMenuWindow? _openMenu;

    public TrayIconHost(MainWindow window, MainViewModel vm)
    {
        _window = window;
        _vm = vm;

        var exeIcon = Icon.ExtractAssociatedIcon(Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "ClaudeGuardian.exe"));
        _icon = new System.Windows.Forms.NotifyIcon
        {
            Icon = exeIcon ?? SystemIcons.Application,
            Visible = true,
            Text = "Claude Guardian"
        };
        _icon.DoubleClick += (_, _) => ShowWindow();
        _icon.MouseUp += Icon_MouseUp;

        _tooltipTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        _tooltipTimer.Tick += (_, _) => UpdateTooltip();
        _tooltipTimer.Start();
        UpdateTooltip();
    }

    private void Icon_MouseUp(object? sender, System.Windows.Forms.MouseEventArgs e)
    {
        if (e.Button != System.Windows.Forms.MouseButtons.Right) return;
        if (_openMenu is { IsVisible: true }) return;

        var cursor = System.Windows.Forms.Cursor.Position;
        // WinForms 屏幕坐标是物理像素，WPF Window.Left/Top 是 DIP，按主屏 DPI 缩放换算
        var dpiScale = GetDpiScale(_window);

        var menu = new TrayMenuWindow();
        _openMenu = menu;
        menu.OpenPanelRequested += ShowWindow;
        menu.QuickCleanRequested += QuickCleanStale;
        menu.SettingsRequested += ShowSettings;
        menu.ExitRequested += () => _window.ExitApp();
        menu.Closed += (_, _) => _openMenu = null;

        menu.ShowAt(cursor.X / dpiScale, cursor.Y / dpiScale);
    }

    private static double GetDpiScale(Window window)
    {
        var source = PresentationSource.FromVisual(window);
        return source?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
    }

    private void UpdateTooltip()
    {
        var text = $"Claude Guardian\n占用: {_vm.TotalClaudeMemory} · 疑似僵尸: {_vm.StaleCount}";
        _icon.Text = text.Length > 63 ? text[..63] : text;
    }

    private void ShowWindow()
    {
        _window.Show();
        _window.WindowState = WindowState.Normal;
        _window.Activate();
    }

    private void ShowSettings()
    {
        var settingsWindow = new SettingsWindow(_vm) { Owner = _window };
        settingsWindow.Show();
        settingsWindow.Activate();
    }

    private async void QuickCleanStale()
    {
        await _vm.RefreshAsync();
        var stale = _vm.Processes.Where(p => p.IsStaleCandidate).ToList();
        foreach (var p in stale)
        {
            Services.ProcessScanner.KillProcess(p.Pid);
        }
        await _vm.RefreshAsync();

        ShowBalloon("Claude Guardian",
            stale.Count > 0 ? $"已清理 {stale.Count} 个僵尸进程" : "没有发现僵尸进程");
    }

    /// <summary>用自绘 Toast 替代系统气泡通知，保持与应用整体视觉一致。</summary>
    public void ShowBalloon(string title, string message) => ToastWindow.ShowToast(title, message);

    public void Dispose()
    {
        _tooltipTimer.Stop();
        _openMenu?.Close();
        _icon.Visible = false;
        _icon.Dispose();
    }
}

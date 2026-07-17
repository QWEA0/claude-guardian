using System.Drawing;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using ClaudeGuardian.ViewModels;
using Application = System.Windows.Application;
using MenuItem = System.Windows.Forms.ToolStripMenuItem;

namespace ClaudeGuardian;

/// <summary>
/// 常驻托盘图标：显示当前 claude.exe 总内存占用，双击打开主窗口，
/// 右键菜单可直接一键清理疑似僵尸进程而无需打开窗口。
/// </summary>
public sealed class TrayIconHost : IDisposable
{
    private readonly System.Windows.Forms.NotifyIcon _icon;
    private readonly MainWindow _window;
    private readonly MainViewModel _vm;
    private readonly DispatcherTimer _tooltipTimer;

    public TrayIconHost(MainWindow window, MainViewModel vm)
    {
        _window = window;
        _vm = vm;

        var menu = new System.Windows.Forms.ContextMenuStrip();
        var openItem = new MenuItem("打开面板");
        openItem.Click += (_, _) => ShowWindow();
        var staleItem = new MenuItem("一键清理僵尸进程");
        staleItem.Click += (_, _) => QuickCleanStale();
        var exitItem = new MenuItem("退出");
        exitItem.Click += (_, _) => _window.ExitApp();

        menu.Items.Add(openItem);
        menu.Items.Add(staleItem);
        menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
        menu.Items.Add(exitItem);

        var exeIcon = Icon.ExtractAssociatedIcon(Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "ClaudeGuardian.exe"));
        _icon = new System.Windows.Forms.NotifyIcon
        {
            Icon = exeIcon ?? SystemIcons.Application,
            Visible = true,
            Text = "Claude Guardian",
            ContextMenuStrip = menu
        };
        _icon.DoubleClick += (_, _) => ShowWindow();

        _tooltipTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        _tooltipTimer.Tick += (_, _) => UpdateTooltip();
        _tooltipTimer.Start();
        UpdateTooltip();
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

    private async void QuickCleanStale()
    {
        await _vm.RefreshAsync();
        var stale = _vm.Processes.Where(p => p.IsStaleCandidate).ToList();
        foreach (var p in stale)
        {
            Services.ProcessScanner.KillProcess(p.Pid);
        }
        await _vm.RefreshAsync();

        _icon.ShowBalloonTip(3000, "Claude Guardian",
            stale.Count > 0 ? $"已清理 {stale.Count} 个僵尸进程" : "没有发现僵尸进程",
            System.Windows.Forms.ToolTipIcon.Info);
    }

    public void Dispose()
    {
        _tooltipTimer.Stop();
        _icon.Visible = false;
        _icon.Dispose();
    }
}

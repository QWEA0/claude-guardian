using System.Windows;

namespace ClaudeGuardian;

public partial class TrayMenuWindow : Window
{
    public event Action? OpenPanelRequested;
    public event Action? QuickCleanRequested;
    public event Action? SettingsRequested;
    public event Action? ExitRequested;

    public TrayMenuWindow()
    {
        InitializeComponent();
    }

    /// <summary>在指定屏幕坐标（通常是鼠标位置）弹出菜单，自动避免超出屏幕右/下边缘。</summary>
    public void ShowAt(double screenX, double screenY)
    {
        Left = screenX;
        Top = screenY;
        Show();
        Activate();

        // 尺寸确定后（SizeToContent 生效）再夹紧到屏幕范围内
        Dispatcher.InvokeAsync(() =>
        {
            var workArea = SystemParameters.WorkArea;
            if (Left + ActualWidth > workArea.Right) Left = workArea.Right - ActualWidth;
            if (Top + ActualHeight > workArea.Bottom) Top = workArea.Bottom - ActualHeight;
        }, System.Windows.Threading.DispatcherPriority.Loaded);
    }

    private bool _isClosing;

    private void CloseOnce()
    {
        // 点击任意菜单项都会先让窗口失焦触发 Window_Deactivated，
        // 若不去重，Deactivated 和点击处理各自调用一次 Close() 会在关闭过程中重入，
        // WPF 对此直接抛 InvalidOperationException 且无人兜底，导致整个进程崩溃。
        if (_isClosing) return;
        _isClosing = true;
        Close();
    }

    private void Window_Deactivated(object sender, EventArgs e) => CloseOnce();

    private void OpenPanel_Click(object sender, RoutedEventArgs e)
    {
        CloseOnce();
        OpenPanelRequested?.Invoke();
    }

    private void QuickClean_Click(object sender, RoutedEventArgs e)
    {
        CloseOnce();
        QuickCleanRequested?.Invoke();
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        CloseOnce();
        SettingsRequested?.Invoke();
    }

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        CloseOnce();
        ExitRequested?.Invoke();
    }
}

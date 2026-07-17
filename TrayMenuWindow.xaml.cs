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

    private void Window_Deactivated(object sender, EventArgs e) => Close();

    private void OpenPanel_Click(object sender, RoutedEventArgs e)
    {
        Close();
        OpenPanelRequested?.Invoke();
    }

    private void QuickClean_Click(object sender, RoutedEventArgs e)
    {
        Close();
        QuickCleanRequested?.Invoke();
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        Close();
        SettingsRequested?.Invoke();
    }

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        Close();
        ExitRequested?.Invoke();
    }
}

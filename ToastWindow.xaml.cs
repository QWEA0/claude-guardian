using System.Windows;
using System.Windows.Media.Animation;

namespace ClaudeGuardian;

public partial class ToastWindow : Window
{
    public ToastWindow(string title, string message)
    {
        InitializeComponent();
        TitleText.Text = title;
        MessageText.Text = message;
    }

    /// <summary>在屏幕右下角（任务栏上方）弹出一条自动消失的提示。</summary>
    public static void ShowToast(string title, string message, int durationMs = 3200)
    {
        var toast = new ToastWindow(title, message);
        toast.Loaded += (_, _) =>
        {
            var workArea = SystemParameters.WorkArea;
            toast.Left = workArea.Right - toast.ActualWidth - 16;
            toast.Top = workArea.Bottom - toast.ActualHeight - 16;

            var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180));
            var slideIn = new DoubleAnimation(16, 0, TimeSpan.FromMilliseconds(220)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            toast.BeginAnimation(OpacityProperty, fadeIn);
            toast.SlideTransform.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty, slideIn);
        };
        toast.Show();

        var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(durationMs) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(200));
            fadeOut.Completed += (_, _) => toast.Close();
            toast.BeginAnimation(OpacityProperty, fadeOut);
        };
        timer.Start();
    }
}

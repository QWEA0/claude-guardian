using System.Threading.Tasks;
using System.Windows;

namespace ClaudeGuardian;

public partial class ConfirmDialog : Window
{
    public bool Result { get; private set; }

    public ConfirmDialog(string title, string message, string confirmText = "确定", bool danger = true)
    {
        InitializeComponent();
        TitleText.Text = title;
        MessageText.Text = message;
        ConfirmButton.Content = confirmText;
        if (!danger)
        {
            ConfirmButton.Style = (Style)FindResource("IosButton");
        }
    }

    private void ConfirmButton_Click(object sender, RoutedEventArgs e)
    {
        Result = true;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        Result = false;
        Close();
    }

    /// <summary>在指定 owner 上以模态方式显示确认框，返回用户是否点击了确认按钮。</summary>
    public static Task<bool> ShowAsync(Window owner, string title, string message, string confirmText = "确定", bool danger = true)
    {
        var tcs = new TaskCompletionSource<bool>();
        owner.Dispatcher.InvokeAsync(() =>
        {
            var dialog = new ConfirmDialog(title, message, confirmText, danger) { Owner = owner };
            dialog.ShowDialog();
            tcs.SetResult(dialog.Result);
        });
        return tcs.Task;
    }
}

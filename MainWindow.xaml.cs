using System.Windows;
using System.Windows.Input;
using ClaudeGuardian.ViewModels;
using WpfApplication = System.Windows.Application;

namespace ClaudeGuardian;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private TrayIconHost? _tray;

    public MainWindow()
    {
        InitializeComponent();
        _viewModel = new MainViewModel
        {
            ConfirmAsync = (title, message) => ConfirmDialog.ShowAsync(this, title, message)
        };
        DataContext = _viewModel;

        Loaded += (_, _) =>
        {
            _tray = new TrayIconHost(this, _viewModel);
            _viewModel.NotifyAutoClean = msg => _tray.ShowBalloon("Claude Guardian", msg);
        };

        Closing += (_, e) =>
        {
            if (!_isExplicitExit)
            {
                e.Cancel = true;
                Hide();
            }
        };
    }

    private bool _isExplicitExit;
    public void ExitApp()
    {
        _isExplicitExit = true;
        _tray?.Dispose();
        Close();
        WpfApplication.Current.Shutdown();
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left) DragMove();
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => Hide();

    private void Close_Click(object sender, RoutedEventArgs e) => Hide();

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        var settingsWindow = new SettingsWindow(_viewModel) { Owner = this };
        settingsWindow.ShowDialog();
    }

    private void FilterAll_Click(object sender, RoutedEventArgs e) => _viewModel.Filter = FilterMode.All;
    private void FilterToday_Click(object sender, RoutedEventArgs e) => _viewModel.Filter = FilterMode.Today;
    private void FilterStale_Click(object sender, RoutedEventArgs e) => _viewModel.Filter = FilterMode.StaleOnly;

    private void ToolAll_Click(object sender, RoutedEventArgs e) => _viewModel.ToolFilter = ToolFilterMode.All;
    private void ToolClaude_Click(object sender, RoutedEventArgs e) => _viewModel.ToolFilter = ToolFilterMode.ClaudeOnly;
    private void ToolCodex_Click(object sender, RoutedEventArgs e) => _viewModel.ToolFilter = ToolFilterMode.CodexOnly;
}

using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using ClaudeGuardian.Models;
using ClaudeGuardian.ViewModels;
using ClaudeGuardian.Services;

namespace ClaudeGuardian;

public partial class SettingsWindow : Window
{
    private readonly MainViewModel _mainViewModel;
    private readonly ObservableCollection<string> _processNames;
    private bool _isInitializing = true;

    public SettingsWindow(MainViewModel mainViewModel)
    {
        InitializeComponent();
        _mainViewModel = mainViewModel;

        var s = mainViewModel.Settings;
        _processNames = new ObservableCollection<string>(s.WatchedProcessNames);
        ProcessListItems.ItemsSource = _processNames;

        PollIntervalSlider.Value = s.PollIntervalSeconds;
        StaleHoursSlider.Value = s.StaleIdleHours;
        CpuThresholdSlider.Value = s.StaleCpuDeltaThreshold;
        AutoStartToggle.IsChecked = s.AutoStartWithWindows;

        AutoCleanEnabledToggle.IsChecked = s.AutoClean.Enabled;
        AutoCleanIdleHoursSlider.Value = s.AutoClean.IdleHours;
        RequireIdleToggle.IsChecked = s.AutoClean.RequireIdle;
        AutoCleanMemSlider.Value = s.AutoClean.MemoryThresholdMb;

        AutoCleanStandbyToggle.IsChecked = s.AutoCleanStandbyList;
        StandbyIntervalSlider.Value = s.CleanStandbyIntervalMinutes;

        UpdateAllLabels();
        _isInitializing = false;
    }

    private void UpdateAllLabels()
    {
        PollIntervalLabel.Text = $"每 {(int)PollIntervalSlider.Value} 秒轮询一次";
        StaleHoursLabel.Text = $"{StaleHoursSlider.Value:0.0} 小时";
        CpuThresholdLabel.Text = $"{CpuThresholdSlider.Value:0.00}（数值越小越容易判定为闲置）";
        AutoCleanIdleHoursLabel.Text = $"{AutoCleanIdleHoursSlider.Value:0.0} 小时";
        AutoCleanMemLabel.Text = AutoCleanMemSlider.Value <= 0 ? "不启用" : $"{AutoCleanMemSlider.Value:0} MB";
        StandbyIntervalLabel.Text = $"每 {(int)StandbyIntervalSlider.Value} 分钟清理一次";
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left) DragMove();
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void AddProcess_Click(object sender, RoutedEventArgs e)
    {
        var name = NewProcessBox.Text.Trim();
        if (string.IsNullOrEmpty(name)) return;
        if (!name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name += ".exe";
        if (_processNames.Contains(name, StringComparer.OrdinalIgnoreCase)) return;

        _processNames.Add(name);
        NewProcessBox.Clear();
    }

    private void RemoveProcess_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button { Tag: string name }) return;
        if (_processNames.Count <= 1)
        {
            _ = ConfirmDialog.ShowAsync(this, "无法移除", "至少需要保留一个监听进程。", "知道了", danger: false);
            return;
        }
        _processNames.Remove(name);
    }

    private void PollIntervalSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isInitializing) return;
        UpdateAllLabels();
    }

    private void StaleHoursSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isInitializing) return;
        UpdateAllLabels();
    }

    private void CpuThresholdSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isInitializing) return;
        UpdateAllLabels();
    }

    private void AutoCleanIdleHoursSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isInitializing) return;
        UpdateAllLabels();
    }

    private void AutoCleanMemSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isInitializing) return;
        UpdateAllLabels();
    }

    private void StandbyIntervalSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isInitializing) return;
        UpdateAllLabels();
    }

    private async void CleanStandbyNow_Click(object sender, RoutedEventArgs e)
    {
        var confirmed = await ConfirmDialog.ShowAsync(this, "释放系统占用内存",
            "将弹出 Windows 管理员权限确认框。释放只会让任务管理器数字变小，不会真正增加可用内存，且之后重新打开最近用过的文件会略慢，确定继续吗？",
            "继续", danger: false);
        if (!confirmed) return;

        await _mainViewModel.CleanStandbyListAsync(silent: false);
    }

    private async void ResetDefaults_Click(object sender, RoutedEventArgs e)
    {
        var confirmed = await ConfirmDialog.ShowAsync(this, "恢复默认设置",
            "将重置所有设置为默认值（不影响已保存的窗口大小等系统状态）。", "恢复默认", danger: false);
        if (!confirmed) return;

        var defaults = new AppSettings();
        _processNames.Clear();
        foreach (var n in defaults.WatchedProcessNames) _processNames.Add(n);

        _isInitializing = true;
        PollIntervalSlider.Value = defaults.PollIntervalSeconds;
        StaleHoursSlider.Value = defaults.StaleIdleHours;
        CpuThresholdSlider.Value = defaults.StaleCpuDeltaThreshold;
        AutoStartToggle.IsChecked = defaults.AutoStartWithWindows;
        AutoCleanEnabledToggle.IsChecked = defaults.AutoClean.Enabled;
        AutoCleanIdleHoursSlider.Value = defaults.AutoClean.IdleHours;
        RequireIdleToggle.IsChecked = defaults.AutoClean.RequireIdle;
        AutoCleanMemSlider.Value = defaults.AutoClean.MemoryThresholdMb;
        AutoCleanStandbyToggle.IsChecked = defaults.AutoCleanStandbyList;
        StandbyIntervalSlider.Value = defaults.CleanStandbyIntervalMinutes;
        _isInitializing = false;
        UpdateAllLabels();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (_processNames.Count == 0)
        {
            _ = ConfirmDialog.ShowAsync(this, "无法保存", "至少需要保留一个监听进程。", "知道了", danger: false);
            return;
        }

        var updated = new AppSettings
        {
            WatchedProcessNames = _processNames.ToList(),
            PollIntervalSeconds = (int)PollIntervalSlider.Value,
            StaleIdleHours = StaleHoursSlider.Value,
            StaleCpuDeltaThreshold = CpuThresholdSlider.Value,
            AutoStartWithWindows = AutoStartToggle.IsChecked == true,
            AutoClean = new AutoCleanRule
            {
                Enabled = AutoCleanEnabledToggle.IsChecked == true,
                IdleHours = AutoCleanIdleHoursSlider.Value,
                MemoryThresholdMb = AutoCleanMemSlider.Value,
                RequireIdle = RequireIdleToggle.IsChecked == true
            },
            AutoCleanStandbyList = AutoCleanStandbyToggle.IsChecked == true,
            CleanStandbyIntervalMinutes = (int)StandbyIntervalSlider.Value
        };

        _mainViewModel.ApplySettings(updated);
        Close();
    }
}

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using ClaudeGuardian.Models;
using ClaudeGuardian.Services;
using MessageBox = System.Windows.MessageBox;

namespace ClaudeGuardian.ViewModels;

public enum FilterMode { All, StaleOnly, Today }
public enum ToolFilterMode { All, ClaudeOnly, CodexOnly }

public sealed class MainViewModel : INotifyPropertyChanged
{
    private readonly ProcessScanner _scanner = new();
    private readonly SystemMemoryService _memService = new();
    private readonly DispatcherTimer _timer;

    public ObservableCollection<ProcessInfo> Processes { get; } = new();

    private FilterMode _filter = FilterMode.All;
    public FilterMode Filter
    {
        get => _filter;
        set { if (_filter != value) { _filter = value; OnPropertyChanged(); RefreshFilterView(); } }
    }

    private ToolFilterMode _toolFilter = ToolFilterMode.All;
    public ToolFilterMode ToolFilter
    {
        get => _toolFilter;
        set { if (_toolFilter != value) { _toolFilter = value; OnPropertyChanged(); RefreshFilterView(); } }
    }

    private string _totalClaudeMemory = "0 MB";
    public string TotalClaudeMemory { get => _totalClaudeMemory; set { _totalClaudeMemory = value; OnPropertyChanged(); } }

    private string _processCount = "0";
    public string ProcessCount { get => _processCount; set { _processCount = value; OnPropertyChanged(); } }

    private string _staleCount = "0";
    public string StaleCount { get => _staleCount; set { _staleCount = value; OnPropertyChanged(); } }

    private string _systemMemorySummary = "";
    public string SystemMemorySummary { get => _systemMemorySummary; set { _systemMemorySummary = value; OnPropertyChanged(); } }

    private double _systemMemoryPercent;
    public double SystemMemoryPercent { get => _systemMemoryPercent; set { _systemMemoryPercent = value; OnPropertyChanged(); } }

    private string _vmmemSummary = "";
    public string VmmemSummary { get => _vmmemSummary; set { _vmmemSummary = value; OnPropertyChanged(); } }

    private string _lastUpdated = "";
    public string LastUpdated { get => _lastUpdated; set { _lastUpdated = value; OnPropertyChanged(); } }

    private bool _hasSelection;
    public bool HasSelection { get => _hasSelection; set { _hasSelection = value; OnPropertyChanged(); } }

    public RelayCommand RefreshCommand { get; }
    public RelayCommand SelectStaleCommand { get; }
    public RelayCommand ClearSelectionCommand { get; }
    public RelayCommand KillSelectedCommand { get; }
    public RelayCommand KillOneCommand { get; }

    private readonly List<ProcessInfo> _allProcesses = new();

    private bool _refreshInFlight;

    public MainViewModel()
    {
        RefreshCommand = new RelayCommand(async _ => await RefreshAsync());
        SelectStaleCommand = new RelayCommand(_ => SelectStale());
        ClearSelectionCommand = new RelayCommand(_ => ClearSelection());
        KillSelectedCommand = new RelayCommand(_ => KillSelected(), _ => HasSelection);
        KillOneCommand = new RelayCommand(p =>
        {
            if (p is ProcessInfo info) KillOne(info);
        });

        _ = RefreshAsync();

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        _timer.Tick += async (_, _) => await RefreshAsync();
        _timer.Start();
    }

    /// <summary>
    /// 供外部（托盘菜单等）同步触发一次刷新；内部转发到异步实现，不阻塞调用方线程。
    /// </summary>
    public void Refresh() => _ = RefreshAsync();

    public async Task RefreshAsync()
    {
        // WMI 查询 + Process 句柄读取都是阻塞式系统调用，之前直接在 DispatcherTimer.Tick（UI 线程）里同步执行，
        // 每次轮询都会冻结消息泵几十到上百毫秒——这才是"定时卡顿"的真正原因，与列表虚拟化是两回事。
        // 挪到线程池执行，只有轻量的集合合并和属性赋值留在 UI 线程。
        if (_refreshInFlight) return;
        _refreshInFlight = true;
        try
        {
            var (scanned, mem) = await Task.Run(() => (_scanner.Scan(), _memService.GetSnapshot()));

            // 按 PID 合并进已有对象而不是整批替换：新建对象会破坏 ObservableCollection 的身份识别，
            // 迫使列表在每次轮询时重建所有可见行的可视化树，滚动过程中撞上就会明显卡顿。
            var scannedByPid = scanned.ToDictionary(p => p.Pid);
            var existingByPid = _allProcesses.ToDictionary(p => p.Pid);

            foreach (var stalePid in existingByPid.Keys.Except(scannedByPid.Keys).ToList())
            {
                var stale = existingByPid[stalePid];
                _allProcesses.Remove(stale);
            }

            foreach (var fresh in scanned)
            {
                if (existingByPid.TryGetValue(fresh.Pid, out var existing))
                {
                    existing.MemoryMb = fresh.MemoryMb;
                    existing.CpuSeconds = fresh.CpuSeconds;
                    existing.CpuDeltaLastPoll = fresh.CpuDeltaLastPoll;
                }
                else
                {
                    _allProcesses.Add(fresh);
                }
            }

            RefreshFilterView();

            var totalMb = scanned.Sum(p => p.MemoryMb);
            TotalClaudeMemory = totalMb >= 1024 ? $"{totalMb / 1024:0.00} GB" : $"{totalMb:0} MB";
            ProcessCount = scanned.Count.ToString();
            StaleCount = scanned.Count(p => p.IsStaleCandidate).ToString();

            SystemMemorySummary = $"{mem.UsedGb:0.0} / {mem.TotalGb:0.0} GB";
            SystemMemoryPercent = mem.UsedPercent;
            VmmemSummary = mem.VmmemGb > 0 ? $"{mem.VmmemGb:0.0} GB" : "未运行";

            LastUpdated = $"更新于 {DateTime.Now:HH:mm:ss}";
            UpdateSelectionState();
        }
        finally
        {
            _refreshInFlight = false;
        }
    }

    private readonly HashSet<int> _subscribedPids = new();

    private void RefreshFilterView()
    {
        IEnumerable<ProcessInfo> filtered = Filter switch
        {
            FilterMode.StaleOnly => _allProcesses.Where(p => p.IsStaleCandidate),
            FilterMode.Today => _allProcesses.Where(p => p.CreatedAt.Date == DateTime.Today),
            _ => _allProcesses.AsEnumerable()
        };

        filtered = ToolFilter switch
        {
            ToolFilterMode.ClaudeOnly => filtered.Where(p => p.Tool == ToolKind.Claude),
            ToolFilterMode.CodexOnly => filtered.Where(p => p.Tool == ToolKind.Codex),
            _ => filtered
        };

        var target = filtered.OrderByDescending(p => p.Age).ToList();
        var targetPids = target.Select(p => p.Pid).ToHashSet();

        // 移除不再属于当前筛选结果的行
        for (int i = Processes.Count - 1; i >= 0; i--)
        {
            if (!targetPids.Contains(Processes[i].Pid))
            {
                _subscribedPids.Remove(Processes[i].Pid);
                Processes.RemoveAt(i);
            }
        }

        // 按目标顺序就地插入缺失的行，已存在的行保持原有对象实例（身份不变，ItemsControl 可以复用可视化树）
        for (int i = 0; i < target.Count; i++)
        {
            var p = target[i];
            if (i >= Processes.Count || Processes[i].Pid != p.Pid)
            {
                if (_subscribedPids.Add(p.Pid))
                {
                    p.PropertyChanged += OnProcessPropertyChanged;
                }
                Processes.Insert(i, p);
            }
        }
    }

    private void OnProcessPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ProcessInfo.IsSelected)) UpdateSelectionState();
    }

    private void SelectStale()
    {
        foreach (var p in Processes)
        {
            p.IsSelected = p.IsStaleCandidate;
        }
        UpdateSelectionState();
    }

    private void ClearSelection()
    {
        foreach (var p in Processes) p.IsSelected = false;
        UpdateSelectionState();
    }

    private void UpdateSelectionState() => HasSelection = Processes.Any(p => p.IsSelected);

    private void KillSelected()
    {
        var targets = Processes.Where(p => p.IsSelected).ToList();
        if (targets.Count == 0) return;

        var result = MessageBox.Show(
            $"确定要终止选中的 {targets.Count} 个进程吗？\n将释放约 {targets.Sum(t => t.MemoryMb) / 1024:0.00} GB 内存。",
            "确认清理",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes) return;

        foreach (var t in targets)
        {
            ProcessScanner.KillProcess(t.Pid);
        }
        Refresh();
    }

    private void KillOne(ProcessInfo info)
    {
        var result = MessageBox.Show(
            $"终止进程 PID {info.Pid}（创建于 {info.CreatedAt:MM-dd HH:mm}）？",
            "确认终止",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes) return;

        ProcessScanner.KillProcess(info.Pid);
        Refresh();
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

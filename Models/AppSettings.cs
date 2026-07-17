namespace ClaudeGuardian.Models;

/// <summary>一条自动清理规则：满足条件的进程会在后台定时自动终止，无需人工确认。</summary>
public sealed class AutoCleanRule
{
    public bool Enabled { get; set; }
    /// <summary>闲置超过该小时数才纳入候选（结合 CpuIdleThreshold 判断是否闲置）</summary>
    public double IdleHours { get; set; } = 12;
    /// <summary>单进程内存超过该 MB 数也纳入候选（0 表示不启用内存条件）</summary>
    public double MemoryThresholdMb { get; set; } = 0;
    /// <summary>是否只清理"疑似僵尸"（闲置+超龄），关闭则内存条件单独也能触发清理</summary>
    public bool RequireIdle { get; set; } = true;
}

/// <summary>应用全部可配置项，序列化为 JSON 持久化到用户目录。</summary>
public sealed class AppSettings
{
    /// <summary>监听的进程名列表（含 .exe 后缀），默认 claude.exe / codex.exe</summary>
    public List<string> WatchedProcessNames { get; set; } = new() { "claude.exe", "codex.exe" };

    /// <summary>轮询间隔（秒），范围建议 3~60</summary>
    public int PollIntervalSeconds { get; set; } = 5;

    /// <summary>疑似僵尸判定：闲置超过该小时数</summary>
    public double StaleIdleHours { get; set; } = 12;

    /// <summary>疑似僵尸判定：CPU 增量低于该值（次/秒）视为闲置</summary>
    public double StaleCpuDeltaThreshold { get; set; } = 0.05;

    /// <summary>是否随 Windows 启动自动运行</summary>
    public bool AutoStartWithWindows { get; set; }

    /// <summary>自动清理规则：后台定时按条件自动终止进程，无需人工点击</summary>
    public AutoCleanRule AutoClean { get; set; } = new();

    /// <summary>
    /// 是否定时自动清空 Windows 待机内存列表（Standby List）。
    /// 注意：这只是让任务管理器数字变小，不会真正增加可用内存上限，
    /// 清空后重新打开最近用过的文件/程序会因为缓存丢失而略慢。默认关闭。
    /// </summary>
    public bool AutoCleanStandbyList { get; set; }

    /// <summary>自动清缓存的间隔（分钟）</summary>
    public int CleanStandbyIntervalMinutes { get; set; } = 5;
}

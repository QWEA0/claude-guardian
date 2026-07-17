using System.Diagnostics;
using System.Management;
using System.Text.RegularExpressions;
using ClaudeGuardian.Models;

namespace ClaudeGuardian.Services;

/// <summary>
/// 通过 WMI 一次性拉取用户配置的目标进程快照，并解析父进程名称用于来源分类。
/// 用 WMI 而非逐个 Process.GetProcessById 是因为需要 CommandLine 和 ParentProcessId，
/// 这两者 System.Diagnostics.Process 拿不到，只能查 Win32_Process。
/// </summary>
public sealed class ProcessScanner
{
    private static readonly Regex VersionRegex = new(@"claude-code-(\d+\.\d+\.\d+)", RegexOptions.Compiled);
    private readonly Dictionary<int, (double cpu, DateTime at)> _lastCpuSample = new();

    private static string EscapeWql(string s) => s.Replace("'", "''");

    public IReadOnlyList<ProcessInfo> Scan(IReadOnlyCollection<string> watchedProcessNames)
    {
        var results = new List<ProcessInfo>();
        var now = DateTime.Now;

        if (watchedProcessNames.Count == 0) return results;

        // 一次性拉取所有进程的 Pid->Name 映射，用于解析父进程名称（父进程可能已退出，查不到也没关系）
        var pidToName = new Dictionary<int, string>();
        using (var allSearcher = new ManagementObjectSearcher("SELECT ProcessId, Name FROM Win32_Process"))
        using (var allCollection = allSearcher.Get())
        {
            foreach (ManagementObject mo in allCollection)
            {
                try
                {
                    pidToName[Convert.ToInt32(mo["ProcessId"])] = (string)mo["Name"];
                }
                catch { /* 忽略单条读取失败 */ }
            }
        }

        var nameFilter = string.Join(" OR ", watchedProcessNames.Select(n => $"Name='{EscapeWql(n)}'"));
        using var searcher = new ManagementObjectSearcher(
            "SELECT ProcessId, ParentProcessId, Name, CreationDate, CommandLine " +
            $"FROM Win32_Process WHERE {nameFilter}");

        using var collection = searcher.Get();

        foreach (ManagementObject mo in collection)
        {
            try
            {
                var pid = Convert.ToInt32(mo["ProcessId"]);
                var name = (string)mo["Name"];
                var cmdLine = mo["CommandLine"] as string ?? string.Empty;
                var parentPid = mo["ParentProcessId"] is null ? 0 : Convert.ToInt32(mo["ParentProcessId"]);
                var creationRaw = mo["CreationDate"] as string;
                var createdAt = creationRaw is null
                    ? now
                    : ManagementDateTimeConverter.ToDateTime(creationRaw);

                var tool = name.Equals("codex.exe", StringComparison.OrdinalIgnoreCase) ? ToolKind.Codex : ToolKind.Claude;

                double memMb = 0, cpuSeconds = 0;
                try
                {
                    using var proc = Process.GetProcessById(pid);
                    memMb = proc.WorkingSet64 / 1024.0 / 1024.0;
                    cpuSeconds = proc.TotalProcessorTime.TotalSeconds;
                }
                catch (ArgumentException)
                {
                    continue; // 进程已退出
                }

                var versionMatch = VersionRegex.Match(cmdLine);
                var version = versionMatch.Success ? versionMatch.Groups[1].Value : "未知";

                pidToName.TryGetValue(parentPid, out var parentName);
                var source = parentName switch
                {
                    "Code.exe" => SourceKind.VsCodePlugin,
                    "node_repl.exe" or "node.exe" => SourceKind.GatewayAgent,
                    _ => SourceKind.Other
                };

                var info = new ProcessInfo
                {
                    Pid = pid,
                    ParentPid = parentPid,
                    Name = name,
                    Tool = tool,
                    Source = source,
                    ParentName = parentName ?? "已退出(孤儿)",
                    CreatedAt = createdAt,
                    PluginVersion = version,
                    CommandLineShort = Truncate(cmdLine, 140),
                    MemoryMb = memMb,
                    CpuSeconds = cpuSeconds,
                };

                if (_lastCpuSample.TryGetValue(pid, out var prev))
                {
                    var elapsedReal = (now - prev.at).TotalSeconds;
                    var cpuDelta = cpuSeconds - prev.cpu;
                    info.CpuDeltaLastPoll = elapsedReal > 0 ? cpuDelta / elapsedReal : 0;
                }
                else
                {
                    info.CpuDeltaLastPoll = 999; // 首次采样，不计入闲置判断
                }
                _lastCpuSample[pid] = (cpuSeconds, now);

                results.Add(info);
            }
            catch
            {
                // 单个进程读取失败不影响整体扫描
            }
        }

        // 清理已退出进程的采样缓存，防止内存缓慢增长
        var alivePids = results.Select(r => r.Pid).ToHashSet();
        foreach (var staleKey in _lastCpuSample.Keys.Where(k => !alivePids.Contains(k)).ToList())
        {
            _lastCpuSample.Remove(staleKey);
        }

        return results.OrderBy(r => r.CreatedAt).ToList();
    }

    private static string Truncate(string s, int max) =>
        s.Length <= max ? s : s[..max] + "…";

    public static bool KillProcess(int pid)
    {
        try
        {
            using var proc = Process.GetProcessById(pid);
            proc.Kill();
            return true;
        }
        catch
        {
            return false;
        }
    }
}

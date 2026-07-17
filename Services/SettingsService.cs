using System.IO;
using System.Text.Json;
using ClaudeGuardian.Models;

namespace ClaudeGuardian.Services;

/// <summary>加载/保存 AppSettings 到 %AppData%\ClaudeGuardian\settings.json。</summary>
public sealed class SettingsService
{
    private static readonly string SettingsDir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ClaudeGuardian");

    private static readonly string SettingsPath = Path.Combine(SettingsDir, "settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                if (loaded is not null) return Sanitize(loaded);
            }
        }
        catch
        {
            // 配置文件损坏时回退到默认值，不影响启动
        }

        return new AppSettings();
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(SettingsDir);
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(SettingsPath, json);
    }

    private static AppSettings Sanitize(AppSettings s)
    {
        if (s.WatchedProcessNames.Count == 0) s.WatchedProcessNames = new List<string> { "claude.exe", "codex.exe" };
        s.PollIntervalSeconds = Math.Clamp(s.PollIntervalSeconds, 3, 60);
        s.StaleIdleHours = Math.Max(0.5, s.StaleIdleHours);
        s.StaleCpuDeltaThreshold = Math.Max(0, s.StaleCpuDeltaThreshold);
        s.AutoClean.IdleHours = Math.Max(0.5, s.AutoClean.IdleHours);
        s.AutoClean.MemoryThresholdMb = Math.Max(0, s.AutoClean.MemoryThresholdMb);
        s.CleanStandbyIntervalMinutes = Math.Clamp(s.CleanStandbyIntervalMinutes, 1, 180);
        return s;
    }
}

using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ClaudeGuardian.Services;

/// <summary>
/// 清空 Windows 待机内存列表（Standby List）。
/// 注意：Standby List 本质是系统主动做的文件缓存，属于"可立即回收的空闲内存"，
/// 清空它不会真正增加可用内存上限，只会让任务管理器数字短暂变小；
/// 副作用是之后重新打开最近用过的文件/程序会因为缓存丢失而略慢。
/// 纯粹为满足"看数字"的需求而做，不建议依赖它解决真正的内存不足问题。
/// </summary>
public static class StandbyListCleaner
{
    private const string CleanStandbyArg = "--clean-standby";

    [DllImport("ntdll.dll")]
    private static extern int NtSetSystemInformation(int infoClass, IntPtr info, int length);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool OpenProcessToken(IntPtr processHandle, uint desiredAccess, out IntPtr tokenHandle);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool LookupPrivilegeValue(string? lpSystemName, string lpName, out LUID lpLuid);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool AdjustTokenPrivileges(IntPtr tokenHandle, bool disableAllPrivileges,
        ref TOKEN_PRIVILEGES newState, uint bufferLength, IntPtr previousState, IntPtr returnLength);

    [StructLayout(LayoutKind.Sequential)]
    private struct LUID
    {
        public uint LowPart;
        public int HighPart;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct TOKEN_PRIVILEGES
    {
        public uint PrivilegeCount;
        public LUID Luid;
        public uint Attributes;
    }

    private const uint TOKEN_ADJUST_PRIVILEGES = 0x0020;
    private const uint TOKEN_QUERY = 0x0008;
    private const uint SE_PRIVILEGE_ENABLED = 0x0002;
    private const int SystemMemoryListInformation = 80;
    private const int MemoryPurgeStandbyList = 4;

    /// <summary>
    /// 供带参数 --clean-standby 启动的高权限子进程调用：赋予自身 SeProfileSingleProcessPrivilege 后清空待机列表。
    /// 必须已经是管理员进程，否则 NtSetSystemInformation 会失败。
    /// </summary>
    public static bool CleanNow()
    {
        if (!EnablePrivilege("SeProfileSingleProcessPrivilege")) return false;

        var handle = Marshal.AllocHGlobal(sizeof(int));
        try
        {
            Marshal.WriteInt32(handle, MemoryPurgeStandbyList);
            var result = NtSetSystemInformation(SystemMemoryListInformation, handle, sizeof(int));
            return result == 0;
        }
        finally
        {
            Marshal.FreeHGlobal(handle);
        }
    }

    private static bool EnablePrivilege(string privilegeName)
    {
        if (!OpenProcessToken(Process.GetCurrentProcess().Handle, TOKEN_ADJUST_PRIVILEGES | TOKEN_QUERY, out var tokenHandle))
            return false;

        try
        {
            if (!LookupPrivilegeValue(null, privilegeName, out var luid)) return false;

            var privileges = new TOKEN_PRIVILEGES
            {
                PrivilegeCount = 1,
                Luid = luid,
                Attributes = SE_PRIVILEGE_ENABLED
            };

            return AdjustTokenPrivileges(tokenHandle, false, ref privileges, 0, IntPtr.Zero, IntPtr.Zero);
        }
        finally
        {
            NativeMethods.CloseHandle(tokenHandle);
        }
    }

    /// <summary>
    /// 供主程序（普通权限）调用：以管理员身份拉起自身的一个临时子进程，只做一次清理就退出，
    /// 主程序全程保持普通权限，不需要整体以管理员运行。
    /// </summary>
    public static async Task<bool> CleanViaElevatedChildAsync()
    {
        var exePath = Environment.ProcessPath;
        if (string.IsNullOrEmpty(exePath)) return false;

        var psi = new ProcessStartInfo
        {
            FileName = exePath,
            Arguments = CleanStandbyArg,
            UseShellExecute = true,
            Verb = "runas",
            WindowStyle = ProcessWindowStyle.Hidden
        };

        try
        {
            using var proc = Process.Start(psi);
            if (proc is null) return false;
            await proc.WaitForExitAsync();
            return proc.ExitCode == 0;
        }
        catch (Win32Exception ex)
        {
            // Win32Exception 常见于用户在 UAC 弹窗里点了"取消"（错误码 1223）
            LastError = ex.Message;
            return false;
        }
        catch (Exception ex)
        {
            LastError = ex.ToString();
            return false;
        }
    }

    /// <summary>最近一次 CleanViaElevatedChildAsync 失败的原因，供调试/日志使用。</summary>
    public static string? LastError { get; private set; }

    public static bool IsCleanStandbyArg(string[] args) =>
        args.Length > 0 && args[0].Equals(CleanStandbyArg, StringComparison.OrdinalIgnoreCase);
}

file static class NativeMethods
{
    [DllImport("kernel32.dll")]
    public static extern bool CloseHandle(IntPtr handle);
}

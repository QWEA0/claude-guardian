using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ClaudeGuardian.Services;

public readonly record struct SystemMemorySnapshot(
    double TotalGb, double UsedGb, double AvailableGb, double UsedPercent, double VmmemGb);

public sealed class SystemMemoryService
{
    [StructLayout(LayoutKind.Sequential)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

    public SystemMemorySnapshot GetSnapshot()
    {
        var status = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
        GlobalMemoryStatusEx(ref status);

        double totalGb = status.ullTotalPhys / 1024.0 / 1024.0 / 1024.0;
        double availGb = status.ullAvailPhys / 1024.0 / 1024.0 / 1024.0;
        double usedGb = totalGb - availGb;

        double vmmemGb = 0;
        try
        {
            foreach (var p in Process.GetProcessesByName("vmmem"))
            {
                vmmemGb += p.WorkingSet64 / 1024.0 / 1024.0 / 1024.0;
                p.Dispose();
            }
            if (vmmemGb == 0)
            {
                foreach (var p in Process.GetProcessesByName("Vmmem"))
                {
                    vmmemGb += p.WorkingSet64 / 1024.0 / 1024.0 / 1024.0;
                    p.Dispose();
                }
            }
        }
        catch { /* vmmem 可能不存在（未启用 WSL2） */ }

        return new SystemMemorySnapshot(totalGb, usedGb, availGb, status.dwMemoryLoad, vmmemGb);
    }
}

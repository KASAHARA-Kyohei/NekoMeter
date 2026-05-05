using System.Runtime.InteropServices;
using Microsoft.VisualBasic.Devices;
using NekoMeter.Models;

namespace NekoMeter;

public sealed class SystemMonitorService : IDisposable
{
    private readonly ComputerInfo _computerInfo = new();
    private CpuTimes? _previousCpuTimes;
    private bool _disposed;

    public SystemStatus GetCurrentStatus()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var cpuUsagePercent = TryGetCpuUsagePercent();
        var (usedMemoryGb, totalMemoryGb, memoryUsagePercent) = TryGetMemoryStatus();

        return SystemStatus.Create(cpuUsagePercent, usedMemoryGb, totalMemoryGb, memoryUsagePercent);
    }

    public void Dispose()
    {
        _disposed = true;
        _previousCpuTimes = null;
    }

    private int? TryGetCpuUsagePercent()
    {
        try
        {
            if (!GetSystemTimes(out var idleTime, out var kernelTime, out var userTime))
            {
                return null;
            }

            var currentCpuTimes = new CpuTimes(
                ToUInt64(idleTime),
                ToUInt64(kernelTime),
                ToUInt64(userTime));

            if (_previousCpuTimes is null)
            {
                _previousCpuTimes = currentCpuTimes;
                return null;
            }

            var idleDelta = currentCpuTimes.Idle - _previousCpuTimes.Value.Idle;
            var kernelDelta = currentCpuTimes.Kernel - _previousCpuTimes.Value.Kernel;
            var userDelta = currentCpuTimes.User - _previousCpuTimes.Value.User;
            _previousCpuTimes = currentCpuTimes;

            var totalDelta = kernelDelta + userDelta;
            if (totalDelta == 0)
            {
                return null;
            }

            var busyDelta = totalDelta > idleDelta ? totalDelta - idleDelta : 0;
            var usagePercent = (int)Math.Round(busyDelta * 100d / totalDelta, MidpointRounding.AwayFromZero);

            return Math.Clamp(usagePercent, 0, 100);
        }
        catch
        {
            return null;
        }
    }

    private (double? UsedMemoryGb, double? TotalMemoryGb, int? UsagePercent) TryGetMemoryStatus()
    {
        try
        {
            var totalPhysicalMemory = _computerInfo.TotalPhysicalMemory;
            var availablePhysicalMemory = _computerInfo.AvailablePhysicalMemory;

            if (totalPhysicalMemory == 0)
            {
                return (null, null, null);
            }

            var usedPhysicalMemory = totalPhysicalMemory > availablePhysicalMemory
                ? totalPhysicalMemory - availablePhysicalMemory
                : 0UL;

            var usedMemoryGb = BytesToGigabytes(usedPhysicalMemory);
            var totalMemoryGb = BytesToGigabytes(totalPhysicalMemory);
            var usagePercent = (int)Math.Round(
                usedPhysicalMemory * 100d / totalPhysicalMemory,
                MidpointRounding.AwayFromZero);

            return (usedMemoryGb, totalMemoryGb, Math.Clamp(usagePercent, 0, 100));
        }
        catch
        {
            return (null, null, null);
        }
    }

    private static double BytesToGigabytes(ulong bytes)
    {
        return bytes / 1024d / 1024d / 1024d;
    }

    private static ulong ToUInt64(FileTime fileTime)
    {
        return ((ulong)fileTime.DwHighDateTime << 32) | fileTime.DwLowDateTime;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemTimes(
        out FileTime idleTime,
        out FileTime kernelTime,
        out FileTime userTime);

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct FileTime
    {
        public uint DwLowDateTime { get; init; }

        public uint DwHighDateTime { get; init; }
    }

    private readonly record struct CpuTimes(ulong Idle, ulong Kernel, ulong User);
}

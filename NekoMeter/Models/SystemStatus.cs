namespace NekoMeter.Models;

public sealed class SystemStatus
{
    public int? CpuUsagePercent { get; init; }

    public string CpuEmoji { get; init; } = "🐱";

    public string CpuStateText { get; init; } = "計測中";

    public double? UsedMemoryGb { get; init; }

    public double? TotalMemoryGb { get; init; }

    public int? MemoryUsagePercent { get; init; }

    public string MemoryEmoji { get; init; } = "🐱";

    public string MemoryStateText { get; init; } = "取得中";

    public bool IsCpuWarm => CpuUsagePercent is >= 40 and < 80;

    public bool IsCpuHot => CpuUsagePercent is >= 80;

    public bool IsMemoryWarm => MemoryUsagePercent is >= 50 and < 80;

    public bool IsMemoryHot => MemoryUsagePercent is >= 80;

    public bool IsAnyWarm => IsCpuWarm || IsMemoryWarm;

    public bool IsAnyHot => IsCpuHot || IsMemoryHot;

    public string CpuTrayText => CpuUsagePercent is int cpuPercent
        ? $"CPU: {cpuPercent}% {CpuEmoji} {CpuStateText}"
        : "CPU: --%";

    public string MemoryTrayText => UsedMemoryGb is double usedMemoryGb
        && TotalMemoryGb is double totalMemoryGb
        && MemoryUsagePercent is int memoryPercent
            ? $"MEM: {usedMemoryGb:F1} / {totalMemoryGb:F1} GB {memoryPercent}% {MemoryEmoji} {MemoryStateText}"
            : "MEM: -- / -- GB --%";

    public string TrayToolTipText => $"{CpuTrayText}{Environment.NewLine}{MemoryTrayText}";

    public string CpuOverlayText => CpuUsagePercent is int cpuPercent
        ? $"{CpuEmoji} CPU {cpuPercent}% {CpuStateText}"
        : "🐱 CPU --% 計測中";

    public string MemoryOverlayText => UsedMemoryGb is double usedMemoryGb
        && TotalMemoryGb is double totalMemoryGb
        && MemoryUsagePercent is int memoryPercent
            ? $"{MemoryEmoji} MEM {usedMemoryGb:F1} / {totalMemoryGb:F1} GB {memoryPercent}% {MemoryStateText}"
            : "😺 MEM -- / -- GB --% 取得中";

    public static SystemStatus Create(
        int? cpuUsagePercent,
        double? usedMemoryGb,
        double? totalMemoryGb,
        int? memoryUsagePercent)
    {
        var (cpuEmoji, cpuStateText) = ResolveCpuState(cpuUsagePercent);
        var (memoryEmoji, memoryStateText) = ResolveMemoryState(memoryUsagePercent);

        return new SystemStatus
        {
            CpuUsagePercent = cpuUsagePercent,
            CpuEmoji = cpuEmoji,
            CpuStateText = cpuStateText,
            UsedMemoryGb = usedMemoryGb,
            TotalMemoryGb = totalMemoryGb,
            MemoryUsagePercent = memoryUsagePercent,
            MemoryEmoji = memoryEmoji,
            MemoryStateText = memoryStateText
        };
    }

    private static (string Emoji, string Text) ResolveCpuState(int? cpuUsagePercent)
    {
        if (!cpuUsagePercent.HasValue)
        {
            return ("🐱", "計測中");
        }

        return cpuUsagePercent.Value switch
        {
            <= 39 => ("🐱", "すやすや"),
            <= 79 => ("😺", "作業中"),
            _ => ("🙀", "あつい！")
        };
    }

    private static (string Emoji, string Text) ResolveMemoryState(int? memoryUsagePercent)
    {
        if (!memoryUsagePercent.HasValue)
        {
            return ("😺", "取得中");
        }

        return memoryUsagePercent.Value switch
        {
            <= 49 => ("🐱", "余裕あり"),
            <= 79 => ("😺", "そこそこ使用中"),
            _ => ("🙀", "メモリが苦しい")
        };
    }
}

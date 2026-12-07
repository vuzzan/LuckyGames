using LuckyGames.Core.Matching;

namespace LuckyGames.Core.Models;

public sealed class MonitoredGame
{
    public string Id { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string ProcessName { get; set; } = "";
    public string? ExePath { get; set; }

    public MonitoredGame Clone() => new()
    {
        Id = Id,
        DisplayName = DisplayName,
        ProcessName = ProcessName,
        ExePath = ExePath
    };

    public static MonitoredGame FromExecutable(string exePath)
    {
        var fileName = Path.GetFileNameWithoutExtension(exePath);
        if (string.IsNullOrWhiteSpace(fileName))
            fileName = Path.GetFileName(exePath);

        return new MonitoredGame
        {
            Id = Guid.NewGuid().ToString("N"),
            DisplayName = fileName,
            ProcessName = fileName,
            ExePath = exePath
        };
    }

    public static MonitoredGame FromProcess(string processName, string? exePath)
    {
        var display = string.IsNullOrWhiteSpace(exePath)
            ? processName
            : Path.GetFileNameWithoutExtension(exePath);
        if (string.IsNullOrWhiteSpace(display))
            display = processName;

        return new MonitoredGame
        {
            Id = Guid.NewGuid().ToString("N"),
            DisplayName = display,
            ProcessName = processName,
            ExePath = string.IsNullOrWhiteSpace(exePath) ? null : exePath
        };
    }

    public bool IsSameTarget(MonitoredGame other)
    {
        if (!string.IsNullOrWhiteSpace(ExePath) && !string.IsNullOrWhiteSpace(other.ExePath))
            return GameMatcher.PathsEqual(ExePath, other.ExePath);

        return string.Equals(ProcessName, other.ProcessName, StringComparison.OrdinalIgnoreCase);
    }
}

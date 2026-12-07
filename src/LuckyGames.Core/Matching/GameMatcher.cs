using LuckyGames.Core.Models;

namespace LuckyGames.Core.Matching;

public static class GameMatcher
{
    public static bool Matches(MonitoredGame game, string? processName, string? exePath)
    {
        if (!string.IsNullOrWhiteSpace(game.ExePath) && !string.IsNullOrWhiteSpace(exePath))
            return PathsEqual(game.ExePath, exePath);

        if (string.IsNullOrWhiteSpace(game.ProcessName) || string.IsNullOrWhiteSpace(processName))
            return false;

        return string.Equals(game.ProcessName, processName, StringComparison.OrdinalIgnoreCase);
    }

    public static IReadOnlyList<string> RunningIds(
        IEnumerable<MonitoredGame> games,
        IEnumerable<ProcessSnapshot> processes,
        int selfPid)
    {
        var running = new List<string>();
        foreach (var game in games)
        {
            foreach (var process in processes)
            {
                if (process.Pid == selfPid)
                    continue;
                if (!Matches(game, process.ProcessName, process.ExePath))
                    continue;
                running.Add(game.Id);
                break;
            }
        }

        return running;
    }

    public static bool PathsEqual(string left, string right)
    {
        var a = left.Replace('\\', '/').TrimEnd('/');
        var b = right.Replace('\\', '/').TrimEnd('/');
        return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}

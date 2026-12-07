using LuckyGames.Core.Models;

namespace LuckyGames.Core.Monitoring;

public interface IProcessMonitor
{
    IReadOnlyList<ProcessSnapshot> Snapshot();

    string? TryGetExePath(int pid);

    int CloseMatching(IReadOnlyList<MonitoredGame> games);
}

namespace LuckyGames.Core.Models;

public sealed record SessionSnapshot(
    bool HasPin,
    bool StartWithSystem,
    int DailyLimitMinutes,
    int BonusMinutes,
    int UsedSeconds,
    int RemainingSeconds,
    bool AnyGameRunning,
    bool OutOfTime,
    int ClosedCount,
    IReadOnlyList<string> RunningGameIds,
    IReadOnlyList<MonitoredGame> Games,
    bool ScheduleClosed = false,
    ScheduleState Schedule = ScheduleState.Off,
    string ScheduleNote = "")
{
    public bool PlayIsBlocked => OutOfTime || ScheduleClosed;
}

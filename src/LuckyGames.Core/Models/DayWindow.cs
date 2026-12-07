namespace LuckyGames.Core.Models;

public enum ScheduleState
{
    Off,
    Open,
    BeforeWindow,
    BetweenWindows,
    AfterWindow,
    DayClosed
}

public sealed class DayWindow
{
    public DayOfWeek Day { get; set; }
    public bool Enabled { get; set; }
    public int StartMinutes { get; set; }
    public int EndMinutes { get; set; }
    public bool SecondEnabled { get; set; }
    public int SecondStartMinutes { get; set; }
    public int SecondEndMinutes { get; set; }

    public DayWindow Clone() => new()
    {
        Day = Day,
        Enabled = Enabled,
        StartMinutes = StartMinutes,
        EndMinutes = EndMinutes,
        SecondEnabled = SecondEnabled,
        SecondStartMinutes = SecondStartMinutes,
        SecondEndMinutes = SecondEndMinutes
    };
}

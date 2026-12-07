namespace LuckyGames.Core.Models;

public sealed class UsageState
{
    public string Date { get; set; } = "";
    public int UsedSeconds { get; set; }
    public int BonusMinutes { get; set; }
    public string? BonusDate { get; set; }

    public UsageState Clone() => new()
    {
        Date = Date,
        UsedSeconds = UsedSeconds,
        BonusMinutes = BonusMinutes,
        BonusDate = BonusDate
    };
}

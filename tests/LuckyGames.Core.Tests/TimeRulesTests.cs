using LuckyGames.Core.Models;
using LuckyGames.Core.Time;

namespace LuckyGames.Core.Tests;

public class TimeRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 6);

    [Fact]
    public void AddPlayed_StopsAtAllowance()
    {
        var usage = new UsageState { Date = "2026-12-06", UsedSeconds = 50 };
        var next = TimeRules.AddPlayed(usage, 30, 60);
        Assert.Equal(60, next.UsedSeconds);
        Assert.True(TimeRules.IsOutOfTime(next.UsedSeconds, 60));
        Assert.Equal(0, TimeRules.RemainingSeconds(next.UsedSeconds, 60));
    }

    [Fact]
    public void Normalize_ResetsUsageOnNewDay()
    {
        var usage = new UsageState
        {
            Date = "2026-12-05",
            UsedSeconds = 400,
            BonusMinutes = 20,
            BonusDate = "2026-12-05"
        };

        var next = TimeRules.Normalize(usage, Today);
        Assert.Equal("2026-12-06", next.Date);
        Assert.Equal(0, next.UsedSeconds);
        Assert.Equal(0, next.BonusMinutes);
        Assert.Null(next.BonusDate);
    }

    [Fact]
    public void Normalize_DropsBonusFromAnotherDay()
    {
        var usage = new UsageState
        {
            Date = "2026-12-06",
            UsedSeconds = 15,
            BonusMinutes = 30,
            BonusDate = "2026-12-05"
        };

        var next = TimeRules.Normalize(usage, Today);
        Assert.Equal(15, next.UsedSeconds);
        Assert.Equal(0, next.BonusMinutes);
    }

    [Fact]
    public void AddBonus_AppliesOnlyForToday()
    {
        var usage = new UsageState { Date = "2026-12-05", UsedSeconds = 90, BonusMinutes = 5, BonusDate = "2026-12-05" };
        var next = TimeRules.AddBonus(usage, Today, 15);
        Assert.Equal(0, next.UsedSeconds);
        Assert.Equal(15, next.BonusMinutes);
        Assert.Equal("2026-12-06", next.BonusDate);
        Assert.Equal(75 * 60, TimeRules.AllowanceSeconds(60, next.BonusMinutes));
    }

    [Fact]
    public void FormatClock_UsesHoursAfterSixtyMinutes()
    {
        Assert.Equal("59:59", TimeRules.FormatClock(3599));
        Assert.Equal("01:00:00", TimeRules.FormatClock(3600));
    }
}

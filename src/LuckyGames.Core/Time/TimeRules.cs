using System.Globalization;
using LuckyGames.Core.Models;

namespace LuckyGames.Core.Time;

public static class TimeRules
{
    public static string DayKey(DateOnly day) =>
        day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static UsageState Normalize(UsageState usage, DateOnly today)
    {
        var key = DayKey(today);
        if (!string.Equals(usage.Date, key, StringComparison.Ordinal))
            return new UsageState { Date = key };

        var copy = usage.Clone();
        if (!string.Equals(copy.BonusDate, key, StringComparison.Ordinal))
        {
            copy.BonusMinutes = 0;
            copy.BonusDate = null;
        }

        return copy;
    }

    public static int AllowanceSeconds(int dailyLimitMinutes, int bonusMinutes)
    {
        var minutes = Math.Max(0, dailyLimitMinutes) + Math.Max(0, bonusMinutes);
        return minutes * 60;
    }

    public static bool IsOutOfTime(int usedSeconds, int allowanceSeconds) =>
        usedSeconds >= allowanceSeconds;

    public static int RemainingSeconds(int usedSeconds, int allowanceSeconds) =>
        Math.Max(0, allowanceSeconds - usedSeconds);

    public static UsageState AddPlayed(UsageState usage, int seconds, int allowanceSeconds)
    {
        var copy = usage.Clone();
        if (seconds <= 0)
            return copy;

        var used = copy.UsedSeconds + seconds;
        if (used > allowanceSeconds)
            used = allowanceSeconds;
        copy.UsedSeconds = Math.Max(0, used);
        return copy;
    }

    public static UsageState AddBonus(UsageState usage, DateOnly today, int minutes)
    {
        var current = Normalize(usage, today);
        if (minutes <= 0)
            return current;

        var total = Math.Min(current.BonusMinutes + minutes, 24 * 60);
        current.BonusMinutes = total;
        current.BonusDate = total > 0 ? DayKey(today) : null;
        return current;
    }

    public static string FormatClock(int totalSeconds)
    {
        if (totalSeconds < 0)
            totalSeconds = 0;

        var time = TimeSpan.FromSeconds(totalSeconds);
        return time.TotalHours >= 1
            ? $"{(int)time.TotalHours:00}:{time.Minutes:00}:{time.Seconds:00}"
            : $"{time.Minutes:00}:{time.Seconds:00}";
    }
}

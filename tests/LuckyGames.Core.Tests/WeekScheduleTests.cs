using LuckyGames.Core.Models;
using LuckyGames.Core.Time;

namespace LuckyGames.Core.Tests;

public class WeekScheduleTests
{
    [Fact]
    public void Evaluate_IsClosedBeforeAndAfterTheWindow()
    {
        var week = new[]
        {
            new DayWindow { Day = DayOfWeek.Sunday, Enabled = true, StartMinutes = 15 * 60, EndMinutes = 18 * 60 }
        };

        var before = WeekSchedule.Evaluate(true, week, new DateTime(2026, 12, 6, 14, 59, 0));
        var inside = WeekSchedule.Evaluate(true, week, new DateTime(2026, 12, 6, 15, 0, 0));
        var after = WeekSchedule.Evaluate(true, week, new DateTime(2026, 12, 6, 18, 0, 0));
        var off = WeekSchedule.Evaluate(false, week, new DateTime(2026, 12, 6, 12, 0, 0));

        Assert.Equal(ScheduleState.BeforeWindow, before.State);
        Assert.Contains("15:00", before.Note, StringComparison.Ordinal);
        Assert.Equal(ScheduleState.Open, inside.State);
        Assert.Equal(ScheduleState.AfterWindow, after.State);
        Assert.Equal(ScheduleState.Off, off.State);
        Assert.Equal("", off.Note);
    }

    [Fact]
    public void Evaluate_SecondWindowOpensOnlyInsideEitherRange()
    {
        var week = new[]
        {
            new DayWindow
            {
                Day = DayOfWeek.Sunday,
                Enabled = true,
                StartMinutes = 8 * 60,
                EndMinutes = 11 * 60,
                SecondEnabled = true,
                SecondStartMinutes = 14 * 60,
                SecondEndMinutes = 17 * 60
            }
        };

        var morning = WeekSchedule.Evaluate(true, week, new DateTime(2026, 12, 6, 9, 0, 0));
        var gap = WeekSchedule.Evaluate(true, week, new DateTime(2026, 12, 6, 12, 30, 0));
        var afternoon = WeekSchedule.Evaluate(true, week, new DateTime(2026, 12, 6, 15, 0, 0));

        Assert.Equal(ScheduleState.Open, morning.State);
        Assert.Equal(ScheduleState.BetweenWindows, gap.State);
        Assert.True(gap.BlocksPlay);
        Assert.Contains("08:00", gap.Note, StringComparison.Ordinal);
        Assert.Contains("14:00", gap.Note, StringComparison.Ordinal);
        Assert.Equal(ScheduleState.Open, afternoon.State);
    }

    [Fact]
    public void Evaluate_DisabledDayIsClosedAllDay()
    {
        var week = new[]
        {
            new DayWindow { Day = DayOfWeek.Sunday, Enabled = false, StartMinutes = 8 * 60, EndMinutes = 20 * 60 }
        };

        var result = WeekSchedule.Evaluate(true, week, new DateTime(2026, 12, 6, 10, 0, 0));

        Assert.Equal(ScheduleState.DayClosed, result.State);
        Assert.True(result.BlocksPlay);
    }

    [Theory]
    [InlineData("8:05", false, 8 * 60 + 5)]
    [InlineData("24:00", true, 24 * 60)]
    public void TryParseClock_ReadsHours(string text, bool allowEndOfDay, int minutes)
    {
        Assert.True(WeekSchedule.TryParseClock(text, allowEndOfDay, out var parsed));
        Assert.Equal(minutes, parsed);
    }

    [Fact]
    public void TryParseClock_RejectsEndOfDayAsAStart()
    {
        Assert.False(WeekSchedule.TryParseClock("24:00", allowEndOfDay: false, out _));
        Assert.False(WeekSchedule.TryParseClock("abc", allowEndOfDay: true, out _));
    }
}

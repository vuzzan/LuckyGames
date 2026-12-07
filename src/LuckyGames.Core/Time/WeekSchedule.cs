using System.Globalization;
using LuckyGames.Core.Models;

namespace LuckyGames.Core.Time;

public readonly record struct ScheduleEvaluation(ScheduleState State, string Note)
{
    public bool BlocksPlay => State is ScheduleState.BeforeWindow or ScheduleState.BetweenWindows or ScheduleState.AfterWindow or ScheduleState.DayClosed;
}

public static class WeekSchedule
{
    public static readonly IReadOnlyList<DayOfWeek> MondayFirst =
    [
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday,
        DayOfWeek.Friday,
        DayOfWeek.Saturday,
        DayOfWeek.Sunday
    ];

    public static string VietnameseName(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "Thứ Hai",
        DayOfWeek.Tuesday => "Thứ Ba",
        DayOfWeek.Wednesday => "Thứ Tư",
        DayOfWeek.Thursday => "Thứ Năm",
        DayOfWeek.Friday => "Thứ Sáu",
        DayOfWeek.Saturday => "Thứ Bảy",
        DayOfWeek.Sunday => "Chủ Nhật",
        _ => day.ToString()
    };

    public static List<DayWindow> Normalize(IEnumerable<DayWindow>? days)
    {
        var byDay = new Dictionary<DayOfWeek, DayWindow>();
        if (days is not null)
        {
            foreach (var day in days)
            {
                if (!byDay.ContainsKey(day.Day))
                    byDay[day.Day] = day;
            }
        }

        var week = new List<DayWindow>(7);
        foreach (var day in MondayFirst)
        {
            byDay.TryGetValue(day, out var window);
            var start = Math.Clamp(window?.StartMinutes ?? 8 * 60, 0, (24 * 60) - 1);
            var end = Math.Clamp(window?.EndMinutes ?? 20 * 60, 0, 24 * 60);
            var enabled = window?.Enabled ?? true;
            if (end <= start)
                end = Math.Min(start + 60, 24 * 60);
            if (end <= start)
                enabled = false;

            var secondStart = Math.Clamp(window?.SecondStartMinutes ?? 14 * 60, 0, (24 * 60) - 1);
            var secondEnd = Math.Clamp(window?.SecondEndMinutes ?? 17 * 60, 0, 24 * 60);
            var secondEnabled = window?.SecondEnabled ?? false;
            if (secondEnd <= secondStart)
                secondEnabled = false;

            week.Add(new DayWindow
            {
                Day = day,
                Enabled = enabled,
                StartMinutes = start,
                EndMinutes = end,
                SecondEnabled = secondEnabled,
                SecondStartMinutes = secondStart,
                SecondEndMinutes = secondEnd
            });
        }

        return week;
    }

    public static ScheduleEvaluation Evaluate(bool useWeeklyHours, IEnumerable<DayWindow>? week, DateTime now)
    {
        if (!useWeeklyHours)
            return new ScheduleEvaluation(ScheduleState.Off, "");

        var window = Normalize(week).First(day => day.Day == now.DayOfWeek);
        var ranges = RangesOf(window);
        if (!window.Enabled || ranges.Count == 0)
            return new ScheduleEvaluation(ScheduleState.DayClosed, "Hôm nay không được chơi.");

        var openNote = Describe(ranges);
        var minute = (now.Hour * 60) + now.Minute;
        if (ranges.Any(range => minute >= range.Start && minute < range.End))
            return new ScheduleEvaluation(ScheduleState.Open, openNote);
        if (minute < ranges[0].Start)
            return new ScheduleEvaluation(ScheduleState.BeforeWindow, openNote);
        if (minute >= ranges[^1].End)
            return new ScheduleEvaluation(ScheduleState.AfterWindow, $"Khung giờ hôm nay đã hết ({Compact(ranges)}).");
        return new ScheduleEvaluation(ScheduleState.BetweenWindows, "Đang ngoài khung giờ. " + openNote);
    }

    private static List<(int Start, int End)> RangesOf(DayWindow window)
    {
        var ranges = new List<(int Start, int End)>();
        if (window.Enabled && window.EndMinutes > window.StartMinutes)
            ranges.Add((window.StartMinutes, window.EndMinutes));
        if (window.Enabled && window.SecondEnabled && window.SecondEndMinutes > window.SecondStartMinutes)
            ranges.Add((window.SecondStartMinutes, window.SecondEndMinutes));
        ranges.Sort((left, right) => left.Start.CompareTo(right.Start));
        return ranges;
    }

    private static string Describe(IReadOnlyList<(int Start, int End)> ranges)
    {
        var parts = ranges.Select(range => $"từ {Format(range.Start)} đến {Format(range.End)}");
        return "Hôm nay được chơi " + string.Join(" và ", parts) + ".";
    }

    private static string Compact(IReadOnlyList<(int Start, int End)> ranges) =>
        string.Join(" và ", ranges.Select(range => $"{Format(range.Start)}–{Format(range.End)}"));

    public static string Format(int minutes)
    {
        minutes = Math.Clamp(minutes, 0, 24 * 60);
        return $"{minutes / 60:00}:{minutes % 60:00}";
    }

    public static bool TryParseClock(string? text, bool allowEndOfDay, out int minutes)
    {
        minutes = 0;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var parts = text.Trim().Split(':');
        if (parts.Length != 2)
            return false;
        if (!int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var hour))
            return false;
        if (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var minute))
            return false;
        if (minute is < 0 or > 59)
            return false;
        if (allowEndOfDay && hour == 24 && minute == 0)
        {
            minutes = 24 * 60;
            return true;
        }

        if (hour is < 0 or > 23)
            return false;

        minutes = (hour * 60) + minute;
        return true;
    }
}

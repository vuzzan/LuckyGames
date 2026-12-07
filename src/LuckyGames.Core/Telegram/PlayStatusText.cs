using LuckyGames.Core.Models;
using LuckyGames.Core.Time;

namespace LuckyGames.Core.Telegram;

public static class PlayStatusText
{
    public static string Format(SessionSnapshot snapshot)
    {
        var playing = snapshot.Games
            .Where(game => snapshot.RunningGameIds.Contains(game.Id))
            .Select(game => game.DisplayName)
            .ToList();

        var lines = new List<string>
        {
            "LuckyGames",
            playing.Count == 0
                ? "Đang chơi: không có game nào."
                : "Đang chơi: " + string.Join(", ", playing),
            $"Còn lại: {TimeRules.FormatClock(snapshot.RemainingSeconds)}",
            snapshot.BonusMinutes > 0
                ? $"Đã chơi: {TimeRules.FormatClock(snapshot.UsedSeconds)} / {snapshot.DailyLimitMinutes} phút + {snapshot.BonusMinutes} phút"
                : $"Đã chơi: {TimeRules.FormatClock(snapshot.UsedSeconds)} / {snapshot.DailyLimitMinutes} phút",
            snapshot.ScheduleClosed
                ? "Trạng thái: ngoài khung giờ"
                : snapshot.OutOfTime ? "Trạng thái: hết giờ" : "Trạng thái: còn giờ"
        };

        if (!string.IsNullOrEmpty(snapshot.ScheduleNote))
            lines.Add(snapshot.ScheduleNote);

        lines.Add("");
        lines.Add("Game theo dõi:");

        if (snapshot.Games.Count == 0)
            lines.Add("• Chưa chọn game");
        else
        {
            foreach (var game in snapshot.Games)
            {
                var running = snapshot.RunningGameIds.Contains(game.Id);
                lines.Add($"• {game.DisplayName} — {(running ? "đang chạy" : "không chạy")}");
            }
        }

        return string.Join('\n', lines);
    }
}

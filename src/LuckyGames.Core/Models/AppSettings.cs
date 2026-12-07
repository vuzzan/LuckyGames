using System.Text.Json.Serialization;

namespace LuckyGames.Core.Models;

public sealed class AppSettings
{
    public int DailyLimitMinutes { get; set; } = 60;
    public string? PinHash { get; set; }
    public string? PinSalt { get; set; }
    public bool StartWithSystem { get; set; }
    public string? TelegramBotToken { get; set; }
    public long? TelegramChatId { get; set; }
    public string? TelegramPairCode { get; set; }
    public bool UseWeeklyHours { get; set; }
    public List<DayWindow> Week { get; set; } = [];
    public List<MonitoredGame> Games { get; set; } = [];

    [JsonIgnore]
    public bool HasPin => !string.IsNullOrEmpty(PinHash) && !string.IsNullOrEmpty(PinSalt);

    public AppSettings Clone() => new()
    {
        DailyLimitMinutes = DailyLimitMinutes,
        PinHash = PinHash,
        PinSalt = PinSalt,
        StartWithSystem = StartWithSystem,
        TelegramBotToken = TelegramBotToken,
        TelegramChatId = TelegramChatId,
        TelegramPairCode = TelegramPairCode,
        UseWeeklyHours = UseWeeklyHours,
        Week = (Week ?? []).Select(day => day.Clone()).ToList(),
        Games = Games.Select(game => game.Clone()).ToList()
    };
}

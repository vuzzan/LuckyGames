using LuckyGames.Core.Models;
using LuckyGames.Core.Session;
using LuckyGames.Core.Storage;
using LuckyGames.Core.Telegram;

namespace LuckyGames.Core.Tests;

public class TelegramStatusTests
{
    [Fact]
    public void Status_NamesTheRunningGame()
    {
        var snapshot = new SessionSnapshot(
            true, false, 60, 0, 90, 60 * 60 - 90, true, false, 0,
            ["minecraft"],
            [
                new MonitoredGame { Id = "minecraft", DisplayName = "Minecraft", ProcessName = "minecraft" },
                new MonitoredGame { Id = "note", DisplayName = "Notepad", ProcessName = "notepad" }
            ]);

        var text = PlayStatusText.Format(snapshot);

        Assert.Contains("Đang chơi: Minecraft", text, StringComparison.Ordinal);
        Assert.Contains("• Minecraft — đang chạy", text, StringComparison.Ordinal);
        Assert.Contains("• Notepad — không chạy", text, StringComparison.Ordinal);
        Assert.Contains("Trạng thái: còn giờ", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Status_SaysWhenNothingIsRunning()
    {
        var snapshot = new SessionSnapshot(
            true, false, 30, 0, 0, 30 * 60, false, false, 0, [], []);

        var text = PlayStatusText.Format(snapshot);

        Assert.Contains("Đang chơi: không có game nào.", text, StringComparison.Ordinal);
        Assert.Contains("• Chưa chọn game", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/status@LuckyBot", "/status", "")]
    [InlineData("/start 123456", "/start", "123456")]
    [InlineData("/choi", "/choi", "")]
    public void Parse_SplitsCommandAndCode(string text, string command, string argument)
    {
        var parsed = TelegramCommands.Parse(text);
        Assert.Equal(command, parsed.Command);
        Assert.Equal(argument, parsed.Argument);
    }

    [Fact]
    public void Decide_LinksOnlyTheMatchingCode()
    {
        var linked = TelegramCommands.Decide(null, "123456", 42, "/start 123456");
        var wrong = TelegramCommands.Decide(null, "123456", 42, "/start 000000");
        var stranger = TelegramCommands.Decide(42, "123456", 99, "/status");
        var parent = TelegramCommands.Decide(42, null, 42, "/status");

        Assert.Equal(TelegramAction.LinkAndReply, linked.Action);
        Assert.Equal(TelegramAction.Reply, wrong.Action);
        Assert.Equal(TelegramAction.Ignore, stranger.Action);
        Assert.Equal(TelegramAction.SendStatus, parent.Action);
    }

    [Fact]
    public void Decide_PlusAddsMinutesOnlyForTheLinkedChat()
    {
        var parent = TelegramCommands.Decide(42, null, 42, "plus 10");
        var slash = TelegramCommands.Decide(42, null, 42, "/plus 30");
        var missing = TelegramCommands.Decide(42, null, 42, "plus");
        var stranger = TelegramCommands.Decide(42, null, 99, "plus 10");

        var withUnit = TelegramCommands.Decide(42, null, 42, "plus 10 phút");

        Assert.Equal(TelegramAction.AddBonus, parent.Action);
        Assert.Equal(10, parent.Minutes);
        Assert.Equal(TelegramAction.AddBonus, withUnit.Action);
        Assert.Equal(10, withUnit.Minutes);
        Assert.Equal(TelegramAction.AddBonus, slash.Action);
        Assert.Equal(30, slash.Minutes);
        Assert.Equal(TelegramAction.Reply, missing.Action);
        Assert.Equal(TelegramAction.Ignore, stranger.Action);
    }

    [Fact]
    public void TryLinkTelegram_StoresTheParentChat()
    {
        var directory = Path.Combine(Path.GetTempPath(), "lucky-games-tests", Guid.NewGuid().ToString("N"));
        var store = new SettingsStore(directory);
        store.SaveSettings(new AppSettings
        {
            PinHash = "h",
            PinSalt = "s",
            TelegramBotToken = "token",
            TelegramPairCode = "123456"
        });
        var session = new SessionController(store, new QuietMonitor(), () => new DateTime(2026, 12, 6, 12, 0, 0));

        Assert.False(session.TryLinkTelegram(7, "000000"));
        Assert.True(session.TryLinkTelegram(7, "123456"));
        Assert.Equal(7, session.CopySettings().TelegramChatId);
        Assert.Null(session.CopySettings().TelegramPairCode);

        session.UnlinkTelegram();
        var settings = session.CopySettings();
        Assert.Null(settings.TelegramChatId);
        Assert.Equal(6, settings.TelegramPairCode?.Length);
    }

    private sealed class QuietMonitor : LuckyGames.Core.Monitoring.IProcessMonitor
    {
        public IReadOnlyList<ProcessSnapshot> Snapshot() => [];
        public string? TryGetExePath(int pid) => null;
        public int CloseMatching(IReadOnlyList<MonitoredGame> games) => 0;
    }
}

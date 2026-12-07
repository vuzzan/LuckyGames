using LuckyGames.Core.Models;
using LuckyGames.Core.Storage;

namespace LuckyGames.Core.Tests;

public class SettingsStoreTests
{
    [Fact]
    public void RoundTrip_PreservesSettingsAndUsage()
    {
        var directory = Path.Combine(Path.GetTempPath(), "lucky-games-tests", Guid.NewGuid().ToString("N"));
        var store = new SettingsStore(directory);
        store.SaveSettings(new AppSettings
        {
            DailyLimitMinutes = 45,
            PinHash = "hash",
            PinSalt = "salt",
            StartWithSystem = true,
            Games =
            [
                new MonitoredGame { Id = "g1", DisplayName = "Sky", ProcessName = "sky", ExePath = @"C:\Sky.exe" }
            ]
        });
        store.SaveUsage(new UsageState { Date = "2026-12-06", UsedSeconds = 12, BonusMinutes = 5, BonusDate = "2026-12-06" });

        var loaded = new SettingsStore(directory);
        var settings = loaded.LoadSettings();
        var usage = loaded.LoadUsage();

        Assert.Equal(45, settings.DailyLimitMinutes);
        Assert.Equal("Sky", settings.Games[0].DisplayName);
        Assert.Equal(12, usage.UsedSeconds);
        Assert.Equal(5, usage.BonusMinutes);
    }

    [Fact]
    public void LoadSettings_IgnoresCorruptFile()
    {
        var directory = Path.Combine(Path.GetTempPath(), "lucky-games-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "settings.json"), "{ this is not json");

        var settings = new SettingsStore(directory).LoadSettings();
        Assert.Equal(60, settings.DailyLimitMinutes);
        Assert.Empty(settings.Games);
    }
}

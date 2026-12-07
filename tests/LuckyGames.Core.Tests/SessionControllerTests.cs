using LuckyGames.Core.Models;
using LuckyGames.Core.Monitoring;
using LuckyGames.Core.Session;
using LuckyGames.Core.Storage;

namespace LuckyGames.Core.Tests;

public class SessionControllerTests
{
    [Fact]
    public void Tick_CountsOnceWhenSeveralGamesAreRunning()
    {
        var monitor = new FakeMonitor();
        monitor.Processes.Add(new ProcessSnapshot(10, "one", null));
        monitor.Processes.Add(new ProcessSnapshot(11, "two", null));
        var session = Create(monitor, 60, Game("one"), Game("two"));

        var snap = session.Tick(5, selfPid: 1);

        Assert.Equal(5, snap.UsedSeconds);
        Assert.False(snap.OutOfTime);
        Assert.Equal(2, snap.RunningGameIds.Count);
        Assert.Equal(0, monitor.CloseCalls);
    }

    [Fact]
    public void Tick_ClosesGamesWhenTheLimitIsReached()
    {
        var monitor = new FakeMonitor();
        monitor.Processes.Add(new ProcessSnapshot(10, "one", @"C:\Games\one.exe"));
        var session = Create(monitor, 1, new MonitoredGame
        {
            Id = "g",
            DisplayName = "One",
            ProcessName = "one",
            ExePath = @"C:\Games\one.exe"
        });

        var snap = session.Tick(60, selfPid: 1);

        Assert.True(snap.OutOfTime);
        Assert.Equal(60, snap.UsedSeconds);
        Assert.Equal(1, monitor.CloseCalls);
        Assert.Empty(snap.RunningGameIds);
        Assert.Empty(monitor.Processes);
    }

    [Fact]
    public void Tick_ClosesGameAgainIfItRelaunchesWhileLocked()
    {
        var monitor = new FakeMonitor();
        var game = Game("one");
        var session = Create(monitor, 1, game);
        monitor.Processes.Add(new ProcessSnapshot(10, "one", null));
        session.Tick(60, selfPid: 1);

        monitor.Processes.Add(new ProcessSnapshot(11, "one", null));
        var snap = session.Tick(5, selfPid: 1);

        Assert.True(snap.OutOfTime);
        Assert.Equal(60, snap.UsedSeconds);
        Assert.Equal(2, monitor.CloseCalls);
    }

    [Fact]
    public void NewDay_ClearsUsedTime()
    {
        var monitor = new FakeMonitor();
        monitor.Processes.Add(new ProcessSnapshot(10, "one", null));
        var now = new DateTime(2026, 12, 6, 23, 0, 0);
        var session = Create(monitor, 60, () => now, Game("one"));
        session.Tick(30, selfPid: 1);

        now = now.AddDays(1);
        var snap = session.Tick(0, selfPid: 1);

        Assert.Equal(0, snap.UsedSeconds);
        Assert.False(snap.OutOfTime);
    }

    [Fact]
    public void BonusMinutes_UnlockTodayOnly()
    {
        var monitor = new FakeMonitor();
        var session = Create(monitor, 1, Game("one"));
        monitor.Processes.Add(new ProcessSnapshot(10, "one", null));
        var locked = session.Tick(60, selfPid: 1);
        Assert.True(locked.OutOfTime);

        var unlocked = session.AddBonusMinutes(15);
        Assert.False(unlocked.OutOfTime);
        Assert.Equal(15, unlocked.BonusMinutes);
        Assert.Equal((16 * 60) - 60, unlocked.RemainingSeconds);
    }

    [Fact]
    public void NoGames_DoesNotBlockOrClose()
    {
        var directory = TempDirectory();
        var store = new SettingsStore(directory);
        store.SaveSettings(new AppSettings { DailyLimitMinutes = 1, PinHash = "h", PinSalt = "s" });
        store.SaveUsage(new UsageState { Date = "2026-12-06", UsedSeconds = 9999 });
        var monitor = new FakeMonitor();
        monitor.Processes.Add(new ProcessSnapshot(10, "one", null));
        var session = new SessionController(store, monitor, () => new DateTime(2026, 12, 6, 12, 0, 0));

        var snap = session.Tick(10, selfPid: 1);

        Assert.False(snap.OutOfTime);
        Assert.Equal(0, monitor.CloseCalls);
    }

    [Fact]
    public void WeeklyWindow_ClosesGamesOutsideTheHoursWithoutChargingTime()
    {
        var monitor = new FakeMonitor();
        monitor.Processes.Add(new ProcessSnapshot(10, "one", null));
        var session = Create(monitor, 60, () => new DateTime(2026, 12, 6, 12, 0, 0), Game("one"));
        session.ReplaceSettings(new AppSettings
        {
            DailyLimitMinutes = 60,
            PinHash = "hash",
            PinSalt = "salt",
            UseWeeklyHours = true,
            Week =
            [
                new DayWindow
                {
                    Day = DayOfWeek.Sunday,
                    Enabled = true,
                    StartMinutes = 15 * 60,
                    EndMinutes = 18 * 60
                }
            ],
            Games = [Game("one")]
        });

        var snap = session.Tick(5, selfPid: 1);

        Assert.True(snap.ScheduleClosed);
        Assert.Equal(ScheduleState.BeforeWindow, snap.Schedule);
        Assert.False(snap.OutOfTime);
        Assert.Equal(0, snap.UsedSeconds);
        Assert.Equal(1, monitor.CloseCalls);
        Assert.Empty(snap.RunningGameIds);
    }

    [Fact]
    public void WeeklyWindow_CountsTimeInsideTheHours()
    {
        var monitor = new FakeMonitor();
        monitor.Processes.Add(new ProcessSnapshot(10, "one", null));
        var session = Create(monitor, 60, () => new DateTime(2026, 12, 6, 16, 0, 0), Game("one"));
        session.ReplaceSettings(new AppSettings
        {
            DailyLimitMinutes = 60,
            PinHash = "hash",
            PinSalt = "salt",
            UseWeeklyHours = true,
            Week =
            [
                new DayWindow
                {
                    Day = DayOfWeek.Sunday,
                    Enabled = true,
                    StartMinutes = 15 * 60,
                    EndMinutes = 18 * 60
                }
            ],
            Games = [Game("one")]
        });

        var snap = session.Tick(5, selfPid: 1);

        Assert.False(snap.ScheduleClosed);
        Assert.Equal(ScheduleState.Open, snap.Schedule);
        Assert.Equal(5, snap.UsedSeconds);
        Assert.Equal(0, monitor.CloseCalls);
    }

    private static SessionController Create(FakeMonitor monitor, int limitMinutes, params MonitoredGame[] games) =>
        Create(monitor, limitMinutes, () => new DateTime(2026, 12, 6, 12, 0, 0), games);

    private static SessionController Create(
        FakeMonitor monitor,
        int limitMinutes,
        Func<DateTime> clock,
        params MonitoredGame[] games)
    {
        var store = new SettingsStore(TempDirectory());
        store.SaveSettings(new AppSettings
        {
            DailyLimitMinutes = limitMinutes,
            PinHash = "hash",
            PinSalt = "salt",
            Games = games.ToList()
        });
        return new SessionController(store, monitor, clock);
    }

    private static MonitoredGame Game(string name) => new()
    {
        Id = name,
        DisplayName = name,
        ProcessName = name
    };

    private static string TempDirectory() =>
        Path.Combine(Path.GetTempPath(), "lucky-games-tests", Guid.NewGuid().ToString("N"));

    private sealed class FakeMonitor : IProcessMonitor
    {
        public List<ProcessSnapshot> Processes { get; } = [];
        public int CloseCalls { get; private set; }

        public IReadOnlyList<ProcessSnapshot> Snapshot() => Processes.ToList();

        public string? TryGetExePath(int pid)
        {
            foreach (var process in Processes)
            {
                if (process.Pid == pid)
                    return process.ExePath;
            }

            return null;
        }

        public int CloseMatching(IReadOnlyList<MonitoredGame> games)
        {
            CloseCalls++;
            var hits = Processes.Where(process => games.Any(game =>
                string.Equals(game.ProcessName, process.ProcessName, StringComparison.OrdinalIgnoreCase)
                || (!string.IsNullOrWhiteSpace(game.ExePath)
                    && string.Equals(game.ExePath, process.ExePath, StringComparison.OrdinalIgnoreCase)))).ToList();
            foreach (var hit in hits)
                Processes.Remove(hit);
            return hits.Count;
        }
    }
}

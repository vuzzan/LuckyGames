using LuckyGames.Core.Matching;
using LuckyGames.Core.Models;
using LuckyGames.Core.Monitoring;
using LuckyGames.Core.Security;
using LuckyGames.Core.Storage;
using LuckyGames.Core.Telegram;
using LuckyGames.Core.Time;

namespace LuckyGames.Core.Session;

public sealed class SessionController : IDisposable
{
    private readonly SettingsStore _store;
    private readonly IProcessMonitor _monitor;
    private readonly Func<DateTime> _clock;
    private readonly object _gate = new();
    private AppSettings _settings;
    private UsageState _usage;
    private CancellationTokenSource? _cts;
    private bool _disposed;

    public SessionController(SettingsStore store, IProcessMonitor monitor, Func<DateTime>? clock = null)
    {
        _store = store;
        _monitor = monitor;
        _clock = clock ?? (() => DateTime.Now);
        _settings = store.LoadSettings();
        _usage = TimeRules.Normalize(store.LoadUsage(), Today);
    }

    public bool HasPin
    {
        get
        {
            lock (_gate)
                return _settings.HasPin;
        }
    }

    public bool CheckPin(string pin)
    {
        lock (_gate)
            return PinService.Verify(pin, _settings.PinHash, _settings.PinSalt);
    }

    public AppSettings CopySettings()
    {
        lock (_gate)
            return _settings.Clone();
    }

    public void ReplaceSettings(AppSettings settings)
    {
        lock (_gate)
        {
            settings.Games ??= [];
            settings.Week = WeekSchedule.Normalize(settings.Week);
            _settings = settings.Clone();
            _store.SaveSettings(_settings);
        }
    }

    public bool TryLinkTelegram(long chatId, string code)
    {
        lock (_gate)
        {
            if (_settings.TelegramChatId is long linked && linked != chatId)
                return false;
            if (_settings.TelegramChatId == chatId)
                return true;
            if (string.IsNullOrEmpty(_settings.TelegramPairCode) || _settings.TelegramPairCode != code)
                return false;

            _settings.TelegramChatId = chatId;
            _settings.TelegramPairCode = null;
            _store.SaveSettings(_settings);
            return true;
        }
    }

    public void UnlinkTelegram()
    {
        lock (_gate)
        {
            _settings.TelegramChatId = null;
            if (!string.IsNullOrWhiteSpace(_settings.TelegramBotToken))
                _settings.TelegramPairCode = TelegramPairCode.Create();
            _store.SaveSettings(_settings);
        }
    }

    public SessionSnapshot AddBonusMinutes(int minutes)
    {
        lock (_gate)
        {
            _usage = TimeRules.AddBonus(_usage, Today, minutes);
            _store.SaveUsage(_usage);
        }

        return Tick(0);
    }

    public void Start(Action<SessionSnapshot> publish)
    {
        publish(Tick(0));
        _cts = new CancellationTokenSource();
        _ = Task.Run(() => LoopAsync(_cts.Token, publish));
    }

    public SessionSnapshot Tick(int elapsedSeconds, int? selfPid = null)
    {
        var pid = selfPid ?? Environment.ProcessId;
        lock (_gate)
        {
            var now = _clock();
            var before = _usage.Clone();
            _usage = TimeRules.Normalize(_usage, DateOnly.FromDateTime(now));
            var running = FindRunning(pid);
            var schedule = WeekSchedule.Evaluate(_settings.UseWeeklyHours, _settings.Week, now);
            var scheduleClosed = _settings.Games.Count > 0 && schedule.BlocksPlay;
            var allowance = TimeRules.AllowanceSeconds(_settings.DailyLimitMinutes, _usage.BonusMinutes);
            var outOfTime = _settings.Games.Count > 0 && TimeRules.IsOutOfTime(_usage.UsedSeconds, allowance);
            var closed = 0;

            if (scheduleClosed || outOfTime)
            {
                if (running.Count > 0)
                {
                    closed = _monitor.CloseMatching(_settings.Games);
                    running = [];
                }
            }
            else if (running.Count > 0 && elapsedSeconds > 0)
            {
                _usage = TimeRules.AddPlayed(_usage, elapsedSeconds, allowance);
                if (TimeRules.IsOutOfTime(_usage.UsedSeconds, allowance))
                {
                    outOfTime = true;
                    closed = _monitor.CloseMatching(_settings.Games);
                    running = [];
                }
            }

            if (!SameUsage(before, _usage))
                _store.SaveUsage(_usage);

            return new SessionSnapshot(
                _settings.HasPin,
                _settings.StartWithSystem,
                _settings.DailyLimitMinutes,
                _usage.BonusMinutes,
                _usage.UsedSeconds,
                TimeRules.RemainingSeconds(_usage.UsedSeconds, allowance),
                running.Count > 0,
                outOfTime,
                closed,
                running,
                _settings.Games.Select(game => game.Clone()).ToList(),
                scheduleClosed,
                schedule.State,
                schedule.Note);
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        _cts?.Cancel();
        lock (_gate)
            _store.SaveUsage(_usage);
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock());

    private IReadOnlyList<string> FindRunning(int selfPid)
    {
        var running = new List<string>();
        var processes = _monitor.Snapshot();
        foreach (var game in _settings.Games)
        {
            foreach (var process in processes)
            {
                if (process.Pid == selfPid)
                    continue;
                if (!string.Equals(game.ProcessName, process.ProcessName, StringComparison.OrdinalIgnoreCase))
                    continue;

                var path = string.IsNullOrWhiteSpace(game.ExePath) ? null : _monitor.TryGetExePath(process.Pid);
                if (!GameMatcher.Matches(game, process.ProcessName, path))
                    continue;

                running.Add(game.Id);
                break;
            }
        }

        return running;
    }

    private async Task LoopAsync(CancellationToken cancellationToken, Action<SessionSnapshot> publish)
    {
        var previous = _clock();
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                var now = _clock();
                var delta = (int)Math.Round((now - previous).TotalSeconds);
                previous = now;
                if (delta < 1)
                    delta = 1;
                // A machine waking from sleep should not charge hours for one tick.
                if (delta > 10)
                    delta = 10;
                publish(Tick(delta));
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private static bool SameUsage(UsageState left, UsageState right) =>
        left.Date == right.Date
        && left.UsedSeconds == right.UsedSeconds
        && left.BonusMinutes == right.BonusMinutes
        && left.BonusDate == right.BonusDate;
}

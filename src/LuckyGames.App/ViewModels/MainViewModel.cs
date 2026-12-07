using System.Collections.ObjectModel;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LuckyGames.App.Controls;
using LuckyGames.App;
using LuckyGames.App.Services;
using LuckyGames.Core.Models;
using LuckyGames.Core.Security;
using LuckyGames.Core.Session;
using LuckyGames.Core.Telegram;
using LuckyGames.Core.Time;
using LuckyGames.Platform;

namespace LuckyGames.App.ViewModels;

public enum AppScreen
{
    Setup,
    Dashboard,
    Lock,
    Settings
}

public partial class MainViewModel : ViewModelBase
{
    private static readonly IBrush CalmBrush = new SolidColorBrush(Color.Parse("#2DD4BF"));
    private static readonly IBrush PlayBrush = new SolidColorBrush(Color.Parse("#F5A524"));
    private static readonly IBrush StopBrush = new SolidColorBrush(Color.Parse("#FB7185"));

    private readonly SessionController _session;
    private readonly IAppDialogs _dialogs;

    public MainViewModel(SessionController session, IAppDialogs dialogs)
    {
        _session = session;
        _dialogs = dialogs;
        EditorGames.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasNoEditorGames));
    }

    public bool HasNoEditorGames => EditorGames.Count == 0;

    public ObservableCollection<GameItemViewModel> DashboardGames { get; } = [];
    public ObservableCollection<GameItemViewModel> EditorGames { get; } = [];

    [ObservableProperty] public partial AppScreen Screen { get; set; }
    [ObservableProperty] public partial string RemainingText { get; set; } = "00:00";
    [ObservableProperty] public partial string UsageLine { get; set; } = "";
    [ObservableProperty] public partial string StatusText { get; set; } = "Đang nghỉ";
    [ObservableProperty] public partial double RemainingRatio { get; set; } = 1;
    [ObservableProperty] public partial TimeTone Tone { get; set; }
    [ObservableProperty] public partial bool HasNoGames { get; set; } = true;
    [ObservableProperty] public partial string LimitInput { get; set; } = "60";
    [ObservableProperty] public partial string Pin { get; set; } = "";
    [ObservableProperty] public partial string PinConfirm { get; set; } = "";
    [ObservableProperty] public partial string NewPin { get; set; } = "";
    [ObservableProperty] public partial string NewPinConfirm { get; set; } = "";
    [ObservableProperty] public partial string LockPin { get; set; } = "";
    [ObservableProperty] public partial string SetupMessage { get; set; } = "";
    [ObservableProperty] public partial string SettingsMessage { get; set; } = "";
    [ObservableProperty] public partial bool SettingsMessageIsError { get; set; }
    [ObservableProperty] public partial string LockMessage { get; set; } = "";
    [ObservableProperty] public partial bool StartWithSystem { get; set; } = true;
    [ObservableProperty] public partial string TelegramToken { get; set; } = "";
    [ObservableProperty] public partial string TelegramHint { get; set; } = "";
    [ObservableProperty] public partial bool ShowUnlinkTelegram { get; set; }
    [ObservableProperty] public partial bool UseWeeklyHours { get; set; }
    [ObservableProperty] public partial string LockTitle { get; set; } = "Hết giờ chơi";
    [ObservableProperty] public partial string LockDetail { get; set; } = "Các game đang theo dõi đã được đóng và không mở lại được cho đến ngày mai, trừ khi phụ huynh cộng thêm phút. Máy vẫn dùng được cho việc khác.";
    [ObservableProperty] public partial string LockFootnote { get; set; } = "Giờ chơi mới lúc 00:00";
    [ObservableProperty] public partial string ScheduleLine { get; set; } = "";
    [ObservableProperty] public partial bool ShowScheduleLine { get; set; }

    public ObservableCollection<DayScheduleItem> WeekDays { get; } = [];

    public bool IsSetup => Screen == AppScreen.Setup;
    public bool IsDashboard => Screen == AppScreen.Dashboard;
    public bool IsLock => Screen == AppScreen.Lock;
    public bool IsSettings => Screen == AppScreen.Settings;
    public bool ShowSettingsButton => IsDashboard;
    public string CreditLine => AppAbout.Credit;
    public string DownloadLine => AppAbout.DownloadLine;

    public IBrush StatusBrush => Tone switch
    {
        TimeTone.Stop => StopBrush,
        TimeTone.Play or TimeTone.Warn => PlayBrush,
        _ => CalmBrush
    };

    public void ApplySavedAutostart()
    {
        var settings = _session.CopySettings();
        if (!settings.HasPin)
            return;
        TryAutostart(settings.StartWithSystem);
    }

    public void Apply(SessionSnapshot snap, bool followTime = true)
    {
        UpdateNumbers(snap);
        if (snap.ClosedCount > 0)
            _dialogs.Attention();

        if (!followTime || Screen == AppScreen.Settings)
            return;

        if (!snap.HasPin)
        {
            Screen = AppScreen.Setup;
            return;
        }

        Screen = snap.PlayIsBlocked ? AppScreen.Lock : AppScreen.Dashboard;
    }

    partial void OnScreenChanged(AppScreen value)
    {
        OnPropertyChanged(nameof(IsSetup));
        OnPropertyChanged(nameof(IsDashboard));
        OnPropertyChanged(nameof(IsLock));
        OnPropertyChanged(nameof(IsSettings));
        OnPropertyChanged(nameof(ShowSettingsButton));
    }

    partial void OnToneChanged(TimeTone value) => OnPropertyChanged(nameof(StatusBrush));

    partial void OnSettingsMessageChanged(string value) => OnPropertyChanged(nameof(ShowSettingsSuccess));

    partial void OnSetupMessageChanged(string value) => OnPropertyChanged(nameof(HasSetupMessage));

    partial void OnLockMessageChanged(string value) => OnPropertyChanged(nameof(HasLockMessage));

    public bool HasSetupMessage => !string.IsNullOrWhiteSpace(SetupMessage);

    public bool HasLockMessage => !string.IsNullOrWhiteSpace(LockMessage);

    public bool ShowSettingsSuccess => !SettingsMessageIsError && !string.IsNullOrWhiteSpace(SettingsMessage);

    [RelayCommand]
    private void ChooseLimit(string minutes) => LimitInput = minutes;

    [RelayCommand]
    private void CompleteSetup()
    {
        if (!PinService.IsValidFormat(Pin))
        {
            SetupMessage = "PIN phải gồm 4 đến 8 chữ số.";
            return;
        }

        if (Pin != PinConfirm)
        {
            SetupMessage = "PIN nhập lại chưa khớp.";
            return;
        }

        if (!TryParseLimit(LimitInput, out var limit))
        {
            SetupMessage = "Hạn mức từ 1 đến 1440 phút.";
            return;
        }

        var (hash, salt) = PinService.Create(Pin);
        _session.ReplaceSettings(new AppSettings
        {
            DailyLimitMinutes = limit,
            PinHash = hash,
            PinSalt = salt,
            StartWithSystem = StartWithSystem,
            Games = EditorGames.Select(game => game.ToGame()).ToList()
        });
        var autostartError = TryAutostart(StartWithSystem);
        Pin = "";
        PinConfirm = "";
        SetupMessage = autostartError ?? "";
        Screen = AppScreen.Dashboard;
        Apply(_session.Tick(0));
    }

    [RelayCommand]
    private async Task OpenSettingsAsync()
    {
        if (!await _dialogs.UnlockAsync("Nhập PIN để mở cài đặt"))
            return;
        EnterSettings();
    }

    [RelayCommand]
    private void UnlockLock()
    {
        if (!_session.CheckPin(LockPin))
        {
            LockMessage = "PIN chưa đúng.";
            return;
        }

        LockPin = "";
        LockMessage = "";
        EnterSettings();
    }

    [RelayCommand]
    private void SaveSettings()
    {
        if (!TryParseLimit(LimitInput, out var limit))
        {
            SetSettingsMessage("Hạn mức từ 1 đến 1440 phút.", isError: true);
            return;
        }

        if (!TryReadWeek(out var week, out var weekError))
        {
            SetSettingsMessage(weekError, isError: true);
            return;
        }

        var current = _session.CopySettings();
        var hash = current.PinHash;
        var salt = current.PinSalt;
        if (!string.IsNullOrEmpty(NewPin) || !string.IsNullOrEmpty(NewPinConfirm))
        {
            if (!PinService.IsValidFormat(NewPin) || NewPin != NewPinConfirm)
            {
                SetSettingsMessage("PIN mới phải là 4 đến 8 chữ số và khớp ở cả hai ô.", isError: true);
                return;
            }

            (hash, salt) = PinService.Create(NewPin);
        }

        var telegram = TelegramFields(current, TelegramToken);
        _session.ReplaceSettings(new AppSettings
        {
            DailyLimitMinutes = limit,
            PinHash = hash,
            PinSalt = salt,
            StartWithSystem = StartWithSystem,
            TelegramBotToken = telegram.Token,
            TelegramChatId = telegram.ChatId,
            TelegramPairCode = telegram.PairCode,
            UseWeeklyHours = UseWeeklyHours,
            Week = week,
            Games = EditorGames.Select(game => game.ToGame()).ToList()
        });
        var autostartError = TryAutostart(StartWithSystem);
        NewPin = "";
        NewPinConfirm = "";
        RefreshTelegramHint();
        SetSettingsMessage(autostartError ?? "Đã lưu.", isError: autostartError is not null);
        Apply(_session.Tick(0), followTime: false);
    }

    [RelayCommand]
    private void CloseSettings()
    {
        Screen = AppScreen.Dashboard;
        Apply(_session.Tick(0));
    }

    [RelayCommand]
    private async Task AddGameAsync()
    {
        var existing = EditorGames.Select(game => game.ToGame()).ToList();
        var picked = await _dialogs.PickGameAsync(existing);
        if (picked is null)
            return;
        if (existing.Any(game => game.IsSameTarget(picked)))
        {
            const string message = "Game này đã có trong danh sách.";
            SetupMessage = message;
            SetSettingsMessage(message, isError: true);
            return;
        }

        EditorGames.Add(Track(picked));
        SetupMessage = "";
        SetSettingsMessage("", isError: false);
    }

    private void SetSettingsMessage(string message, bool isError)
    {
        SettingsMessageIsError = isError;
        SettingsMessage = message;
    }

    [RelayCommand]
    private void RemoveGame(GameItemViewModel? game)
    {
        if (game is null)
            return;
        EditorGames.Remove(game);
    }

    [RelayCommand]
    private void AddBonus(string minutesText)
    {
        if (!int.TryParse(minutesText, out var minutes) || minutes <= 0)
            return;
        var snap = _session.AddBonusMinutes(minutes);
        SetSettingsMessage($"Đã cộng {minutes} phút cho hôm nay.", isError: false);
        Apply(snap, followTime: false);
    }

    [RelayCommand]
    private void Confirm()
    {
        if (IsSetup)
            CompleteSetup();
        else if (IsLock)
            UnlockLock();
        else if (IsSettings)
            SaveSettings();
    }

    [RelayCommand]
    private void ShowWindow() => _dialogs.ShowMain();

    [RelayCommand]
    private async Task ExitAsync()
    {
        if (_session.HasPin && !await _dialogs.UnlockAsync("Nhập PIN để thoát LuckyGames"))
            return;
        _session.Dispose();
        _dialogs.Exit();
    }

    private void EnterSettings()
    {
        var settings = _session.CopySettings();
        LimitInput = settings.DailyLimitMinutes.ToString();
        StartWithSystem = settings.StartWithSystem;
        EditorGames.Clear();
        foreach (var game in settings.Games)
            EditorGames.Add(Track(game));
        NewPin = "";
        NewPinConfirm = "";
        SetSettingsMessage("", isError: false);
        TelegramToken = settings.TelegramBotToken ?? "";
        UseWeeklyHours = settings.UseWeeklyHours;
        FillWeek(settings.Week);
        RefreshTelegramHint();
        Screen = AppScreen.Settings;
    }

    public void RefreshTelegramHint()
    {
        var settings = _session.CopySettings();
        ShowUnlinkTelegram = settings.TelegramChatId is not null;
        if (string.IsNullOrWhiteSpace(settings.TelegramBotToken))
            TelegramHint = "Tạo bot với @BotFather, dán token vào ô trên rồi bấm Lưu. Sau đó gửi /start kèm mã.";
        else if (settings.TelegramChatId is not null)
            TelegramHint = "Đã liên kết. Gửi /status để xem game đang chơi. Gửi plus 10 để thêm 10 phút hôm nay.";
        else
            TelegramHint = $"Chưa liên kết. Mở bot và gửi:\n/start {settings.TelegramPairCode}";
    }

    [RelayCommand]
    private void UnlinkTelegram()
    {
        _session.UnlinkTelegram();
        RefreshTelegramHint();
        SetSettingsMessage("Đã hủy liên kết. Gửi /start kèm mã mới.", isError: false);
    }

    private static (string? Token, long? ChatId, string? PairCode) TelegramFields(AppSettings current, string tokenText)
    {
        var token = tokenText.Trim();
        if (string.IsNullOrEmpty(token))
            return (null, null, null);
        if (token == (current.TelegramBotToken ?? ""))
            return (token, current.TelegramChatId, current.TelegramPairCode ?? TelegramPairCode.Create());

        return (token, null, TelegramPairCode.Create());
    }

    private GameItemViewModel Track(MonitoredGame game)
    {
        var row = GameItemViewModel.From(game);
        row.RemoveCommand = RemoveGameCommand;
        return row;
    }

    private void UpdateNumbers(SessionSnapshot snap)
    {
        var allowance = TimeRules.AllowanceSeconds(snap.DailyLimitMinutes, snap.BonusMinutes);
        RemainingText = TimeRules.FormatClock(snap.RemainingSeconds);
        RemainingRatio = allowance <= 0 ? 0 : snap.RemainingSeconds / (double)allowance;
        UsageLine = snap.BonusMinutes > 0
            ? $"Đã chơi {TimeRules.FormatClock(snap.UsedSeconds)}    ·    {snap.DailyLimitMinutes} phút + {snap.BonusMinutes} phút cộng thêm"
            : $"Đã chơi {TimeRules.FormatClock(snap.UsedSeconds)}    ·    hạn mức {snap.DailyLimitMinutes} phút";

        ScheduleLine = snap.ScheduleNote;
        ShowScheduleLine = !string.IsNullOrEmpty(snap.ScheduleNote);
        SetLockCopy(snap);

        if (snap.ScheduleClosed)
        {
            StatusText = snap.Schedule switch
            {
                ScheduleState.BeforeWindow => "Chưa tới giờ",
                ScheduleState.BetweenWindows => "Ngoài khung giờ",
                ScheduleState.DayClosed => "Hôm nay nghỉ",
                _ => "Hết khung giờ"
            };
            Tone = TimeTone.Stop;
        }
        else if (snap.OutOfTime)
        {
            StatusText = "Hết giờ";
            Tone = TimeTone.Stop;
        }
        else if (snap.AnyGameRunning && snap.RemainingSeconds <= 10 * 60)
        {
            StatusText = "Sắp hết giờ";
            Tone = TimeTone.Warn;
        }
        else if (snap.AnyGameRunning)
        {
            StatusText = "Đang chơi";
            Tone = TimeTone.Play;
        }
        else
        {
            StatusText = "Đang nghỉ";
            Tone = TimeTone.Calm;
        }

        HasNoGames = snap.Games.Count == 0;
        SyncDashboard(snap);
    }

    private void SyncDashboard(SessionSnapshot snap)
    {
        var sameOrder = DashboardGames.Count == snap.Games.Count
            && DashboardGames.Select(game => game.Id).SequenceEqual(snap.Games.Select(game => game.Id));
        if (!sameOrder)
        {
            DashboardGames.Clear();
            foreach (var game in snap.Games)
            {
                var row = GameItemViewModel.From(game);
                row.IsRunning = snap.RunningGameIds.Contains(game.Id);
                DashboardGames.Add(row);
            }
            return;
        }

        for (var i = 0; i < snap.Games.Count; i++)
            DashboardGames[i].IsRunning = snap.RunningGameIds.Contains(snap.Games[i].Id);
    }

    private void FillWeek(IEnumerable<DayWindow> week)
    {
        WeekDays.Clear();
        foreach (var day in WeekSchedule.Normalize(week))
        {
            WeekDays.Add(new DayScheduleItem(
                day.Day,
                WeekSchedule.VietnameseName(day.Day),
                day.Enabled,
                WeekSchedule.Format(day.StartMinutes),
                WeekSchedule.Format(day.EndMinutes),
                day.SecondEnabled,
                WeekSchedule.Format(day.SecondStartMinutes),
                WeekSchedule.Format(day.SecondEndMinutes)));
        }
    }

    private bool TryReadWeek(out List<DayWindow> week, out string error)
    {
        week = [];
        foreach (var day in WeekDays)
        {
            if (!TryReadRange(day.Label, "Khung 1", day.StartText, day.EndText, UseWeeklyHours && day.Enabled, 8 * 60, 20 * 60, out var start, out var end, out error))
                return false;
            if (!TryReadRange(day.Label, "Khung 2", day.SecondStartText, day.SecondEndText, UseWeeklyHours && day.Enabled && day.SecondEnabled, 14 * 60, 17 * 60, out var secondStart, out var secondEnd, out error))
                return false;

            week.Add(new DayWindow
            {
                Day = day.Day,
                Enabled = day.Enabled,
                StartMinutes = start,
                EndMinutes = end,
                SecondEnabled = day.SecondEnabled,
                SecondStartMinutes = secondStart,
                SecondEndMinutes = secondEnd
            });
        }

        error = "";
        return true;
    }

    private void SetLockCopy(SessionSnapshot snap)
    {
        if (snap.ScheduleClosed)
        {
            LockTitle = snap.Schedule switch
            {
                ScheduleState.BeforeWindow => "Chưa tới giờ chơi",
                ScheduleState.BetweenWindows => "Ngoài khung giờ",
                ScheduleState.DayClosed => "Hôm nay không được chơi",
                _ => "Đã hết khung giờ"
            };
            LockDetail = snap.ScheduleNote + " Các game đang theo dõi bị đóng. Máy vẫn dùng được cho việc khác.";
            LockFootnote = snap.Schedule == ScheduleState.BeforeWindow
                ? "Hết khung giờ thì game đóng, dù vẫn còn phút trong ngày."
                : "Phụ huynh có thể mở cài đặt để đổi khung giờ.";
            return;
        }

        LockTitle = "Hết giờ chơi";
        LockDetail = "Các game đang theo dõi đã được đóng và không mở lại được cho đến ngày mai, trừ khi phụ huynh cộng thêm phút. Máy vẫn dùng được cho việc khác.";
        LockFootnote = "Giờ chơi mới lúc 00:00";
    }

    private static bool TryReadRange(
        string dayLabel,
        string rangeLabel,
        string startText,
        string endText,
        bool required,
        int fallbackStart,
        int fallbackEnd,
        out int start,
        out int end,
        out string error)
    {
        var startOk = WeekSchedule.TryParseClock(startText, allowEndOfDay: false, out start);
        var endOk = WeekSchedule.TryParseClock(endText, allowEndOfDay: true, out end);
        if (required && (!startOk || !endOk || end <= start))
        {
            error = $"{dayLabel}, {rangeLabel}: nhập giờ dạng 15:00, giờ kết thúc phải sau giờ bắt đầu.";
            return false;
        }

        if (!startOk)
            start = fallbackStart;
        if (!endOk || end <= start)
            end = fallbackEnd;
        error = "";
        return true;
    }

    private static bool TryParseLimit(string text, out int minutes)
    {
        if (int.TryParse(text, out minutes) && minutes is >= 1 and <= 1440)
            return true;
        minutes = 0;
        return false;
    }

    private static string? TryAutostart(bool enabled)
    {
        try
        {
            AutostartManager.SetEnabled(enabled);
            return null;
        }
        catch (Exception ex)
        {
            return "Không cập nhật được tự chạy cùng máy: " + ex.Message;
        }
    }
}

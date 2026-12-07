using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using LuckyGames.App.Views;
using LuckyGames.Core.Models;
using LuckyGames.Core.Monitoring;
using LuckyGames.Core.Session;

namespace LuckyGames.App.Services;

public sealed class AppDialogs : IAppDialogs
{
    private readonly Func<Window?> _window;
    private readonly IProcessMonitor _monitor;
    private readonly SessionController _session;
    private DispatcherTimer? _topmostTimer;

    public AppDialogs(Func<Window?> window, IProcessMonitor monitor, SessionController session)
    {
        _window = window;
        _monitor = monitor;
        _session = session;
    }

    public async Task<bool> UnlockAsync(string title)
    {
        var owner = RequireWindow();
        return await PinWindow.ShowAsync(owner, _session.CheckPin, title);
    }

    public async Task<MonitoredGame?> PickGameAsync(IReadOnlyCollection<MonitoredGame> existing)
    {
        var owner = RequireWindow();
        return await GamePickerWindow.ShowAsync(owner, _monitor);
    }

    public void ShowMain()
    {
        var window = _window();
        if (window is null)
            return;
        window.Show();
        if (window.WindowState == WindowState.Minimized)
            window.WindowState = WindowState.Normal;
        window.Activate();
    }

    public void Attention()
    {
        ShowMain();
        var window = _window();
        if (window is null)
            return;
        window.Topmost = true;
        _topmostTimer?.Stop();
        _topmostTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        _topmostTimer.Tick += (_, _) =>
        {
            window.Topmost = false;
            _topmostTimer?.Stop();
        };
        _topmostTimer.Start();
    }

    public void Exit()
    {
        if (_window() is MainWindow main)
            main.PrepareForExit();
        if (Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.Shutdown();
    }

    private Window RequireWindow()
    {
        ShowMain();
        return _window() ?? throw new InvalidOperationException("Cửa sổ chính chưa sẵn sàng.");
    }
}

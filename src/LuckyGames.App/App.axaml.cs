using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using LuckyGames.App.Services;
using LuckyGames.App.ViewModels;
using LuckyGames.App.Views;
using LuckyGames.Core.Session;
using LuckyGames.Core.Storage;
using LuckyGames.Platform;

namespace LuckyGames.App;

public partial class App : Application
{
    private EventWaitHandle? _showSignal;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            var store = new SettingsStore(SettingsStore.DefaultDirectory);
            var monitor = new ProcessMonitor();
            var session = new SessionController(store, monitor);
            var dialogs = new AppDialogs(() => desktop.MainWindow, monitor, session);
            var viewModel = new MainViewModel(session, dialogs);
            DataContext = viewModel;
            desktop.MainWindow = new MainWindow { DataContext = viewModel };
            viewModel.ApplySavedAutostart();
            var telegram = new TelegramStatusService(session, () => Dispatcher.UIThread.Post(viewModel.RefreshTelegramHint));
            telegram.Start();
            desktop.ShutdownRequested += (_, _) => telegram.Dispose();
            session.Start(snapshot =>
            {
                if (Dispatcher.UIThread.CheckAccess())
                    viewModel.Apply(snapshot);
                else
                    Dispatcher.UIThread.Post(() => viewModel.Apply(snapshot));
            });

            _showSignal = ShowSignal.Create();
            if (_showSignal is { } signal)
            {
                _ = Task.Run(() =>
                {
                    while (true)
                    {
                        if (signal.WaitOne(1000))
                            Dispatcher.UIThread.Post(dialogs.ShowMain);
                    }
                });
            }
        }

        base.OnFrameworkInitializationCompleted();
    }
}

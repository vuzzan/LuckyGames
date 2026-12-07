using Avalonia;
using LuckyGames.Platform;

namespace LuckyGames.App;

sealed class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        using var instance = new SingleInstance("LuckyGames.SingleInstance");
        if (!instance.IsFirstInstance)
        {
            ShowSignal.Request();
            return;
        }

        BuildAvaloniaApp()
            .StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}

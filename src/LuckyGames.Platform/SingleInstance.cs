using System.Runtime.Versioning;

namespace LuckyGames.Platform;

public sealed class SingleInstance : IDisposable
{
    private readonly Mutex _mutex;
    public bool IsFirstInstance { get; }

    public SingleInstance(string name)
    {
        _mutex = new Mutex(initiallyOwned: true, name, out var created);
        IsFirstInstance = created;
    }

    public void Dispose()
    {
        if (IsFirstInstance)
        {
            try
            {
                _mutex.ReleaseMutex();
            }
            catch (ApplicationException)
            {
            }
        }

        _mutex.Dispose();
    }
}

public static class ShowSignal
{
    public const string Name = "LuckyGames.ShowWindow";

    public static void Request()
    {
        if (OperatingSystem.IsWindows())
            RequestWindows();
    }

    public static EventWaitHandle? Create() =>
        OperatingSystem.IsWindows() ? CreateWindows() : null;

    [SupportedOSPlatform("windows")]
    private static void RequestWindows()
    {
        try
        {
            using var handle = EventWaitHandle.OpenExisting(Name);
            handle.Set();
        }
        catch (WaitHandleCannotBeOpenedException)
        {
        }
    }

    [SupportedOSPlatform("windows")]
    private static EventWaitHandle CreateWindows() =>
        new(false, EventResetMode.AutoReset, Name);
}

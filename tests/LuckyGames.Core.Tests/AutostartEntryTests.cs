using LuckyGames.Platform;

namespace LuckyGames.Core.Tests;

public class AutostartEntryTests
{
    [Fact]
    public void LinuxDesktopEntry_QuotesTheExecutable()
    {
        var entry = AutostartManager.LinuxDesktopEntry("/home/child/LuckyGames");
        Assert.Contains("Type=Application", entry, StringComparison.Ordinal);
        Assert.Contains("Exec=\"/home/child/LuckyGames\"", entry, StringComparison.Ordinal);
        Assert.Contains("X-GNOME-Autostart-enabled=true", entry, StringComparison.Ordinal);
    }
}

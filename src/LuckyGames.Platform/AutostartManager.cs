using System.Runtime.Versioning;
using Microsoft.Win32;

namespace LuckyGames.Platform;

public static class AutostartManager
{
    private const string RunValueName = "LuckyGames";
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public static string LinuxDesktopEntry(string exePath)
    {
        var escaped = exePath.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal);
        return string.Join('\n',
            "[Desktop Entry]",
            "Type=Application",
            "Version=1.0",
            "Name=LuckyGames",
            "Comment=Kiểm soát giờ chơi game",
            $"Exec=\"{escaped}\"",
            "Terminal=false",
            "X-GNOME-Autostart-enabled=true",
            "");
    }

    public static string LinuxDesktopPath()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return Path.Combine(home, ".config", "autostart", "lucky-games.desktop");
    }

    public static void SetEnabled(bool enabled)
    {
        var exe = Environment.ProcessPath
            ?? throw new InvalidOperationException("Không xác định được đường dẫn ứng dụng.");

        if (OperatingSystem.IsWindows())
            SetWindows(enabled, exe);
        else if (OperatingSystem.IsLinux())
            SetLinux(enabled, exe);
    }

    [SupportedOSPlatform("windows")]
    private static void SetWindows(bool enabled, string exe)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true)
            ?? throw new InvalidOperationException("Không mở được khóa khởi động của Windows.");

        if (enabled)
            key.SetValue(RunValueName, $"\"{exe}\"");
        else
            key.DeleteValue(RunValueName, throwOnMissingValue: false);
    }

    private static void SetLinux(bool enabled, string exe)
    {
        var path = LinuxDesktopPath();
        if (!enabled)
        {
            if (File.Exists(path))
                File.Delete(path);
            return;
        }

        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);
        File.WriteAllText(path, LinuxDesktopEntry(exe));
    }
}

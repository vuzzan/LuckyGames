using System.Text.Json;
using LuckyGames.Core.Models;
using LuckyGames.Core.Time;

namespace LuckyGames.Core.Storage;

public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public SettingsStore(string directory)
    {
        DirectoryPath = directory;
        Directory.CreateDirectory(directory);
    }

    public string DirectoryPath { get; }

    public static string DefaultDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LuckyGames");

    public AppSettings LoadSettings()
    {
        var settings = Read<AppSettings>("settings.json") ?? new AppSettings();
        settings.Games ??= [];
        settings.Week = WeekSchedule.Normalize(settings.Week);
        if (settings.DailyLimitMinutes <= 0)
            settings.DailyLimitMinutes = 60;
        return settings;
    }

    public void SaveSettings(AppSettings settings) => Write("settings.json", settings);

    public UsageState LoadUsage() => Read<UsageState>("usage.json") ?? new UsageState();

    public void SaveUsage(UsageState usage) => Write("usage.json", usage);

    private T? Read<T>(string file)
    {
        var path = Path.Combine(DirectoryPath, file);
        if (!File.Exists(path))
            return default;

        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path), JsonOptions);
        }
        catch (JsonException)
        {
            return default;
        }
        catch (IOException)
        {
            return default;
        }
    }

    private void Write<T>(string file, T value)
    {
        var path = Path.Combine(DirectoryPath, file);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(value, JsonOptions));
        File.Move(temp, path, overwrite: true);
    }
}

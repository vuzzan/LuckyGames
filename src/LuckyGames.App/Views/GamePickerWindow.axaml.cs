using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using LuckyGames.Core.Models;
using LuckyGames.Core.Monitoring;

namespace LuckyGames.App.Views;

public sealed class ProcessRow
{
    public required string ProcessName { get; init; }
    public string? ExePath { get; init; }
    public int Pid { get; init; }
    public string Subtitle => string.IsNullOrWhiteSpace(ExePath) ? $"PID {Pid}" : ExePath!;
}

public partial class GamePickerWindow : Window
{
    private static readonly HashSet<string> Noise = new(StringComparer.OrdinalIgnoreCase)
    {
        "Idle", "System", "Secure System", "Registry", "smss", "csrss", "wininit", "winlogon",
        "services", "lsass", "svchost", "fontdrvhost", "dwm", "Memory Compression", "WmiPrvSE",
        "dllhost", "conhost", "RuntimeBroker", "sihost", "taskhostw", "explorer",
        "ShellExperienceHost", "StartMenuExperienceHost", "TextInputHost", "ApplicationFrameHost",
        "SearchHost", "WidgetService", "PhoneExperienceHost"
    };

    private readonly IProcessMonitor _monitor;
    private List<ProcessRow> _rows = [];

    public GamePickerWindow() : this(EmptyMonitor.Instance)
    {
    }

    public GamePickerWindow(IProcessMonitor monitor)
    {
        _monitor = monitor;
        InitializeComponent();
        Opened += (_, _) => Reload();
        ProcessList.DoubleTapped += (_, _) => OnUseProcess(this, new RoutedEventArgs());
    }

    public static Task<MonitoredGame?> ShowAsync(Window owner, IProcessMonitor monitor)
    {
        var window = new GamePickerWindow(monitor);
        return window.ShowDialog<MonitoredGame?>(owner);
    }

    private void Reload()
    {
        var self = Environment.ProcessId;
        _rows = _monitor.Snapshot()
            .Where(process => process.Pid != self && !Noise.Contains(process.ProcessName))
            .Select(process => new ProcessRow
            {
                ProcessName = process.ProcessName,
                Pid = process.Pid
            })
            .OrderBy(row => row.ProcessName, StringComparer.OrdinalIgnoreCase)
            .Take(300)
            .ToList();
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var filter = FilterBox.Text?.Trim() ?? "";
        ProcessList.ItemsSource = string.IsNullOrEmpty(filter)
            ? _rows
            : _rows.Where(row =>
                row.ProcessName.Contains(filter, StringComparison.OrdinalIgnoreCase)
                || (row.ExePath?.Contains(filter, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
    }

    private void OnFilterChanged(object? sender, TextChangedEventArgs e) => ApplyFilter();

    private void OnUseProcess(object? sender, RoutedEventArgs e)
    {
        if (ProcessList.SelectedItem is not ProcessRow row)
        {
            ShowInfo("Hãy chọn một chương trình đang chạy.");
            return;
        }

        Close(MonitoredGame.FromProcess(row.ProcessName, _monitor.TryGetExePath(row.Pid)));
    }

    private async void OnBrowse(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Chọn tệp game",
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("Chương trình")
                {
                    Patterns = OperatingSystem.IsWindows() ? ["*.exe"] : ["*"]
                }
            ]
        });

        if (files.Count == 0)
            return;

        var path = files[0].TryGetLocalPath();
        if (string.IsNullOrWhiteSpace(path))
        {
            ShowInfo("Không đọc được đường dẫn tệp này.");
            return;
        }

        Close(MonitoredGame.FromExecutable(path));
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(null);

    private void ShowInfo(string message)
    {
        InfoText.Text = message;
        InfoText.IsVisible = true;
    }

    private sealed class EmptyMonitor : IProcessMonitor
    {
        public static readonly EmptyMonitor Instance = new();
        public IReadOnlyList<ProcessSnapshot> Snapshot() => [];
        public string? TryGetExePath(int pid) => null;
        public int CloseMatching(IReadOnlyList<MonitoredGame> games) => 0;
    }
}

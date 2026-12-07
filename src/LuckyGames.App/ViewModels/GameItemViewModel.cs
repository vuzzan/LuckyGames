using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LuckyGames.Core.Models;

namespace LuckyGames.App.ViewModels;

public partial class GameItemViewModel : ObservableObject
{
    public string Id { get; set; } = "";
    public string ProcessName { get; set; } = "";
    public string? ExePath { get; set; }
    public IRelayCommand? RemoveCommand { get; set; }

    [ObservableProperty]
    public partial string DisplayName { get; set; } = "";

    [ObservableProperty]
    public partial bool IsRunning { get; set; }

    public string Detail => string.IsNullOrWhiteSpace(ExePath) ? ProcessName : ExePath!;

    public string StateText => IsRunning ? "Đang chạy" : "Không chạy";

    partial void OnIsRunningChanged(bool value) => OnPropertyChanged(nameof(StateText));

    public MonitoredGame ToGame() => new()
    {
        Id = Id,
        DisplayName = DisplayName,
        ProcessName = ProcessName,
        ExePath = ExePath
    };

    public static GameItemViewModel From(MonitoredGame game) => new()
    {
        Id = game.Id,
        DisplayName = game.DisplayName,
        ProcessName = game.ProcessName,
        ExePath = game.ExePath
    };
}

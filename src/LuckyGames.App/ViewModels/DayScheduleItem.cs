using CommunityToolkit.Mvvm.ComponentModel;

namespace LuckyGames.App.ViewModels;

public partial class DayScheduleItem : ObservableObject
{
    public DayScheduleItem(
        DayOfWeek day,
        string label,
        bool enabled,
        string startText,
        string endText,
        bool secondEnabled,
        string secondStartText,
        string secondEndText)
    {
        Day = day;
        Label = label;
        Enabled = enabled;
        StartText = startText;
        EndText = endText;
        SecondEnabled = secondEnabled;
        SecondStartText = secondStartText;
        SecondEndText = secondEndText;
    }

    public DayOfWeek Day { get; }
    public string Label { get; }

    [ObservableProperty] public partial bool Enabled { get; set; }
    [ObservableProperty] public partial string StartText { get; set; }
    [ObservableProperty] public partial string EndText { get; set; }
    [ObservableProperty] public partial bool SecondEnabled { get; set; }
    [ObservableProperty] public partial string SecondStartText { get; set; }
    [ObservableProperty] public partial string SecondEndText { get; set; }
}

using Avalonia.Controls;
using Avalonia.Interactivity;

namespace LuckyGames.App.Views;

public partial class PinWindow : Window
{
    private readonly Func<string, bool> _verify;

    public PinWindow() : this(_ => false, "Nhập PIN phụ huynh")
    {
    }

    public PinWindow(Func<string, bool> verify, string title)
    {
        _verify = verify;
        InitializeComponent();
        Title = title;
        PromptText.Text = title;
    }

    public static Task<bool> ShowAsync(Window owner, Func<string, bool> verify, string title)
    {
        var window = new PinWindow(verify, title);
        return window.ShowDialog<bool>(owner);
    }

    private void OnConfirm(object? sender, RoutedEventArgs e)
    {
        if (_verify(PinBox.Text ?? ""))
        {
            Close(true);
            return;
        }

        ErrorText.Text = "PIN chưa đúng.";
        ErrorText.IsVisible = true;
        PinBox.Focus();
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(false);
}

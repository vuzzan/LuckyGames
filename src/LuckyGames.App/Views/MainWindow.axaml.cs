using Avalonia.Controls;

namespace LuckyGames.App.Views;

public partial class MainWindow : Window
{
    private bool _allowExit;

    public MainWindow()
    {
        InitializeComponent();
    }

    public void PrepareForExit() => _allowExit = true;

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        if (!_allowExit)
        {
            e.Cancel = true;
            Hide();
        }

        base.OnClosing(e);
    }
}

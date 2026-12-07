using LuckyGames.Core.Models;

namespace LuckyGames.App.Services;

public interface IAppDialogs
{
    Task<bool> UnlockAsync(string title);

    Task<MonitoredGame?> PickGameAsync(IReadOnlyCollection<MonitoredGame> existing);

    void ShowMain();

    void Attention();

    void Exit();
}

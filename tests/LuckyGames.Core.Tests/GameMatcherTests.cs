using LuckyGames.Core.Matching;
using LuckyGames.Core.Models;

namespace LuckyGames.Core.Tests;

public class GameMatcherTests
{
    [Fact]
    public void Matches_PrefersExecutablePath()
    {
        var game = new MonitoredGame
        {
            Id = "1",
            ProcessName = "game",
            ExePath = @"C:\Games\Sky\game.exe"
        };

        Assert.True(GameMatcher.Matches(game, "other", @"C:/games/sky/game.exe"));
        Assert.False(GameMatcher.Matches(game, "game", @"D:\Games\game.exe"));
    }

    [Fact]
    public void Matches_FallsBackToProcessNameWhenPathIsMissing()
    {
        var byName = new MonitoredGame { Id = "1", ProcessName = "Notepad" };
        Assert.True(GameMatcher.Matches(byName, "notepad", null));

        var withPath = new MonitoredGame { Id = "2", ProcessName = "Notepad", ExePath = @"C:\Windows\notepad.exe" };
        Assert.True(GameMatcher.Matches(withPath, "notepad", null));
    }

    [Fact]
    public void RunningIds_SkipsThisProcessAndCountsEachGameOnce()
    {
        var games = new[]
        {
            new MonitoredGame { Id = "a", ProcessName = "one" },
            new MonitoredGame { Id = "b", ProcessName = "two" }
        };
        var processes = new[]
        {
            new ProcessSnapshot(1, "one", null),
            new ProcessSnapshot(2, "one", null),
            new ProcessSnapshot(3, "two", null)
        };

        var ids = GameMatcher.RunningIds(games, processes, selfPid: 3);
        Assert.Equal(["a"], ids);
    }
}

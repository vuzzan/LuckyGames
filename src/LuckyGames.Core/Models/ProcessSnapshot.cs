namespace LuckyGames.Core.Models;

public readonly record struct ProcessSnapshot(int Pid, string ProcessName, string? ExePath);

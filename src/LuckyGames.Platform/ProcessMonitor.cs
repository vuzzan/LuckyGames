using System.ComponentModel;
using System.Diagnostics;
using LuckyGames.Core.Matching;
using LuckyGames.Core.Models;
using LuckyGames.Core.Monitoring;

namespace LuckyGames.Platform;

public sealed class ProcessMonitor : IProcessMonitor
{
    public IReadOnlyList<ProcessSnapshot> Snapshot()
    {
        var list = new List<ProcessSnapshot>();
        foreach (var process in Process.GetProcesses())
        {
            try
            {
                string name;
                try
                {
                    name = process.ProcessName;
                }
                catch (InvalidOperationException)
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(name))
                    continue;

                list.Add(new ProcessSnapshot(process.Id, name, null));
            }
            finally
            {
                process.Dispose();
            }
        }

        return list;
    }

    public string? TryGetExePath(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            return TryExePath(process);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception or NotSupportedException)
        {
            return null;
        }
    }

    public int CloseMatching(IReadOnlyList<MonitoredGame> games)
    {
        if (games.Count == 0)
            return 0;

        var self = Environment.ProcessId;
        var closed = 0;
        foreach (var process in Process.GetProcesses())
        {
            try
            {
                if (process.Id == self)
                    continue;

                string name;
                try
                {
                    name = process.ProcessName;
                }
                catch (InvalidOperationException)
                {
                    continue;
                }

                if (!games.Any(game => string.Equals(game.ProcessName, name, StringComparison.OrdinalIgnoreCase)))
                    continue;

                if (!games.Any(game => GameMatcher.Matches(game, name, TryExePath(process))))
                    continue;

                process.Kill(entireProcessTree: true);
                closed++;
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or NotSupportedException)
            {
            }
            finally
            {
                process.Dispose();
            }
        }

        return closed;
    }

    private static string? TryExePath(Process process)
    {
        try
        {
            if (OperatingSystem.IsLinux())
            {
                var link = $"/proc/{process.Id}/exe";
                return File.ResolveLinkTarget(link, returnFinalTarget: true)?.FullName;
            }

            return process.MainModule?.FileName;
        }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or NotSupportedException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}

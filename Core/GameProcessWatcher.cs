// ═══════════════════════════════════════════════════════════════
// File        : GameProcessWatcher.cs (.cs)
// Description : Polls GTA5/PlayGTAV processes with sub-second cadence and fast absent detection.
// ───────────────────────────────────────────────────────────────
// Author      : DeZ4p
// Telegram    : https://t.me/DeZ4p
// GitHub      : https://github.com/DeZ4p
// Email       : babak.inj3ct0r@gmail.com
// ═══════════════════════════════════════════════════════════════
using System.Diagnostics;

namespace GtaVPlayApp.Core;

public enum WatchOutcome
{
    /// <summary>The game ran at some point and every monitored process is now gone.</summary>
    GameExited,

    /// <summary>No monitored process ever appeared (launch failure / immediate crash).</summary>
    NeverStarted,
}

/// <summary>
/// Watches the game across launcher→game handoffs. Design notes:
/// - Startup grace: the launcher may take a moment to spawn GTA5.exe, so absence is ignored
///   until the first sighting or the grace window elapses.
/// - Absent threshold: after a sighting, all monitored processes must stay gone for ~1.5 s
///   before the session counts as finished — polling every 500 ms means a Task Manager kill
///   triggers the date restore in about 2 seconds (v1.1.0 target: under 2 s, max 5 s).
/// </summary>
public sealed class GameProcessWatcher
{
    // Sub-second polling + a ~1.5 s absent window: the date flips back within ~2 s of the
    // game process disappearing (well under the 5 s maximum requested for v1.1.0).
    public const int PollIntervalMs = 500;
    public const int StartupGraceMs = 30_000;
    public const int RequiredAbsentMs = 1_500;

    private static readonly string[] ProcessNames = ["GTA5", "PlayGTAV"];

    /// <summary>True when any monitored game process is currently running.</summary>
    public static bool IsAnyGameRunning() => FindRunningProcessName() is not null;

    /// <summary>Returns the name of a running monitored process, or null.</summary>
    public static string? FindRunningProcessName()
    {
        foreach (string name in ProcessNames)
        {
            Process[] processes;
            try
            {
                processes = Process.GetProcessesByName(name);
            }
            catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException)
            {
                Trace.WriteLine($"[GtaVPlayApp] Process query for '{name}' failed: {ex.Message}");
                continue;
            }

            try
            {
                if (processes.Length > 0)
                {
                    return name;
                }
            }
            finally
            {
                foreach (Process process in processes)
                {
                    process.Dispose();
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Polls until the session ends. Throws <see cref="OperationCanceledException"/> when cancelled
    /// (manual restore / shutdown). <paramref name="launchedTickMs"/> is Environment.TickCount64 at
    /// launch so the grace window is immune to the date change itself.
    /// </summary>
    public async Task<WatchOutcome> WatchAsync(
        long launchedTickMs,
        Action<string> onProcessSeen,
        Action? onWaitingNotice,
        CancellationToken cancellationToken)
    {
        bool everSeen = false;
        bool waitingNoticed = false;
        int absentMs = 0;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            string? running = FindRunningProcessName();
            if (running is not null)
            {
                if (!everSeen)
                {
                    everSeen = true;
                    onProcessSeen(running);
                }

                absentMs = 0;
            }
            else
            {
                long sinceLaunchMs = Environment.TickCount64 - launchedTickMs;
                if (!everSeen && sinceLaunchMs < StartupGraceMs)
                {
                    if (!waitingNoticed)
                    {
                        waitingNoticed = true;
                        onWaitingNotice?.Invoke();
                    }
                }
                else
                {
                    absentMs += PollIntervalMs;
                    if (absentMs >= RequiredAbsentMs)
                    {
                        return everSeen ? WatchOutcome.GameExited : WatchOutcome.NeverStarted;
                    }
                }
            }

            await Task.Delay(PollIntervalMs, cancellationToken);
        }
    }
}

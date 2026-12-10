// ═══════════════════════════════════════════════════════════════
// File        : SystemTimeService.cs (.cs)
// Description : Disables automatic time sync, sets the game date, and restores/clock-syncs afterwards.
// ───────────────────────────────────────────────────────────────
// Author      : DeZ4p
// Telegram    : https://t.me/DeZ4p
// GitHub      : https://github.com/DeZ4p
// Email       : babak.inj3ct0r@gmail.com
// ═══════════════════════════════════════════════════════════════
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace GtaVPlayApp.Core;

/// <summary>Outcome of a restore/sync attempt; flags are combined by the view-model.</summary>
public sealed class RestoreReport
{
    public bool TimeSet { get; init; }
    public bool ServiceRestored { get; init; }
    public bool Resynced { get; init; }
    public string Detail { get; init; } = string.Empty;
}

/// <summary>
/// All system-clock operations for the launcher.
/// Windows requires administrator rights (SeSystemtime) for these calls — the app manifest enforces elevation.
/// </summary>
public sealed class SystemTimeService
{
    /// <summary>w32time Start=4 means "Disabled" — the same state the Settings toggle produces.</summary>
    public const int StartDisabledValue = 4;

    private const string W32TimeServiceName = "w32time";
    private const string W32TimeRegistryPath = @"SYSTEM\CurrentControlSet\Services\w32time";
    private const int CommandTimeoutMs = 20_000;

    // ─────────────── configuration ───────────────

    public int ReadW32TimeStart()
    {
        using RegistryKey? key = Registry.LocalMachine.OpenSubKey(W32TimeRegistryPath);
        if (key?.GetValue("Start") is int start)
        {
            return start;
        }

        throw new InvalidOperationException("Could not read the Windows Time service configuration (w32time\\Start).");
    }

    public void WriteW32TimeStart(int startValue)
    {
        using RegistryKey key = Registry.LocalMachine.OpenSubKey(W32TimeRegistryPath, writable: true)
            ?? throw new InvalidOperationException("Cannot open the Windows Time service key for writing.");
        key.SetValue("Start", startValue, RegistryValueKind.DWord);
    }

    public bool IsServiceRunning()
    {
        (int exitCode, string output) = Run("sc.exe", "query " + W32TimeServiceName);
        return exitCode == 0 && output.Contains("RUNNING", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Step 1 of the game flow: take the clock out of automatic mode (disable + stop w32time).</summary>
    public void DisableAutomaticTime()
    {
        WriteW32TimeStart(StartDisabledValue);
        StopServiceBestEffort();
    }

    // ─────────────── date mutation ───────────────

    /// <summary>
    /// Sets only the calendar date to <paramref name="targetDate"/> while keeping the current
    /// time-of-day — identical behavior to the original "date 10-18-2017" batch command.
    /// </summary>
    public void SetLocalDate(DateTime targetDate)
    {
        DateTime timeOfDaySource = DateTime.Now; // still the real clock at this point
        var time = new NativeMethods.SystemTime
        {
            Year = (ushort)targetDate.Year,
            Month = (ushort)targetDate.Month,
            DayOfWeek = (ushort)targetDate.DayOfWeek,
            Day = (ushort)targetDate.Day,
            Hour = (ushort)timeOfDaySource.Hour,
            Minute = (ushort)timeOfDaySource.Minute,
            Second = (ushort)timeOfDaySource.Second,
            Milliseconds = (ushort)timeOfDaySource.Millisecond,
        };

        if (!NativeMethods.SetLocalTime(ref time))
        {
            int error = Marshal.GetLastWin32Error();
            throw new Win32Exception(error, "SetLocalTime failed while applying the game date.");
        }

        DateTime readBack = DateTime.Now;
        if (readBack.Date != targetDate.Date)
        {
            throw new InvalidOperationException(
                $"Date verification failed: expected {targetDate:yyyy-MM-dd}, read back {readBack:yyyy-MM-dd}.");
        }
    }

    // ─────────────── restore paths ───────────────

    /// <summary>
    /// Full restore from a snapshot: put the clock back (monotonic estimate), restore the exact
    /// original w32time configuration, restart the service, and optionally force a network resync.
    /// Never throws — every step is reported through <see cref="RestoreReport"/>.
    /// </summary>
    public RestoreReport Restore(RestoreSnapshot snapshot, bool forceResync)
    {
        DateTime target = snapshot.EstimateOriginalLocalTimeNow();
        bool timeSet = TrySetLocalTime(target, out string timeError);

        bool serviceRestored = true;
        string serviceError = string.Empty;
        try
        {
            WriteW32TimeStart(snapshot.OriginalW32TimeStart);
        }
        catch (Exception ex)
        {
            serviceRestored = false;
            serviceError = ex.Message;
            Trace.WriteLine($"[GtaVPlayApp] w32time Start restore failed: {ex.Message}");
        }

        if (snapshot.OriginalW32TimeStart != StartDisabledValue)
        {
            try
            {
                StartServiceBestEffort();
            }
            catch (Exception ex)
            {
                serviceRestored = false;
                serviceError = ex.Message;
                Trace.WriteLine($"[GtaVPlayApp] w32time start failed: {ex.Message}");
            }
        }

        bool resynced = false;
        if (forceResync && snapshot.OriginalW32TimeStart != StartDisabledValue)
        {
            resynced = TryResyncWithRetry();
        }

        return new RestoreReport
        {
            TimeSet = timeSet,
            ServiceRestored = serviceRestored,
            Resynced = resynced,
            Detail = timeSet ? string.Empty : timeError + (serviceError.Length > 0 ? " | " + serviceError : string.Empty),
        };
    }

    /// <summary>Snapshot-less sync: start the service if it is stopped, then force an NTP resync.</summary>
    public RestoreReport SyncClock()
    {
        bool serviceRestored = true;
        try
        {
            StartServiceBestEffort();
        }
        catch (Exception ex)
        {
            serviceRestored = false;
            Trace.WriteLine($"[GtaVPlayApp] w32time start during sync failed: {ex.Message}");
        }

        bool resynced = TryResyncWithRetry();
        return new RestoreReport
        {
            TimeSet = resynced,
            ServiceRestored = serviceRestored,
            Resynced = resynced,
            Detail = serviceRestored ? string.Empty : "Windows Time service could not be started.",
        };
    }

    /// <summary>Explicitly re-enables automatic time (Start=2) and syncs — only after user confirmation.</summary>
    public RestoreReport EnableAutomaticAndResync()
    {
        try
        {
            WriteW32TimeStart(2); // 2 = SERVICE_AUTO_START
            StartServiceBestEffort();
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"[GtaVPlayApp] Enable automatic time failed: {ex.Message}");
            return new RestoreReport
            {
                TimeSet = false,
                ServiceRestored = false,
                Resynced = false,
                Detail = ex.Message,
            };
        }

        bool resynced = TryResyncWithRetry();
        return new RestoreReport
        {
            TimeSet = resynced,
            ServiceRestored = true,
            Resynced = resynced,
            Detail = resynced ? string.Empty : "NTP resync did not succeed.",
        };
    }

    // ─────────────── internals ───────────────

    private static bool TrySetLocalTime(DateTime value, out string error)
    {
        var time = new NativeMethods.SystemTime
        {
            Year = (ushort)value.Year,
            Month = (ushort)value.Month,
            DayOfWeek = (ushort)value.DayOfWeek,
            Day = (ushort)value.Day,
            Hour = (ushort)value.Hour,
            Minute = (ushort)value.Minute,
            Second = (ushort)value.Second,
            Milliseconds = (ushort)value.Millisecond,
        };

        if (NativeMethods.SetLocalTime(ref time))
        {
            error = string.Empty;
            return true;
        }

        int win32Error = Marshal.GetLastWin32Error();
        error = new Win32Exception(win32Error).Message;
        return false;
    }

    private void StopServiceBestEffort()
    {
        (int exitCode, string output) = Run("sc.exe", "stop " + W32TimeServiceName, tolerate: [0, 1062]);
        if (exitCode != 0 && !output.Contains("1062"))
        {
            throw new InvalidOperationException($"Stopping the Windows Time service failed: {output.Trim()}");
        }
    }

    private void StartServiceBestEffort()
    {
        (int exitCode, string output) = Run("sc.exe", "start " + W32TimeServiceName, tolerate: [0, 1056]);
        if (exitCode != 0 && !output.Contains("1056") && !output.Contains("already running", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Starting the Windows Time service failed: {output.Trim()}");
        }
    }

    private bool TryResyncWithRetry()
    {
        // The service may need a moment after (re)start before it accepts a resync request.
        for (int attempt = 1; attempt <= 2; attempt++)
        {
            try
            {
                (int exitCode, string output) = Run("w32tm.exe", "/resync /force");
                if (exitCode == 0)
                {
                    return true;
                }

                Trace.WriteLine($"[GtaVPlayApp] w32tm attempt {attempt} returned {exitCode}: {output.Trim()}");
            }
            catch (Exception ex) when (ex is InvalidOperationException or TimeoutException or Win32Exception)
            {
                Trace.WriteLine($"[GtaVPlayApp] w32tm attempt {attempt} failed: {ex.Message}");
            }

            if (attempt == 1)
            {
                Thread.Sleep(1_500);
            }
        }

        return false;
    }

    /// <summary>
    /// Runs a short-lived system command with redirected output.
    /// Output is drained asynchronously before waiting so a full pipe buffer can never deadlock.
    /// </summary>
    private static (int ExitCode, string Output) Run(string fileName, string arguments, int[]? tolerate = null)
    {
        var startInfo = new ProcessStartInfo(fileName, arguments)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        using Process process = Process.Start(startInfo)
            ?? throw new InvalidOperationException($"Failed to start '{fileName}'.");

        Task<string> standardOutput = process.StandardOutput.ReadToEndAsync();
        Task<string> standardError = process.StandardError.ReadToEndAsync();

        if (!process.WaitForExit(CommandTimeoutMs))
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
            {
                Trace.WriteLine($"[GtaVPlayApp] Killing timed-out '{fileName}' failed: {ex.Message}");
            }

            throw new TimeoutException($"'{fileName} {arguments}' did not finish within {CommandTimeoutMs} ms.");
        }

        Task.WaitAll(standardOutput, standardError);
        string output = standardOutput.Result + standardError.Result;

        if (tolerate is not null && tolerate.Contains(process.ExitCode))
        {
            return (0, output);
        }

        return (process.ExitCode, output);
    }
}

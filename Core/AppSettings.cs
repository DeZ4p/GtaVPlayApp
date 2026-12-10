// ═══════════════════════════════════════════════════════════════
// File        : AppSettings.cs (.cs)
// Description : Persisted user settings model — path, language, target date, feature toggles.
// ───────────────────────────────────────────────────────────────
// Author      : DeZ4p
// Telegram    : https://t.me/DeZ4p
// GitHub      : https://github.com/DeZ4p
// Email       : babak.inj3ct0r@gmail.com
// ═══════════════════════════════════════════════════════════════
namespace GtaVPlayApp.Core;

public sealed class AppSettings
{
    public string GamePath { get; set; } = SettingsService.DefaultGamePath;

    /// <summary>"en" (default) or "fa" — the user's explicit choice, persisted forever.</summary>
    public string Language { get; set; } = "en";

    /// <summary>Game date in ISO format (yyyy-MM-dd).</summary>
    public string TargetDate { get; set; } = SettingsService.DefaultTargetDate;

    public bool AutoStartWithWindows { get; set; }

    public bool AutoMinimizeToTray { get; set; } = true;

    public bool HotkeyEnabled { get; set; } = true;

    /// <summary>Keep the window above other windows (handy while the game boots).</summary>
    public bool AlwaysOnTop { get; set; }

    /// <summary>Show a tray balloon when a session finishes and the clock is restored.</summary>
    public bool NotificationsEnabled { get; set; } = true;

    /// <summary>Quit the launcher automatically after a successful restore at session end.</summary>
    public bool CloseAfterRestore { get; set; }

    /// <summary>Start the launcher hidden in the system tray (opt-in, §25.2 settings).</summary>
    public bool StartMinimized { get; set; }

    /// <summary>"dark" (default) or "light" — a persisted theme choice, not an OS guess.</summary>
    public string Theme { get; set; } = "dark";

    /// <summary>Chart window in days: 7, 30, 90, 270, 365 or 730.</summary>
    public int ChartRangeDays { get; set; } = 7;

    /// <summary>Chart metric: 0 = play time, 1 = session count, 2 = average per day.</summary>
    public int ChartMetric { get; set; }

    /// <summary>Lifetime counters that power the statistics card.</summary>
    public int TotalLaunches { get; set; }

    public long TotalPlaySeconds { get; set; }

    /// <summary>ISO-8601 UTC timestamp of the last successful launch ("" = never).</summary>
    public string LastPlayedUtc { get; set; } = string.Empty;

    /// <summary>Restored window bounds (0 = never saved; applied only when on-screen).</summary>
    public double WindowLeft { get; set; }

    public double WindowTop { get; set; }

    public double WindowWidth { get; set; }

    public double WindowHeight { get; set; }

    public bool WindowMaximized { get; set; }
}

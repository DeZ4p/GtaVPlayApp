// ═══════════════════════════════════════════════════════════════
// File        : SettingsService.cs (.cs)
// Description : Loads and atomically saves launcher settings as JSON under LocalApplicationData.
// ───────────────────────────────────────────────────────────────
// Author      : DeZ4p
// Telegram    : https://t.me/DeZ4p
// GitHub      : https://github.com/DeZ4p
// Email       : babak.inj3ct0r@gmail.com
// ═══════════════════════════════════════════════════════════════
using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace GtaVPlayApp.Core;

public sealed class SettingsService
{
    public const string DefaultGamePath = @"D:\Games\Grand Theft Auto V\PlayGTAV.exe";
    public const string DefaultTargetDate = "2017-10-18";

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly string _filePath;

    private SettingsService(string filePath, AppSettings settings)
    {
        _filePath = filePath;
        GamePath = settings.GamePath;
        Language = settings.Language;
        TargetDate = settings.TargetDate;
        AutoStartWithWindows = settings.AutoStartWithWindows;
        AutoMinimizeToTray = settings.AutoMinimizeToTray;
        HotkeyEnabled = settings.HotkeyEnabled;
        WindowLeft = settings.WindowLeft;
        WindowTop = settings.WindowTop;
        WindowWidth = settings.WindowWidth;
        WindowHeight = settings.WindowHeight;
        WindowMaximized = settings.WindowMaximized;
        StartMinimized = settings.StartMinimized;
        TotalLaunches = settings.TotalLaunches;
        TotalPlaySeconds = settings.TotalPlaySeconds;
        LastPlayedUtc = settings.LastPlayedUtc ?? string.Empty;
        AlwaysOnTop = settings.AlwaysOnTop;
        NotificationsEnabled = settings.NotificationsEnabled;
        CloseAfterRestore = settings.CloseAfterRestore;
        Theme = settings.Theme ?? "dark";
        ChartRangeDays = settings.ChartRangeDays;
        ChartMetric = settings.ChartMetric is 1 or 2 ? settings.ChartMetric : 0;

    }

    public string GamePath { get; private set; }
    public string Language { get; private set; }
    public string TargetDate { get; private set; }
    public bool AutoStartWithWindows { get; private set; }
    public bool AutoMinimizeToTray { get; private set; }
    public bool HotkeyEnabled { get; private set; }
    public double WindowLeft { get; private set; }
    public double WindowTop { get; private set; }
    public double WindowWidth { get; private set; }
    public double WindowHeight { get; private set; }
    public bool WindowMaximized { get; private set; }
    public bool StartMinimized { get; private set; }
    public int TotalLaunches { get; private set; }
    public long TotalPlaySeconds { get; private set; }
    public string LastPlayedUtc { get; private set; } = string.Empty;
    public bool AlwaysOnTop { get; private set; }
    public bool NotificationsEnabled { get; private set; } = true;
    public bool CloseAfterRestore { get; private set; }
    public string Theme { get; private set; } = "dark";
    public int ChartRangeDays { get; private set; } = 7;
    public int ChartMetric { get; private set; }

    /// <summary>Absolute path of the settings file (used by the diagnostics report).</summary>
    public static string SettingsFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "GtaVPlayApp",
        "settings.json");

    /// <summary>Loads settings from %LOCALAPPDATA%\GtaVPlayApp\settings.json, falling back to defaults.</summary>
    public static SettingsService Load()
    {
        string directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GtaVPlayApp");
        string filePath = Path.Combine(directory, "settings.json");
        AppSettings settings = new();

        try
        {
            if (File.Exists(filePath))
            {
                AppSettings? loaded = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(filePath), JsonOptions);
                if (loaded is not null)
                {
                    settings = loaded;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            // Corrupt or unreadable settings must never block the launcher.
            Trace.WriteLine($"[GtaVPlayApp] Settings load failed, using defaults: {ex.Message}");
        }

        if (string.IsNullOrWhiteSpace(settings.GamePath))
        {
            settings.GamePath = DefaultGamePath;
        }

        if (string.IsNullOrWhiteSpace(settings.TargetDate))
        {
            settings.TargetDate = DefaultTargetDate;
        }

        return new SettingsService(filePath, settings);
    }

    public void UpdateGamePath(string path) => Update(s => s.GamePath = path?.Trim() ?? string.Empty);

    public void UpdateLanguage(string language) =>
        Update(s => s.Language = string.Equals(language, "fa", StringComparison.OrdinalIgnoreCase) ? "fa" : "en");

    public void UpdateTargetDate(string isoDate) => Update(s => s.TargetDate = isoDate);

    public void UpdateAutoStart(bool enabled) => Update(s => s.AutoStartWithWindows = enabled);

    public void UpdateAutoMinimizeToTray(bool enabled) => Update(s => s.AutoMinimizeToTray = enabled);

    public void UpdateHotkey(bool enabled) => Update(s => s.HotkeyEnabled = enabled);

    public void UpdateWindowBounds(double left, double top, double width, double height, bool maximized) =>
        Update(s =>
        {
            s.WindowLeft = left;
            s.WindowTop = top;
            s.WindowWidth = width;
            s.WindowHeight = height;
            s.WindowMaximized = maximized;
        });

    public void UpdateStartMinimized(bool enabled) => Update(s => s.StartMinimized = enabled);

    public void UpdateAlwaysOnTop(bool enabled) => Update(s => s.AlwaysOnTop = enabled);

    public void UpdateNotifications(bool enabled) => Update(s => s.NotificationsEnabled = enabled);

    public void UpdateCloseAfterRestore(bool enabled) => Update(s => s.CloseAfterRestore = enabled);

    public void UpdateTheme(string theme) =>
        Update(s => s.Theme = string.Equals(theme, "light", StringComparison.OrdinalIgnoreCase) ? "light" : "dark");

    public void UpdateChartRangeDays(int days) => Update(s => s.ChartRangeDays = days);

    public void UpdateChartMetric(int metric) => Update(s => s.ChartMetric = metric);

    public void UpdateStatistics(int launches, long playSeconds, string lastPlayedUtc) =>
        Update(s =>
        {
            s.TotalLaunches = launches;
            s.TotalPlaySeconds = playSeconds;
            s.LastPlayedUtc = lastPlayedUtc ?? string.Empty;
        });

    /// <summary>Restores every user-facing value to its factory default (keeps the file valid).</summary>
    public void ResetToDefaults() =>
        Update(s =>
        {
            s.GamePath = DefaultGamePath;
            s.TargetDate = DefaultTargetDate;
            s.AutoStartWithWindows = false;
            s.AutoMinimizeToTray = true;
            s.HotkeyEnabled = true;
            s.StartMinimized = false;
            s.TotalLaunches = 0;
            s.TotalPlaySeconds = 0;
            s.LastPlayedUtc = string.Empty;
            s.AlwaysOnTop = false;
            s.NotificationsEnabled = true;
            s.CloseAfterRestore = false;
        });

    /// <summary>Writes the current settings to a user-chosen file (backup).</summary>
    public bool ExportTo(string filePath)
    {
        try
        {
            string? directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(filePath, JsonSerializer.Serialize(Snapshot(), JsonOptions));
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            Trace.WriteLine($"[GtaVPlayApp] Settings export failed: {ex.Message}");
            return false;
        }
    }

    /// <summary>Applies a previously exported settings file; every field is validated before use.</summary>
    public bool ImportFrom(string filePath)
    {
        try
        {
            if (!File.Exists(filePath))
            {
                return false;
            }

            AppSettings? imported = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(filePath), JsonOptions);
            if (imported is null)
            {
                return false;
            }

            Update(s =>
            {
                if (!string.IsNullOrWhiteSpace(imported.GamePath))
                {
                    s.GamePath = imported.GamePath.Trim();
                }

                if (DateTime.TryParseExact(
                        imported.TargetDate,
                        "yyyy-MM-dd",
                        System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.None,
                        out _))
                {
                    s.TargetDate = imported.TargetDate;
                }

                s.Language = string.Equals(imported.Language, "fa", StringComparison.OrdinalIgnoreCase) ? "fa" : "en";
                s.AutoStartWithWindows = imported.AutoStartWithWindows;
                s.AutoMinimizeToTray = imported.AutoMinimizeToTray;
                s.HotkeyEnabled = imported.HotkeyEnabled;
                s.StartMinimized = imported.StartMinimized;
                s.TotalLaunches = Math.Max(0, imported.TotalLaunches);
                s.TotalPlaySeconds = Math.Max(0, imported.TotalPlaySeconds);
                s.LastPlayedUtc = imported.LastPlayedUtc ?? string.Empty;
                s.AlwaysOnTop = imported.AlwaysOnTop;
                s.NotificationsEnabled = imported.NotificationsEnabled;
                s.CloseAfterRestore = imported.CloseAfterRestore;
            });

            return true;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException or ArgumentException)
        {
            Trace.WriteLine($"[GtaVPlayApp] Settings import failed: {ex.Message}");
            return false;
        }
    }

    private AppSettings Snapshot() => new()
    {
        GamePath = GamePath,
        Language = Language,
        TargetDate = TargetDate,
        AutoStartWithWindows = AutoStartWithWindows,
        AutoMinimizeToTray = AutoMinimizeToTray,
        HotkeyEnabled = HotkeyEnabled,
        WindowLeft = WindowLeft,
        WindowTop = WindowTop,
        WindowWidth = WindowWidth,
        WindowHeight = WindowHeight,
        WindowMaximized = WindowMaximized,
        StartMinimized = StartMinimized,
        TotalLaunches = TotalLaunches,
        TotalPlaySeconds = TotalPlaySeconds,
        LastPlayedUtc = LastPlayedUtc,
        AlwaysOnTop = AlwaysOnTop,
        NotificationsEnabled = NotificationsEnabled,
        CloseAfterRestore = CloseAfterRestore,
    };

    private void Update(Action<AppSettings> mutate)
    {
        AppSettings snapshot = Snapshot();

        mutate(snapshot);

        GamePath = snapshot.GamePath;
        Language = snapshot.Language;
        TargetDate = snapshot.TargetDate;
        AutoStartWithWindows = snapshot.AutoStartWithWindows;
        AutoMinimizeToTray = snapshot.AutoMinimizeToTray;
        HotkeyEnabled = snapshot.HotkeyEnabled;
        WindowLeft = snapshot.WindowLeft;
        WindowTop = snapshot.WindowTop;
        WindowWidth = snapshot.WindowWidth;
        WindowHeight = snapshot.WindowHeight;
        WindowMaximized = snapshot.WindowMaximized;
        StartMinimized = snapshot.StartMinimized;
        TotalLaunches = snapshot.TotalLaunches;
        TotalPlaySeconds = snapshot.TotalPlaySeconds;
        LastPlayedUtc = snapshot.LastPlayedUtc ?? string.Empty;
        AlwaysOnTop = snapshot.AlwaysOnTop;
        NotificationsEnabled = snapshot.NotificationsEnabled;
        CloseAfterRestore = snapshot.CloseAfterRestore;

        Save(snapshot);
    }

    /// <summary>Atomic write (temp file + replace) so a crash can never corrupt the settings file.</summary>
    private void Save(AppSettings settings)
    {
        try
        {
            string? directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string tempPath = _filePath + ".tmp";
            File.WriteAllText(tempPath, JsonSerializer.Serialize(settings, JsonOptions));
            File.Move(tempPath, _filePath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Trace.WriteLine($"[GtaVPlayApp] Settings save failed: {ex.Message}");
        }
    }
}

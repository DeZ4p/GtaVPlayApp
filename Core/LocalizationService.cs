// ═══════════════════════════════════════════════════════════════
// File        : LocalizationService.cs (.cs)
// Description : In-app bilingual (en/fa) string table with live switching and RTL/LTR control.
// ───────────────────────────────────────────────────────────────
// Author      : DeZ4p
// Telegram    : https://t.me/DeZ4p
// GitHub      : https://github.com/DeZ4p
// Email       : babak.inj3ct0r@gmail.com
// ═══════════════════════════════════════════════════════════════
using System.Globalization;

namespace GtaVPlayApp.Core;

/// <summary>
/// Provides localized strings through an indexer so XAML can bind with {Binding Loc[Key]}.
/// Default language is English; the user's choice persists and survives restarts.
/// Raising PropertyChanged("Item[]") refreshes every indexer binding at once.
/// </summary>
public sealed class LocalizationService : ObservableObject
{
    private string _language;

    public LocalizationService(string language)
    {
        _language = Normalize(language);
        PersianFormat.UsePersianDigits = _language == "fa";
    }

    /// <summary>Raised after a successful language change (used to rebuild tray menus).</summary>
    public event Action? LanguageChanged;

    public string Language => _language;

    /// <summary>True for Persian — drives the window FlowDirection binding.</summary>
    public bool IsRtl => _language == "fa";

    /// <summary>Label of the language the user can switch to.</summary>
    public string SwitchTargetLabel => _language == "fa" ? "English" : "فارسی";

    public string this[string key]
    {
        get
        {
            Dictionary<string, string> table = _language == "fa" ? Persian : English;
            if (table.TryGetValue(key, out string? value))
            {
                return value;
            }

            // Fall back to English, then to the key itself so gaps are visible, never silent.
            if (English.TryGetValue(key, out string? fallback))
            {
                return fallback;
            }

            return key;
        }
    }

    public void SetLanguage(string language)
    {
        string normalized = Normalize(language);
        if (normalized == _language)
        {
            return;
        }

        _language = normalized;
        PersianFormat.UsePersianDigits = _language == "fa";
        OnPropertyChanged("Item[]");
        OnPropertyChanged(nameof(IsRtl));
        OnPropertyChanged(nameof(SwitchTargetLabel));
        LanguageChanged?.Invoke();
    }

    private static string Normalize(string? language) =>
        string.Equals(language, "fa", StringComparison.OrdinalIgnoreCase) ? "fa" : "en";

    // ═══════════ String tables ═══════════

    private static readonly Dictionary<string, string> English = new()
    {
        // ── chrome / header
        ["App.Tagline"] = "GTA V launcher — automatic date, one-click start, safe clock restore",
        ["Btn.Language"] = "فارسی",
        ["Btn.About"] = "About Us",
        ["Header.AppTitle"] = "GTA V Play App",
        ["Header.OS"] = "Windows 10/11",
        ["Nav.Dashboard"] = "Dashboard",
        ["Nav.Reports"] = "Log & history",
        ["Quick.Title"] = "Quick controls",

        // ── hero / actions
        ["Hero.Tagline"] = "Automatic date setup · one-click launch · safe clock restore",
        ["Hero.Eyebrow"] = "SYSTEM-CLOCK FIX · ERROR CODE 0",
        ["Hero.Title"] = "Launch GTA V without Error Code 0",
        ["Hero.Subtitle"] = "The launcher sets the game date, disables automatic time, watches the process and puts your clock back — even if the app crashes mid-session.",
        ["Hero.Chip"] = "Fixes Error Code 0 automatically",
        ["Btn.Launch"] = "Launch Game",
        ["Btn.Restore"] = "Restore Windows Date",
        ["Btn.Browse"] = "Browse…",
        ["Btn.SavePath"] = "Save Path",
        ["Btn.Clear"] = "Clear",
        ["Btn.OpenFolder"] = "Open folder",
        ["Btn.TestPath"] = "Check installation",

        // ── stats
        ["Stat.SystemDate"] = "System date",
        ["Stat.TargetDate"] = "Target date (game)",
        ["Stat.GameStatus"] = "Game status",
        ["Stats.Logged"] = "Logged",
        ["Stats.LastSync"] = "Last sync",
        ["Stats.Date"] = "Game date",

        // ── past-date warning
        ["Warn.DatePast"] = "The system date is set in the past. Press “Restore Windows Date” to fix it.",

        // ── path card
        ["Path.Title"] = "Game path (PlayGTAV.exe)",
        ["Path.Valid"] = "✓ Valid path",
        ["Path.NotFound"] = "File not found",
        ["Path.Invalid"] = "Invalid path",
        ["Path.NotSet"] = "Path not set",
        ["Path.TestOk"] = "Launch file found: {0}",
        ["Path.TestMissing"] = "Launch file not found — check the Windows Defender quarantine",
        ["Path.Tooltip"] = "Full path to PlayGTAV.exe, e. D:\\Games\\Grand Theft Auto V\\PlayGTAV.exe",

        // ── status card
        ["Status.Title"] = "App status",
        ["Status.Idle"] = "Ready",
        ["Status.Preparing"] = "Setting the date…",
        ["Status.Launching"] = "Launching the game…",
        ["Status.Monitoring"] = "Monitoring the game…",
        ["Status.GameRunning"] = "Game is running",
        ["Status.Restoring"] = "Restoring the date…",
        ["Status.Restored"] = "✓ Date restored",
        ["Status.Error"] = "Error",
        ["Status.TimeDiff"] = "Time difference",
        ["Row.AutoTime"] = "Automatic date",
        ["Row.GameProcess"] = "Game process",
        ["Row.SessionTime"] = "Session time",
        ["Auto.On"] = "On",
        ["Auto.Off"] = "Off",
        ["Auto.Unknown"] = "Unknown",
        ["Game.Running"] = "Running",
        ["Game.Closed"] = "Closed",

        // ── log / footer / art
        ["Log.Title"] = "Activity log",
        ["Log.Empty"] = "No activity yet — launch the game to start the log",
        ["Log.OpenFolderFailed"] = "Could not open the folder: {0}",
        ["Footer.Auto"] = "The Windows clock is restored automatically the moment the game fully exits — even from Task Manager.",
        ["Footer.Tray"] = "You can minimize this window — the app keeps watching from the system tray.",
        ["Art.Caption"] = "Los Santos — the world of GTA V",

        // ── settings card
        ["Set.Title"] = "Settings",
        ["Set.Language"] = "Language",
        ["Set.TargetDate"] = "Game date (yyyy-MM-dd)",
        ["Set.TargetDateHint"] = "Date used for the game session. Default: 2017-10-18",
        ["Set.AutoSet"] = "Set the game date automatically on launch",
        ["Set.PickDate"] = "Pick date",
        ["Set.AutoStart"] = "Start with Windows",
        ["Set.AutoTray"] = "Minimize to tray while the game runs",
        ["Set.Hotkey"] = "Launch hotkey: Ctrl+Alt+L (works anywhere)",
        ["Set.History"] = "Session history",
        ["Set.HistoryEmpty"] = "No sessions yet",
        ["Set.HistoryClear"] = "Clear",

        // ── tray
        ["Tray.Show"] = "Show",
        ["Tray.Restore"] = "Restore date",
        ["Tray.Exit"] = "Exit",
        ["Tray.BalloonSession"] = "Watching continues — the date is restored after the game closes.",
        ["Tray.BalloonRestored"] = "✓ The Windows date has been restored.",

        // ── dialogs
        ["Msg.RestoreConfirm"] = "The game is running. Restoring the date may break the game.\nDo you want to continue?",
        ["Msg.AutoTimeEnable"] = "Automatic Windows time is turned off. Turn it on to update the clock?",
        ["Msg.ExitConfirm"] = "The game is running. On exit, watching stops and the date is restored on the next launch.\nExit now?",
        ["Msg.AutoTimeGuidance"] = "To update the clock, turn on “Set time automatically” in Windows Settings → Time & Language.",
        ["Msg.StartupNoSync"] = "Automatic time is off, so the clock cannot be restored automatically.",
        ["Msg.UnexpectedError"] = "An unexpected error occurred:\n{0}\n\nIf the game date was already changed, reopen the app — it will restore the clock automatically.",

        // ── activity log lines
        ["Log.Started"] = "App started — ready to launch",
        ["Log.AutoTimeOff"] = "✓ Automatic Windows time disabled",
        ["Log.DateSet"] = "✓ System date set to {0}",
        ["Log.GameLaunched"] = "▶ Game launched — watching processes…",
        ["Log.ProcessSeen"] = "● Game process detected: {0}",
        ["Log.WaitingStart"] = "Waiting for the game process to start…",
        ["Log.GameClosed"] = "✓ Game fully closed",
        ["Log.NeverStarted"] = "The game process never started",
        ["Log.Resynced"] = "✓ Clock updated over the network",
        ["Log.RestoredSaved"] = "✓ Clock restored to the saved time",
        ["Log.ServiceWarn"] = "The automatic-date service could not be restored — check Windows Settings.",
        ["Log.SyncFailed"] = "The clock was not updated automatically — check automatic Windows time.",
        ["Log.PathSaved"] = "✓ Game path saved",
        ["Log.InvalidPath"] = "The path is not valid (example: D:\\Games\\Grand Theft Auto V\\PlayGTAV.exe)",
        ["Log.PathNotFound"] = "Game file not found: {0}",
        ["Log.LaunchFailed"] = "Launch error: {0}",
        ["Log.Rollback"] = "✓ The date was restored after the error",
        ["Log.RollbackFailed"] = "Restoring the date after the error failed — use the restore button.",
        ["Log.WatchFailed"] = "Watching failed: {0}",
        ["Log.RestoreFailed"] = "Date restore failed: {0}",
        ["Log.StartupCheckFailed"] = "Startup check failed: {0}",
        ["Log.PastDate"] = "Warning: the system date is in the past",
        ["Log.ResumeWatch"] = "The game is running — resuming date watch",
        ["Log.RestoreLeftover"] = "The game had been left closed — restoring the date automatically…",
        ["Log.LogCleared"] = "Activity log cleared",
        ["Log.AutoTimeEnabled"] = "✓ Automatic time enabled and clock synced",
        ["Log.DateInvalid"] = "Invalid date — keeping {0}",
        ["Nav.Tools"] = "Tools",
        ["Btn.CopyPath"] = "Copy path",
        ["Btn.ExportLog"] = "Export log",
        ["Btn.CopyLog"] = "Copy log",
        ["Btn.Backup"] = "Back up settings",
        ["Btn.Import"] = "Restore settings",
        ["Btn.Diagnostics"] = "Copy diagnostics",
        ["Btn.FactoryReset"] = "Reset everything",
        ["Tools.Title"] = "Tools & maintenance",
        ["Tools.Stats"] = "Play statistics",
        ["Tools.Maintenance"] = "Backup & maintenance",
        ["Tools.Behavior"] = "Startup behavior",
        ["Stat.Launches"] = "Total launches",
        ["Stat.TotalPlay"] = "Total play time",
        ["Stat.LastPlayed"] = "Last launch",
        ["Stat.Average"] = "Average session",
        ["Stat.Never"] = "Never",
        ["Set.StartMinimized"] = "Start minimized to tray",
        ["Log.PathCopied"] = "Game path copied to the clipboard",
        ["Log.LogExported"] = "Log exported: {0}",
        ["Log.LogCopied"] = "Log copied to the clipboard",
        ["Log.ClipboardFailed"] = "Clipboard is busy: {0}",
        ["Log.ExportFailed"] = "Export failed: {0}",
        ["Log.BackupSaved"] = "Settings backed up: {0}",
        ["Log.BackupRestored"] = "Settings restored from the backup",
        ["Log.BackupFailed"] = "Backup operation failed: {0}",
        ["Log.DiagnosticsCopied"] = "Diagnostics copied — paste it into your support message",
        ["Log.FactoryReset"] = "Everything reset to defaults",
        ["Msg.FactoryResetConfirm"] = "Reset all settings, statistics, history and the log? This cannot be undone.",
        ["Stat.Sessions"] = "Recorded sessions",
        ["Stat.Longest"] = "Longest session",
        ["Stat.Shortest"] = "Shortest session",
        ["Stat.Completion"] = "Completion rate",
        ["Stat.Restored"] = "Clock restored",
        ["Stat.NeverStarted"] = "Game never started",
        ["Stat.Today"] = "Played today",
        ["Stat.Week"] = "Last 7 days",
        ["Stat.ActiveDays"] = "Active days",
        ["Stat.FirstUsed"] = "First session",
        ["Chart.Weekly"] = "Last 7 days",
        ["Chart.Recent"] = "Last sessions",
        ["Row.Health"] = "Session health",
        ["Set.LightTheme"] = "Light theme",
        ["Chart.Range7"] = "7 days",
        ["Chart.Range30"] = "30 days",
        ["Chart.Range90"] = "90 days",
        ["Chart.Range270"] = "9 months",
        ["Chart.Range365"] = "1 year",
        ["Chart.Range730"] = "2 years",
        ["Chart.Metric"] = "Metric",
        ["Launch.Waiting"] = "Setting the clock and opening the game — please wait, this takes a few seconds.",
        ["Launch.WaitHint"] = "the window stays open on purpose",
        ["Chart.MetricTime"] = "Time",
        ["Chart.MetricSessions"] = "Sessions",
        ["Chart.MetricAverage"] = "Avg / day",
        ["Chart.Month"] = "This month vs last month",
        ["Chart.Peak"] = "Peak",
        ["Chart.Current"] = "This month",
        ["Chart.Previous"] = "Last month",
        ["Log.ThemeLight"] = "Light theme enabled",
        ["Log.ThemeDark"] = "Dark theme enabled",
        ["Chart.Empty"] = "Not enough data yet",
        ["Btn.CopyStats"] = "Copy statistics",
        ["Btn.OpenDataFolder"] = "Open data folder",
        ["Btn.OpenSettings"] = "Open settings file",
        ["Log.Search"] = "Search the log…",
        ["Nav.Developer"] = "Developer",
        ["Path.Sub"] = "Where PlayGTAV.exe lives on this PC",
        ["Log.Sub"] = "Every step the launcher took, newest last",
        ["Status.Sub"] = "Live readiness of each dependency",
        ["Quick.Sub"] = "The switches you flip most often",
        ["Set.History.Sub"] = "Recent sessions and how each one ended",
        ["Set.Sub"] = "Startup, hotkey and language",
        ["Tools.Stats.Sub"] = "Charts, ranges and every number behind them",
        ["Tools.Maintenance.Sub"] = "Backups, exports and recovery tools",
        ["Tools.Behavior.Sub"] = "How the window and the tray behave",
        ["Dev.Contact.Sub"] = "Direct lines — Telegram, GitHub, email",
        ["Dev.Stack.Sub"] = "What this app is built with and how",
        ["About.FixTitle.Sub"] = "Why the date change clears Error Code 0",
        ["Dev.Title"] = "About the developer",
        ["Dev.Intro"] = "Designed, coded and packaged end-to-end by DeZ4p — one author, no committees.",
        ["Dev.Contact"] = "Contact",
        ["Dev.Telegram"] = "Telegram",
        ["Dev.GitHub"] = "GitHub",
        ["Dev.Email"] = "Email",
        ["Dev.CopyEmail"] = "Copy email",
        ["Dev.Stack"] = "Stack & craft",
        ["Dev.StackBody"] = ".NET 10 · WPF · single-file self-contained build · Estedad + Inter (OFL 1.1) · hand-built charts with zero chart libraries · full fa/en parity with instant switching.",
        ["Chart.Trend"] = "Trend",
        ["Chart.Heatmap"] = "Activity — last 12 weeks",
        ["Log.BadLink"] = "Blocked an unsafe link",
        ["Log.LinkFailed"] = "Could not open the link: {0}",
        ["Log.EmailCopied"] = "Email address copied",
        ["Level.Info"] = "INFO",
        ["Level.Success"] = "DONE",
        ["Level.Warning"] = "WARNING",
        ["Level.Error"] = "ERROR",
        ["Set.AlwaysOnTop"] = "Keep window on top",
        ["Set.Notifications"] = "Tray notifications",
        ["Set.CloseAfterRestore"] = "Close after restoring the clock",
        ["Log.StatsCopied"] = "Statistics copied to the clipboard",
        ["Log.DateReset"] = "Game date reset to {0}",

        // ── history outcomes
        ["Hist.Completed"] = "session completed",
        ["Hist.NeverStarted"] = "game not started",
        ["Hist.RestoreFailed"] = "restore failed",
        ["Hist.Restored"] = "restored ✓",

        // ── status details
        ["Detail.PrepareTime"] = "Disabling automatic time…",
        ["Detail.Launching"] = "Starting the game…",
        ["Detail.Monitoring"] = "Watching game processes…",
        ["Detail.GameRunning"] = "Game running — the system date stays pinned until it fully exits",
        ["Detail.Restoring"] = "Restoring the Windows date…",
        ["Detail.Restored"] = "The Windows date has been restored",
        ["Detail.PathInvalid"] = "The game path is not valid",
        ["Detail.FileMissing"] = "The game file was not found",
        ["Detail.LaunchError"] = "Could not launch the game",
        ["Detail.WatchError"] = "Watching failed",
        ["Detail.RestoreError"] = "Date restore failed",
        ["Detail.ManualCheck"] = "Manual check required",
        ["Log.AutoStartFailed"] = "Could not update Windows auto-start: {0}",

        // ── about window
        ["About.Title"] = "About Us",
        ["About.Sub"] = "GTA V Play App — the Error Code 0 helper",
        ["About.WhatIsTitle"] = "What is this app?",
        ["About.WhatIsBody"] = "GTA V Play App is a free, unofficial desktop launcher that fixes GTA V “Error Code 0” by managing the Windows system clock around each game session: it sets the game date, launches the game, watches it, and restores your exact clock afterwards. Fully bilingual (English / فارسی).",
        ["About.ErrorTitle"] = "Error Code 0 — what exactly is it?",
        ["About.ErrorBody"] = "Error Code 0 is returned by the Rockstar Games Launcher when launch-time validation fails before the game starts. One of the most common, community-confirmed causes is a system-clock mismatch: certain GTA V builds (especially offline ones) validate license/ticket timestamps at startup and expect a date around 2017 — Rockstar's own support also lists incorrect system time as a cause of authentication failures.\n\nTypical symptoms: the launcher shows Code 0 and closes immediately; the game used to start and stopped after a date/time change, a Windows re-sync, or a reinstall.",
        ["About.FixTitle"] = "How this app fixes it — automatically",
        ["About.FixBody"] = "1. Disables automatic Windows time sync so nothing reverts the clock.\n2. Sets the system date to the game date (default 2017-10-18) — the classic “date” fix, automated.\n3. Launches PlayGTAV.exe and watches GTA5 / PlayGTAV processes.\n4. The moment the game fully exits — even when killed from Task Manager — it restores your exact clock and re-enables network time sync.",
        ["About.GitHub"] = "GitHub — source & reports",
        ["About.Credits"] = "© 2026 GTA V Play App — built by DeZ4p. Not affiliated with or endorsed by Rockstar Games; GTA V artwork © Rockstar Games (personal use only). Fonts: Estedad © Amin Abedi (OFL 1.1), Inter © Rasmus Andersson (OFL 1.1), Vazirmatn © Saber Rastikerdar (OFL 1.1). Icons: Segoe Fluent / MDL2 Assets © Microsoft. Provided as-is, without warranty.",
        ["About.Close"] = "Close",
        ["About.VersionLabel"] = "Version",
    };

    private static readonly Dictionary<string, string> Persian = new()
    {
        // ── chrome / header
        ["App.Tagline"] = "راه‌انداز GTA V — تنظیم خودکار تاریخ، اجرای یک‌کلیکی، بازگردانی امن ساعت",
        ["Btn.Language"] = "English",
        ["Btn.About"] = "درباره ما",
        ["Header.AppTitle"] = "GTA V Play App",
        ["Header.OS"] = "ویندوز ۱۰/۱۱",
        ["Nav.Dashboard"] = "داشبورد",
        ["Nav.Reports"] = "گزارش و تاریخچه",
        ["Quick.Title"] = "کنترل‌های سریع",

        // ── hero / actions
        ["Hero.Tagline"] = "تنظیم خودکار تاریخ · اجرای یک‌کلیکی · بازگردانی امن ساعت",
        ["Hero.Eyebrow"] = "راه‌حل ساعت سیستم برای ارور Code 0",
        ["Hero.Title"] = "اجرای GTA V بدون ارور Code 0",
        ["Hero.Subtitle"] = "راه‌انداز تاریخ بازی را تنظیم می‌کند، زمان خودکار را خاموش می‌کند، پروسه را زیر نظر می‌گیرد و ساعت سیستم را برمی‌گرداند — حتی اگر برنامه وسط سشن بسته شود.",
        ["Hero.Chip"] = "ارور Code 0 را به‌صورت خودکار حل می‌کند",
        ["Btn.Launch"] = "اجرای بازی",
        ["Btn.Restore"] = "بازگردانی تاریخ ویندوز",
        ["Btn.Browse"] = "انتخاب فایل…",
        ["Btn.SavePath"] = "ذخیره مسیر",
        ["Btn.Clear"] = "پاک کردن",
        ["Btn.OpenFolder"] = "باز کردن پوشه",
        ["Btn.TestPath"] = "بررسی نصب",

        // ── stats
        ["Stat.SystemDate"] = "تاریخ سیستم",
        ["Stat.TargetDate"] = "تاریخ هدف (بازی)",
        ["Stat.GameStatus"] = "وضعیت بازی",
        ["Stats.Logged"] = "ثبت‌شده",
        ["Stats.LastSync"] = "آخرین همگام‌سازی",
        ["Stats.Date"] = "تاریخ بازی",

        // ── past-date warning
        ["Warn.DatePast"] = "تاریخ سیستم در گذشته تنظیم شده است. برای بازگردانی، دکمهٔ «بازگردانی تاریخ ویندوز» را بزنید.",

        // ── path card
        ["Path.Title"] = "مسیر بازی (PlayGTAV.exe)",
        ["Path.Valid"] = "✓ مسیر معتبر",
        ["Path.NotFound"] = "فایل یافت نشد",
        ["Path.Invalid"] = "مسیر نامعتبر",
        ["Path.NotSet"] = "مسیر تعیین نشده",
        ["Path.TestOk"] = "فایل اجرا پیدا شد: {0}",
        ["Path.TestMissing"] = "فایل اجرا پیدا نشد — قرنطینهٔ Windows Defender را بررسی کنید",
        ["Path.Tooltip"] = "مسیر کامل فایل PlayGTAV.exe — مثال: D:\\Games\\Grand Theft Auto V\\PlayGTAV.exe",

        // ── status card
        ["Status.Title"] = "وضعیت برنامه",
        ["Status.Idle"] = "آماده",
        ["Status.Preparing"] = "در حال تنظیم تاریخ…",
        ["Status.Launching"] = "در حال اجرای بازی…",
        ["Status.Monitoring"] = "رصد بازی…",
        ["Status.GameRunning"] = "بازی در حال اجراست",
        ["Status.Restoring"] = "در حال بازگردانی تاریخ…",
        ["Status.Restored"] = "✓ تاریخ بازگردانی شد",
        ["Status.Error"] = "خطا",
        ["Status.TimeDiff"] = "اختلاف ساعت",
        ["Row.AutoTime"] = "تاریخ خودکار ویندوز",
        ["Row.GameProcess"] = "پروسهٔ بازی",
        ["Row.SessionTime"] = "زمان جلسه",
        ["Auto.On"] = "فعال",
        ["Auto.Off"] = "غیرفعال",
        ["Auto.Unknown"] = "نامشخص",
        ["Game.Running"] = "در حال اجرا",
        ["Game.Closed"] = "بسته",

        // ── log / footer / art
        ["Log.Title"] = "گزارش فعالیت",
        ["Log.Empty"] = "فعلاً فعالیتی ثبت نشده — بازی را اجرا کنید تا لاگ شروع شود",
        ["Log.OpenFolderFailed"] = "باز کردن پوشه ناموفق بود: {0}",
        ["Footer.Auto"] = "به‌محض بسته شدن کامل بازی — حتی از Task Manager — ساعت ویندوز به‌صورت خودکار بازمی‌گردد.",
        ["Footer.Tray"] = "می‌توانید پنجره را کوچک کنید؛ برنامه از سینی ویندوز به نظارت ادامه می‌دهد.",
        ["Art.Caption"] = "لس سانتوس — دنیای GTA V",

        // ── settings card
        ["Set.Title"] = "تنظیمات",
        ["Set.Language"] = "زبان",
        ["Set.TargetDate"] = "تاریخ بازی (yyyy-MM-dd)",
        ["Set.TargetDateHint"] = "تاریخ موردنیاز جلسهٔ بازی. پیش‌فرض: ۲۰۱۷-۱۰-۱۸",
        ["Set.AutoSet"] = "تنظیم خودکار تاریخ بازی هنگام اجرا",
        ["Set.PickDate"] = "انتخاب تاریخ",
        ["Set.AutoStart"] = "اجرای خودکار با ویندوز",
        ["Set.AutoTray"] = "در حین اجرای بازی به سینی ویندوز برود",
        ["Set.Hotkey"] = "میان‌بر اجرا: Ctrl+Alt+L (در همه‌جا)",
        ["Set.History"] = "تاریخچهٔ جلسات",
        ["Set.HistoryEmpty"] = "هنوز جلسه‌ای ثبت نشده",
        ["Set.HistoryClear"] = "پاک کردن",

        // ── tray
        ["Tray.Show"] = "نمایش برنامه",
        ["Tray.Restore"] = "بازگردانی تاریخ ویندوز",
        ["Tray.Exit"] = "خروج",
        ["Tray.BalloonSession"] = "رصد ادامه دارد — تاریخ پس از بسته شدن بازی بازمی‌گردد.",
        ["Tray.BalloonRestored"] = "✓ تاریخ ویندوز بازگردانی شد.",

        // ── dialogs
        ["Msg.RestoreConfirm"] = "بازی در حال اجراست. بازگردانی تاریخ ممکن است بازی را به هم بزند.\nآیا ادامه می‌دهید؟",
        ["Msg.AutoTimeEnable"] = "تاریخ خودکار ویندوز غیرفعال است. برای به‌روزرسانی ساعت، آن را فعال کنم؟",
        ["Msg.ExitConfirm"] = "بازی در حال اجراست. با خروج، رصد متوقف می‌شود و تاریخ در اجرای بعدی برنامه بازمی‌گردد.\nخروج می‌زنید؟",
        ["Msg.AutoTimeGuidance"] = "برای به‌روزرسانی ساعت، «تنظیم زمان به‌صورت خودکار» را از تنظیمات ویندوز روشن کنید.",
        ["Msg.StartupNoSync"] = "تاریخ خودکار ویندوز غیرفعال است؛ ساعت به‌صورت خودکار قابل بازیابی نیست.",
        ["Msg.UnexpectedError"] = "خطای پیش‌بینی‌نشده رخ داد:\n{0}\n\nاگر تاریخ بازی تغییر کرده بود، برنامه را دوباره باز کنید تا ساعت به‌صورت خودکار بازگردانی شود.",

        // ── activity log lines
        ["Log.Started"] = "برنامه راه‌اندازی شد — آمادهٔ اجرای بازی",
        ["Log.AutoTimeOff"] = "✓ تاریخ خودکار ویندوز غیرفعال شد",
        ["Log.DateSet"] = "✓ تاریخ سیستم روی {0} تنظیم شد",
        ["Log.GameLaunched"] = "▶ بازی اجرا شد — در حال رصد پروسه‌ها…",
        ["Log.ProcessSeen"] = "● پروسهٔ بازی شناسایی شد: {0}",
        ["Log.WaitingStart"] = "در انتظار شروع پروسهٔ بازی…",
        ["Log.GameClosed"] = "✓ بازی به‌طور کامل بسته شد",
        ["Log.NeverStarted"] = "پروسهٔ بازی اجرا نشد",
        ["Log.Resynced"] = "✓ ساعت از طریق شبکه به‌روزرسانی شد",
        ["Log.RestoredSaved"] = "✓ ساعت به زمان ذخیره‌شده بازگردانی شد",
        ["Log.ServiceWarn"] = "سرویس تاریخ خودکار بازگردانی نشد — از تنظیمات ویندوز بررسی کنید.",
        ["Log.SyncFailed"] = "ساعت به‌صورت خودکار به‌روز نشد؛ تاریخ خودکار ویندوز را بررسی کنید.",
        ["Log.PathSaved"] = "✓ مسیر بازی ذخیره شد",
        ["Log.InvalidPath"] = "مسیر واردشده معتبر نیست (مثال: D:\\Games\\Grand Theft Auto V\\PlayGTAV.exe)",
        ["Log.PathNotFound"] = "فایل بازی در این مسیر یافت نشد: {0}",
        ["Log.LaunchFailed"] = "خطا در اجرای بازی: {0}",
        ["Log.Rollback"] = "✓ تاریخ سیستم پس از خطا بازگردانی شد",
        ["Log.RollbackFailed"] = "بازگردانی تاریخ بعد از خطا ناموفق بود — از دکمهٔ بازگردانی استفاده کنید.",
        ["Log.WatchFailed"] = "خطا در رصد بازی: {0}",
        ["Log.RestoreFailed"] = "بازگردانی تاریخ ناموفق بود: {0}",
        ["Log.StartupCheckFailed"] = "بررسی اولیه ناموفق بود: {0}",
        ["Log.PastDate"] = "هشدار: تاریخ سیستم در گذشته است",
        ["Log.ResumeWatch"] = "بازی در حال اجراست؛ رصد تاریخ از سر گرفته می‌شود",
        ["Log.RestoreLeftover"] = "بازی بسته مانده بود؛ در حال بازگردانی خودکار تاریخ…",
        ["Log.LogCleared"] = "گزارش فعالیت پاک شد",
        ["Log.AutoTimeEnabled"] = "✓ تاریخ خودکار فعال و ساعت همگام شد",
        ["Log.DateInvalid"] = "تاریخ نامعتبر — مقدار {0} حفظ شد",
        ["Nav.Tools"] = "ابزارها",
        ["Btn.CopyPath"] = "کپی مسیر",
        ["Btn.ExportLog"] = "خروجی لاگ",
        ["Btn.CopyLog"] = "کپی لاگ",
        ["Btn.Backup"] = "پشتیبان‌گیری تنظیمات",
        ["Btn.Import"] = "بازگردانی تنظیمات",
        ["Btn.Diagnostics"] = "کپی گزارش عیب‌یابی",
        ["Btn.FactoryReset"] = "بازنشانی کامل",
        ["Tools.Title"] = "ابزارها و نگهداری",
        ["Tools.Stats"] = "آمار بازی",
        ["Tools.Maintenance"] = "پشتیبان‌گیری و نگهداری",
        ["Tools.Behavior"] = "رفتار هنگام اجرا",
        ["Stat.Launches"] = "تعداد اجراها",
        ["Stat.TotalPlay"] = "مجموع زمان بازی",
        ["Stat.LastPlayed"] = "آخرین اجرا",
        ["Stat.Average"] = "میانگین هر سشن",
        ["Stat.Never"] = "هنوز نه",
        ["Set.StartMinimized"] = "اجرا در سینی سیستم",
        ["Log.PathCopied"] = "مسیر بازی در کلیپ‌بورد کپی شد",
        ["Log.LogExported"] = "لاگ ذخیره شد: {0}",
        ["Log.LogCopied"] = "لاگ در کلیپ‌بورد کپی شد",
        ["Log.ClipboardFailed"] = "کلیپ‌بورد در دسترس نیست: {0}",
        ["Log.ExportFailed"] = "خروجی گرفتن ناموفق بود: {0}",
        ["Log.BackupSaved"] = "تنظیمات پشتیبان‌گیری شد: {0}",
        ["Log.BackupRestored"] = "تنظیمات از پشتیبان بازگردانده شد",
        ["Log.BackupFailed"] = "عملیات پشتیبان ناموفق بود: {0}",
        ["Log.DiagnosticsCopied"] = "گزارش عیب‌یابی کپی شد — آن را در پیام پشتیبانی بچسبانید",
        ["Log.FactoryReset"] = "همه‌چیز به حالت پیش‌فرض بازگشت",
        ["Msg.FactoryResetConfirm"] = "همهٔ تنظیمات، آمار، تاریخچه و لاگ پاک شوند؟ این کار برگشت‌پذیر نیست.",
        ["Stat.Sessions"] = "سشن‌های ثبت‌شده",
        ["Stat.Longest"] = "بلندترین سشن",
        ["Stat.Shortest"] = "کوتاه‌ترین سشن",
        ["Stat.Completion"] = "نرخ تکمیل",
        ["Stat.Restored"] = "بازگردانی ساعت",
        ["Stat.NeverStarted"] = "بازی اجرا نشد",
        ["Stat.Today"] = "بازی امروز",
        ["Stat.Week"] = "۷ روز اخیر",
        ["Stat.ActiveDays"] = "روزهای فعال",
        ["Stat.FirstUsed"] = "اولین سشن",
        ["Chart.Weekly"] = "۷ روز اخیر",
        ["Chart.Recent"] = "سشن‌های اخیر",
        ["Row.Health"] = "سلامت سشن‌ها",
        ["Set.LightTheme"] = "تمِ روشن",
        ["Chart.Range7"] = "۷ روز",
        ["Chart.Range30"] = "۳۰ روز",
        ["Chart.Range90"] = "۹۰ روز",
        ["Chart.Range270"] = "۹ ماه",
        ["Chart.Range365"] = "۱ سال",
        ["Chart.Range730"] = "۲ سال",
        ["Chart.Metric"] = "معیار",
        ["Chart.MetricTime"] = "زمان",
        ["Chart.MetricSessions"] = "تعداد سشن",
        ["Chart.MetricAverage"] = "میانگین روزانه",
        ["Launch.Waiting"] = "در حال تنظیم ساعت و باز کردن بازی — لطفاً چند ثانیه منتظر بمانید.",
        ["Launch.WaitHint"] = "پنجره عمداً باز می‌ماند",
        ["Chart.Month"] = "این ماه در برابر ماه قبل",
        ["Chart.Peak"] = "بیشترین",
        ["Chart.Current"] = "این ماه",
        ["Chart.Previous"] = "ماه قبل",
        ["Log.ThemeLight"] = "تمِ روشن فعال شد",
        ["Log.ThemeDark"] = "تمِ تیره فعال شد",
        ["Chart.Empty"] = "هنوز داده کافی نیست",
        ["Btn.CopyStats"] = "کپی آمار",
        ["Btn.OpenDataFolder"] = "باز کردن پوشهٔ داده‌ها",
        ["Btn.OpenSettings"] = "باز کردن فایل تنظیمات",
        ["Log.Search"] = "جستجو در لاگ…",
        ["Nav.Developer"] = "توسعه‌دهنده",
        ["Path.Sub"] = "محل PlayGTAV.exe روی این سیستم",
        ["Log.Sub"] = "هر گامی که راه‌انداز برداشته، جدیدترین در پایان",
        ["Status.Sub"] = "وضعیت زندهٔ هر پیش‌نیاز",
        ["Quick.Sub"] = "سوئیچ‌هایی که بیشتر استفاده می‌کنید",
        ["Set.History.Sub"] = "سشن‌های اخیر و نحوهٔ پایانِ هرکدام",
        ["Set.Sub"] = "شروع، کلید میانبر و زبان",
        ["Tools.Stats.Sub"] = "نمودارها، بازه‌ها و همهٔ اعداد پشتشان",
        ["Tools.Maintenance.Sub"] = "پشتیبان، خروجی و ابزارهای بازیابی",
        ["Tools.Behavior.Sub"] = "رفتار پنجره و سینی سیستم",
        ["Dev.Contact.Sub"] = "راه‌های ارتباط مستقیم — تلگرام، گیت‌هاب، ایمیل",
        ["Dev.Stack.Sub"] = "این برنامه با چه چیزی و چگونه ساخته شده",
        ["About.FixTitle.Sub"] = "چرا تغییر تاریخ ارور Code 0 را حل می‌کند",
        ["Dev.Title"] = "دربارهٔ توسعه‌دهنده",
        ["Dev.Intro"] = "طراحی، کدنویسی و بسته‌بندی، تمام‌وکمال توسط DeZ4p — یک نویسنده، بدون کمیته.",
        ["Dev.Contact"] = "ارتباط",
        ["Dev.Telegram"] = "تلگرام",
        ["Dev.GitHub"] = "گیت‌هاب",
        ["Dev.Email"] = "ایمیل",
        ["Dev.CopyEmail"] = "کپی ایمیل",
        ["Dev.Stack"] = "پشته و هنرِ ساخت",
        ["Dev.StackBody"] = ".NET 10 · WPF · خروجی تک‌فایلِ خودبسنده · Estedad + Inter (OFL 1.1) · نمودارهای دست‌ساز بدون هیچ کتابخانهٔ نمودار · برابری کامل fa/en با سوئیچِ آنی.",
        ["Chart.Trend"] = "روند",
        ["Chart.Heatmap"] = "فعالیت — ۱۲ هفتهٔ اخیر",
        ["Log.BadLink"] = "لینک ناایمن مسدود شد",
        ["Log.LinkFailed"] = "باز کردن لینک ممکن نشد: {0}",
        ["Log.EmailCopied"] = "ایمیل کپی شد",
        ["Level.Info"] = "اطلاع",
        ["Level.Success"] = "انجام شد",
        ["Level.Warning"] = "هشدار",
        ["Level.Error"] = "خطا",
        ["Set.AlwaysOnTop"] = "پنجره همیشه بالا بماند",
        ["Set.Notifications"] = "اعلان‌های سینی سیستم",
        ["Set.CloseAfterRestore"] = "بستن برنامه پس از بازگردانی ساعت",
        ["Log.StatsCopied"] = "آمار در کلیپ‌بورد کپی شد",
        ["Log.DateReset"] = "تاریخ بازی روی {0} بازنشانی شد",

        // ── history outcomes
        ["Hist.Completed"] = "جلسه کامل",
        ["Hist.NeverStarted"] = "بازی اجرا نشد",
        ["Hist.RestoreFailed"] = "بازگردانی ناموفق",
        ["Hist.Restored"] = "بازگردانی ✓",

        // ── status details
        ["Detail.PrepareTime"] = "در حال غیرفعال کردن تاریخ خودکار…",
        ["Detail.Launching"] = "در حال شروع بازی…",
        ["Detail.Monitoring"] = "در حال رصد پروسه‌های بازی…",
        ["Detail.GameRunning"] = "بازی در حال اجراست — تاریخ سیستم تا خروج کامل نگه داشته می‌شود",
        ["Detail.Restoring"] = "در حال بازگردانی تاریخ ویندوز…",
        ["Detail.Restored"] = "تاریخ ویندوز بازگردانی شد",
        ["Detail.PathInvalid"] = "مسیر بازی نامعتبر است",
        ["Detail.FileMissing"] = "فایل بازی پیدا نشد",
        ["Detail.LaunchError"] = "اجرا ناموفق",
        ["Detail.WatchError"] = "خطا در رصد",
        ["Detail.RestoreError"] = "بازگردانی ناموفق",
        ["Detail.ManualCheck"] = "نیاز به بررسی دستی",
        ["Log.AutoStartFailed"] = "به‌روزرسانی اجرای خودکار ویندوز ناموفق بود: {0}",

        // ── about window
        ["About.Title"] = "درباره ما",
        ["About.Sub"] = "GTA V Play App — دستیار ارور Code 0",
        ["About.WhatIsTitle"] = "این برنامه چیست؟",
        ["About.WhatIsBody"] = "GTA V Play App یک لانچر رایگان و غیررسمی برای ویندوز است که ارور «Code 0» بازی GTA V را با مدیریت ساعت سیستم حول هر جلسهٔ بازی حل می‌کند: تاریخ بازی را می‌گذارد، بازی را اجرا می‌کند، رصد می‌کند و در پایان ساعت اصلی را برمی‌گرداند. کاملاً دوزبانه (English / فارسی).",
        ["About.ErrorTitle"] = "ارور Code 0 دقیقاً چیست؟",
        ["About.ErrorBody"] = "ارور Code 0 زمانی توسط لانچر راکاستار برمی‌گردد که اعتبارسنجی هنگام اجرا، قبل از شروع بازی، شکست بخورد. یکی از شایع‌ترین دلایلِ تأییدشده در انجمن‌ها، ناهماهنگی ساعت سیستم است: بعضی نسخه‌های GTA V (به‌خصوص آفلاین‌ها) در لحظهٔ راه‌اندازی timestamp مجوز/تیکت را بررسی می‌کنند و انتظار تاریخی حدود ۲۰۱۷ را دارند — پشتیبانی راکاستار هم ساعت نادرست را علت خطای احراز هویت می‌داند.\n\nعلامت‌ها: لانچر Code 0 نشان می‌دهد و بسته می‌شود؛ بازی قبلاً اجرا می‌شد و بعد از تغییر تاریخ، sync مجدد ویندوز یا نصب مجدد، از کار افتاده است.",
        ["About.FixTitle"] = "این برنامه چطور خودکار حلش می‌کند",
        ["About.FixBody"] = "۱. همگام‌سازی خودکار ساعت ویندوز را غیرفعال می‌کند تا چیزی ساعت را برنگرداند.\n۲. تاریخ سیستم را روی تاریخ بازی (پیش‌فرض ۲۰۱۷-۱۰-۱۸) می‌گذارد — همان فیکس کلاسیک دستور date، به‌صورت خودکار.\n۳. PlayGTAV.exe را اجرا و پروسه‌های GTA5 / PlayGTAV را رصد می‌کند.\n۴. به‌محض بسته شدن کامل بازی — حتی از Task Manager — ساعت اصلی را برمی‌گرداند و sync شبکه را دوباره فعال می‌کند.",
        ["About.GitHub"] = "گیت‌هاب — سورس و گزارش",
        ["About.Credits"] = "© ۲۰۲۶ GTA V Play App — ساختهٔ DeZ4p. بدون ارتباط یا تأیید راک‌استار گیمز؛ تصاویر GTA V متعلق به Rockstar Games (فقط استفادهٔ شخصی). فونت‌ها: Estedad © امین عابدی (OFL 1.1)، Inter © Rasmus Andersson (OFL 1.1)، وزیرمتن © صابر راستی‌کرد (OFL 1.1). آیکون‌ها: Segoe Fluent / MDL2 Assets © Microsoft. ارائه‌شده «همان‌گونه که هست»، بدون ضمانت.",
        ["About.Close"] = "بستن",
        ["About.VersionLabel"] = "نسخه",
    };
}

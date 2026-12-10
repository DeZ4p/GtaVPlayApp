// ═══════════════════════════════════════════════════════════════
// File        : MainViewModel.cs (.cs)
// Description : Single state holder — localized launch flow, date restore, history, settings, commands.
// ───────────────────────────────────────────────────────────────
// Author      : DeZ4p
// Telegram    : https://t.me/DeZ4p
// GitHub      : https://github.com/DeZ4p
// Email       : babak.inj3ct0r@gmail.com
// ═══════════════════════════════════════════════════════════════
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows.Input;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using GtaVPlayApp.Core;

namespace GtaVPlayApp.ViewModels;

/// <summary>
/// One line in the activity log. Stores the localization key plus render-time arguments so
/// the entry re-renders in the active language whenever the user switches en/fa — including
/// previously written lines and their localized digits.
/// </summary>
public sealed class LogEntry : INotifyPropertyChanged
{
    private readonly LocalizationService _localization;
    private readonly string _messageKey;
    private readonly object[] _messageArgs;

    public LogEntry(DateTime timestamp, string messageKey, object[] messageArgs, Brush brush, LocalizationService localization)
    {
        Timestamp = timestamp;
        _messageKey = messageKey;
        _messageArgs = messageArgs;
        Brush = brush;
        _localization = localization;
        LevelKey = "Level.Info";
    }

    public DateTime Timestamp { get; }

    public Brush Brush { get; }

    /// <summary>Severity key (Level.Info / Success / Warning / Error) — the colour lock for log rows.</summary>
    public string LevelKey { get; init; }

    /// <summary>Localized one-word severity chip.</summary>
    public string Level => _localization[LevelKey];

    public string Time => PersianFormat.Time(Timestamp);

    public string Message
    {
        get
        {
            if (_messageArgs.Length == 0)
            {
                return _localization[_messageKey];
            }

            // Clone per render so DateTime args re-format with the active language's digits.
            object[] args = (object[])_messageArgs.Clone();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] is DateTime dateArg)
                {
                    args[i] = PersianFormat.Date(dateArg);
                }
            }

            return string.Format(_localization[_messageKey], args);
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Raised by the view model after a language switch so bindings refresh.</summary>
    public void NotifyLanguageChanged()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Time)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Message)));
        // The severity chip (INFO / DONE / WARNING / ERROR) is localized too — without this
        // it kept the language of the moment it was written.
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Level)));
    }
}

/// <summary>
/// Orchestrates the full session lifecycle:
/// disable auto time → set game date → launch game → watch processes (sub-second) → restore clock.
/// Every mutation is preceded by a crash-safe snapshot so the date can never stay stuck.
/// </summary>
/// <summary>One bar in a statistics chart — pre-computed geometry plus a colourful gradient fill.</summary>
public sealed class ChartBar
{
    public ChartBar(string label, string valueText, double height, Brush brush, bool isEmpty = false)
    {
        Label = label;
        ValueText = valueText;
        Height = height;
        Brush = brush;
        IsEmpty = isEmpty;
    }

    public string Label { get; }

    public string ValueText { get; }

    /// <summary>Vertical bar height in device-independent pixels (already normalised to the plot).</summary>
    public double Height { get; }

    /// <summary>Vertical bar width in device-independent pixels (progress rows use it horizontally).</summary>
    public double BarWidth => Height;

    /// <summary>Gradient fill: brand hue at the cap, fading to translucent at the baseline.</summary>
    public Brush Brush { get; }

    /// <summary>True for days/sessions without data, so the template can draw a muted stub.</summary>
    public bool IsEmpty { get; }
}

/// <summary>One paired column in the month-over-month chart (this month vs the previous one).</summary>
public sealed class ComparisonBar
{
    public ComparisonBar(string label, double currentHeight, double previousHeight,
        string currentText, string previousText, Brush currentBrush, Brush previousBrush)
    {
        Label = label;
        CurrentHeight = currentHeight;
        PreviousHeight = previousHeight;
        CurrentText = currentText;
        PreviousText = previousText;
        CurrentBrush = currentBrush;
        PreviousBrush = previousBrush;
    }

    public string Label { get; }

    public double CurrentHeight { get; }

    public double PreviousHeight { get; }

    public string CurrentText { get; }

    public string PreviousText { get; }

    public Brush CurrentBrush { get; }

    public Brush PreviousBrush { get; }
}

/// <summary>One day-cell in the activity heatmap (12 weeks × 7 days).</summary>
public sealed class HeatCell
{
    public HeatCell(string tooltip, int intensity, Brush brush)
    {
        Tooltip = tooltip;
        Intensity = intensity;
        Brush = brush;
    }

    public string Tooltip { get; }

    /// <summary>0 = no session, 1–4 = quartile of the busiest day.</summary>
    public int Intensity { get; }

    public bool IsActive => Intensity > 0;

    public Brush Brush { get; }
}

public sealed class MainViewModel : ObservableObject
{
    private const int MaxLogEntries = 300;

    /// <summary>Fallback game date when settings are missing/corrupt (matches the original .bat).</summary>
    private static readonly DateTime DefaultTargetDate = new(2017, 10, 18);

    private static readonly Brush SuccessBrush = Frozen(0x4A, 0xDE, 0x80);
    private static readonly Brush DangerBrush = Frozen(0xF8, 0x71, 0x71);
    private static readonly Brush InfoBrush = Frozen(0x60, 0xA5, 0xFA);
    private static readonly Brush WarningBrush = Frozen(0xFB, 0xBF, 0x24);
    private static readonly Brush MutedBrush = Frozen(0x98, 0xA2, 0xBC);
    private static readonly Brush GoldBrush = Frozen(0xF5, 0xB3, 0x01);

    private readonly SettingsService _settings;
    private readonly RestoreStateStore _stateStore;
    private readonly SystemTimeService _timeService;
    private readonly GameIconProvider _icons;
    private readonly SessionHistoryService _history;
    private readonly GameProcessWatcher _watcher = new();
    private readonly DispatcherTimer _clockTimer;

    private readonly AsyncRelayCommand _launchCommand;
    private readonly RelayCommand _restoreCommand;
    private readonly RelayCommand _browseCommand;
    private readonly RelayCommand _savePathCommand;
    private readonly RelayCommand _clearLogCommand;
    private readonly RelayCommand _toggleLanguageCommand;
    private readonly RelayCommand _clearHistoryCommand;
    private readonly RelayCommand _showAboutCommand;
    private readonly RelayCommand _openFolderCommand;
    private readonly RelayCommand _testPathCommand;
    private readonly RelayCommand _copyPathCommand;
    private readonly RelayCommand _exportLogCommand;
    private readonly RelayCommand _copyLogCommand;
    private readonly RelayCommand _backupCommand;
    private readonly RelayCommand _importCommand;
    private readonly RelayCommand _diagnosticsCommand;
    private readonly RelayCommand _factoryResetCommand;
    private readonly RelayCommand _openGitHubCommand;
    private readonly RelayCommand _openDataFolderCommand;
    private readonly RelayCommand _openSettingsFileCommand;
    private readonly RelayCommand _copyStatisticsCommand;
    private readonly RelayCommand _resetTargetDateCommand;
    private readonly RelayCommand _setChartRangeCommand;
    private readonly RelayCommand _setChartMetricCommand;
    private readonly RelayCommand _openExternalLinkCommand;
    private readonly RelayCommand _copyDeveloperEmailCommand;

    private CancellationTokenSource? _watchCts;
    private Stopwatch? _sessionStopwatch;
    private bool _sessionActive;
    private bool _isBusy;
    private bool _gameRunning;
    private DateTime? _sessionStartedAt;

    // Current UI state kept as key+args so it re-localizes on a language switch.
    private UiState _currentState = UiState.Idle;
    private string _detailKey = string.Empty;
    private object[] _detailArgs = [];

    private string _gamePath = string.Empty;
    private string _pathStatusText = string.Empty;
    private Brush _pathStatusBrush = MutedBrush;
    private string _currentDateText = string.Empty;
    private string _sessionElapsedText = string.Empty;
    private string _gameStatusText = string.Empty;
    private Brush _gameStatusBrush = MutedBrush;
    private string _autoTimeText = "…";
    private string _statusText = string.Empty;
    private Brush _statusBrush = InfoBrush;
    private string _statusDetail = string.Empty;
    private bool _isProgressVisible;
    private bool _isProgressIndeterminate;
    private bool _systemWarningVisible;
    private string _systemWarningText = string.Empty;
    private string _targetDateInput = string.Empty;
    private bool _autoStartEnabled;
    private bool _autoTrayEnabled;
    private bool _hotkeyEnabled;
    private bool _hasHistory;
    private DateTime _targetDate = DefaultTargetDate;
    private bool _startMinimizedEnabled;
    private int _totalLaunches;
    private long _totalPlaySeconds;
    private DateTime? _lastPlayedLocal;
    private bool _alwaysOnTopEnabled;
    private bool _notificationsEnabled = true;
    private bool _closeAfterRestore;
    private bool _isLightTheme;
    private bool _isRestoringDate;
    private int _chartRangeDays = 7;
    private int _chartMetric;
    private double _chartPeakValue;
    private bool _launchBannerVisible;
    private double _weeklyPeakSeconds;
    private string _logSearchText = string.Empty;

    public MainViewModel(
        SettingsService settings,
        RestoreStateStore stateStore,
        SystemTimeService timeService,
        GameIconProvider icons,
        SessionHistoryService history,
        LocalizationService localization)
    {
        _settings = settings;
        _stateStore = stateStore;
        _timeService = timeService;
        _icons = icons;
        _history = history;
        Loc = localization;

        if (!DateTime.TryParseExact(
                settings.TargetDate,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateTime parsedTarget))
        {
            parsedTarget = DefaultTargetDate;
        }

        _targetDate = parsedTarget;
        _targetDateInput = settings.TargetDate;
        _autoTrayEnabled = settings.AutoMinimizeToTray;
        _hotkeyEnabled = settings.HotkeyEnabled;
        _autoStartEnabled = AutoStartService.IsEnabled();

        _launchCommand = new AsyncRelayCommand(_ => LaunchGameAsync(), _ => CanLaunch());
        _restoreCommand = new RelayCommand(_ => RestoreDateInteractive(), _ => !_isBusy);
        _browseCommand = new RelayCommand(_ => BrowseForGamePath(), _ => !_isBusy);
        _savePathCommand = new RelayCommand(_ => SaveGamePath(), _ => !_isBusy);
        _clearLogCommand = new RelayCommand(_ => ClearLog(), _ => true);
        _toggleLanguageCommand = new RelayCommand(_ => ToggleLanguage(), _ => true);
        _clearHistoryCommand = new RelayCommand(_ => ClearHistory(), _ => true);
        _showAboutCommand = new RelayCommand(_ => RequestShowAbout?.Invoke(), _ => true);
        _openFolderCommand = new RelayCommand(_ => OpenGameFolder(), _ => !string.IsNullOrWhiteSpace(GamePath));
        _testPathCommand = new RelayCommand(_ => TestGameInstallation(), _ => !_isBusy);
        _copyPathCommand = new RelayCommand(_ => CopyGamePath(), _ => !string.IsNullOrWhiteSpace(GamePath));
        _exportLogCommand = new RelayCommand(_ => ExportLog(), _ => Logs.Count > 0);
        _copyLogCommand = new RelayCommand(_ => CopyLog(), _ => Logs.Count > 0);
        _backupCommand = new RelayCommand(_ => BackupSettings(), _ => true);
        _importCommand = new RelayCommand(_ => ImportSettings(), _ => true);
        _diagnosticsCommand = new RelayCommand(_ => CopyDiagnostics(), _ => true);
        _factoryResetCommand = new RelayCommand(_ => FactoryReset(), _ => !_isBusy && !_sessionActive);
        _openGitHubCommand = new RelayCommand(_ => OpenGitHub(), _ => true);
        _openDataFolderCommand = new RelayCommand(_ => OpenDataFolder(), _ => true);
        _openSettingsFileCommand = new RelayCommand(_ => OpenSettingsFile(), _ => true);
        _copyStatisticsCommand = new RelayCommand(_ => CopyStatistics(), _ => true);
        _resetTargetDateCommand = new RelayCommand(_ => ResetTargetDate(), _ => true);
        _setChartRangeCommand = new RelayCommand(p => SetChartRange(p), _ => true);
        _setChartMetricCommand = new RelayCommand(p => SetChartMetric(p), _ => true);
        _openExternalLinkCommand = new RelayCommand(p => OpenExternalLink(p), _ => true);
        _copyDeveloperEmailCommand = new RelayCommand(_ => CopyDeveloperEmail(), _ => true);
        _chartRangeDays = settings.ChartRangeDays is 30 or 90 or 270 or 365 or 730 ? settings.ChartRangeDays : 7;
        _chartMetric = settings.ChartMetric;
        _isLightTheme = string.Equals(settings.Theme, ThemeService.Light, StringComparison.OrdinalIgnoreCase);
        _alwaysOnTopEnabled = settings.AlwaysOnTop;
        _notificationsEnabled = settings.NotificationsEnabled;
        _closeAfterRestore = settings.CloseAfterRestore;
        _startMinimizedEnabled = settings.StartMinimized;
        LoadStatisticsFromSettings();

        GamePath = settings.GamePath;

        Loc.LanguageChanged += OnLanguageChanged;

        _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _clockTimer.Tick += OnClockTick;
        _clockTimer.Start();

        RefreshClock();
        RefreshPathStatus();
        RefreshAutoTimeStatus();
        RefreshHistory();
        LogsView = CollectionViewSource.GetDefaultView(Logs);
        LogsView.Filter = FilterLogEntry;
        RefreshStatistics();
        ApplyState();

        AddLog("Log.Started", InfoBrush);
    }

    // ═══════════ Events ═══════════

    /// <summary>Raised with (title, message) so the window can show a tray balloon.</summary>
    public event Action<string, string>? NotificationRequested;

    /// <summary>Raised when the game process appears and auto-tray is enabled.</summary>
    public event Action? RequestHideForGame;

    /// <summary>Raised after a successful date restore (window may re-show itself).</summary>
    public event Action? RequestShowAfterGame;

    /// <summary>Raised when the user opens the About window.</summary>
    public event Action? RequestShowAbout;

    /// <summary>Raised when the launcher should quit itself (close-after-restore option).</summary>
    public event Action? RequestExitApplication;

    // ═══════════ Bound state ═══════════

    public LocalizationService Loc { get; }

    public ObservableCollection<LogEntry> Logs { get; } = [];

    public ObservableCollection<string> HistoryItems { get; } = [];

    /// <summary>Filtered view over <see cref="Logs"/> (log search).</summary>
    public ICollectionView LogsView { get; }

    /// <summary>Seasonal counters for the statistics charts (rebuilt on every refresh).</summary>
    public ObservableCollection<ChartBar> WeeklyBars { get; } = [];

    public ObservableCollection<ChartBar> RecentSessionBars { get; } = [];

    /// <summary>Paired columns: current month vs previous month, bucketed by week.</summary>
    public ObservableCollection<ComparisonBar> MonthComparisonBars { get; } = [];

    /// <summary>12-week activity heatmap, day-major so a UniformGrid fills it column by column.</summary>
    public ObservableCollection<HeatCell> HeatmapCells { get; } = [];

    /// <summary>Incident polyline for the trend sparkline (fixed 480×110 drawing space).</summary>
    public PointCollection SparklinePoints { get; } = [];

    /// <summary>Same incident plus the floor, so the area under the line can be filled.</summary>
    public PointCollection SparklineArea { get; } = [];

    public string LogSearchText
    {
        get => _logSearchText;
        set
        {
            if (SetProperty(ref _logSearchText, value ?? string.Empty))
            {
                LogsView.Refresh();
                OnPropertyChanged(nameof(HasLogFilter));
            }
        }
    }

    public bool HasLogFilter => !string.IsNullOrWhiteSpace(_logSearchText);

    public bool AlwaysOnTopEnabled
    {
        get => _alwaysOnTopEnabled;
        set
        {
            if (SetProperty(ref _alwaysOnTopEnabled, value))
            {
                _settings.UpdateAlwaysOnTop(value);
            }
        }
    }

    public bool NotificationsEnabled
    {
        get => _notificationsEnabled;
        set
        {
            if (SetProperty(ref _notificationsEnabled, value))
            {
                _settings.UpdateNotifications(value);
            }
        }
    }

    public bool CloseAfterRestore
    {
        get => _closeAfterRestore;
        set
        {
            if (SetProperty(ref _closeAfterRestore, value))
            {
                _settings.UpdateCloseAfterRestore(value);
            }
        }
    }

    /// <summary>Light theme is active (the toggle lives on the Settings page).</summary>
    public bool IsLightTheme
    {
        get => _isLightTheme;
        set
        {
            if (!SetProperty(ref _isLightTheme, value))
            {
                return;
            }

            ThemeService.Apply(value ? ThemeService.Light : ThemeService.Dark);
            _settings.UpdateTheme(value ? ThemeService.Light : ThemeService.Dark);
            AddLog(value ? "Log.ThemeLight" : "Log.ThemeDark", InfoBrush);
        }
    }

    /// <summary>Chart window in days: 7, 30, 90, 270 (9 months), 365 (1 year) or 730 (2 years).</summary>
    public int ChartRangeDays => _chartRangeDays;

    public bool IsRange7 => _chartRangeDays == 7;

    public bool IsRange30 => _chartRangeDays == 30;

    public bool IsRange90 => _chartRangeDays == 90;

    public bool IsRange270 => _chartRangeDays == 270;

    public bool IsRange365 => _chartRangeDays == 365;

    public bool IsRange730 => _chartRangeDays == 730;

    /// <summary>Chart metric: 0 = play time, 1 = session count, 2 = average per day.</summary>
    public int ChartMetric => _chartMetric;

    public bool IsMetricTime => _chartMetric == 0;

    public bool IsMetricSessions => _chartMetric == 1;

    public bool IsMetricAverage => _chartMetric == 2;

    /// <summary>
    /// True from the moment the user clicks launch until the game window is actually up.
    /// The shell shows a waiting banner instead of hiding itself, so the user always sees
    /// that something is happening.
    /// </summary>
    public bool LaunchBannerVisible
    {
        get => _launchBannerVisible;
        private set
        {
            if (_launchBannerVisible == value)
            {
                return;
            }

            _launchBannerVisible = value;
            OnPropertyChanged(nameof(LaunchBannerVisible));
        }
    }

    /// <summary>The waiting sentence, localized live so a language switch mid-launch still reads right.</summary>
    public string LaunchBannerText => Loc["Launch.Waiting"];

    /// <summary>True while the Windows clock is being restored — the button shows a spinner ring.</summary>
    public bool IsRestoringDate
    {
        get => _isRestoringDate;
        private set => SetProperty(ref _isRestoringDate, value);
    }

    public string VersionText => (Loc.Language == "fa" ? "نسخه " : "Version ") + PersianFormat.Digits("1.0.0");

    public bool IsSessionActive => _sessionActive;

    /// <summary>Lifetime launch counter (statistics card).</summary>
    public string LaunchesText => PersianFormat.Digits(_totalLaunches.ToString(CultureInfo.InvariantCulture));

    /// <summary>Lifetime play time, formatted hours:minutes:seconds with locale digits.</summary>
    public string TotalPlayText
    {
        get
        {
            TimeSpan total = TimeSpan.FromSeconds(Math.Max(0, _totalPlaySeconds));
            return total.TotalHours >= 1
                ? PersianFormat.Digits($"{(int)total.TotalHours}:{total.Minutes:00}:{total.Seconds:00}")
                : PersianFormat.Digits($"{total.Minutes:00}:{total.Seconds:00}");
        }
    }

    /// <summary>Local date of the last successful launch.</summary>
    public string LastPlayedText => _lastPlayedLocal is null
        ? Loc["Stat.Never"]
        : PersianFormat.Date(_lastPlayedLocal.Value);

    /// <summary>
    /// Single-line dashboard meta (last launch + launch counter). One binding, so no
    /// Run.Text TwoWay pitfalls — read-only properties must never bind TwoWay (§4.1).
    /// </summary>
    public string DashboardMetaText =>
        $"{Loc["Stat.LastPlayed"]} · {LastPlayedText}   |   {Loc["Stat.Launches"]} · {LaunchesText}";

    public string SessionsCountText => PersianFormat.Digits(_history.Records.Count.ToString(CultureInfo.InvariantCulture));

    public string LongestSessionText => _history.Records.Count == 0
        ? Loc["Stat.Never"]
        : PersianFormat.Elapsed(TimeSpan.FromSeconds(_history.Records.Max(r => Math.Max(0, r.DurationSeconds))));

    public string ShortestSessionText => _history.Records.Count == 0
        ? Loc["Stat.Never"]
        : PersianFormat.Elapsed(TimeSpan.FromSeconds(_history.Records.Min(r => Math.Max(0, r.DurationSeconds))));

    /// <summary>Share of recorded sessions where the game actually started and closed cleanly.</summary>
    public string CompletionRateText
    {
        get
        {
            IReadOnlyList<SessionRecord> records = _history.Records;
            if (records.Count == 0)
            {
                return Loc["Stat.Never"];
            }

            int completed = records.Count(r => string.Equals(r.Outcome, "completed", StringComparison.Ordinal));
            return PersianFormat.Digits((completed * 100 / records.Count).ToString(CultureInfo.InvariantCulture)) + "%";
        }
    }

    public string RestoredCountText => PersianFormat.Digits(
        _history.Records.Count(r => r.Restored).ToString(CultureInfo.InvariantCulture));

    public string NeverStartedCountText => PersianFormat.Digits(
        _history.Records.Count(r => !string.Equals(r.Outcome, "completed", StringComparison.Ordinal))
            .ToString(CultureInfo.InvariantCulture));

    public string TodayPlayText => PersianFormat.Elapsed(TimeSpan.FromSeconds(
        _history.Records
            .Where(r => r.StartedAt.Date == DateTime.Today)
            .Sum(r => Math.Max(0, r.DurationSeconds))));

    public string WeekPlayText => PersianFormat.Elapsed(TimeSpan.FromSeconds(
        _history.Records
            .Where(r => r.StartedAt >= DateTime.Today.AddDays(-6))
            .Sum(r => Math.Max(0, r.DurationSeconds))));

    public string ActiveDaysText => PersianFormat.Digits(
        _history.Records.Select(r => r.StartedAt.Date).Distinct().Count().ToString(CultureInfo.InvariantCulture));

    public string FirstUsedText => _history.Records.Count == 0
        ? Loc["Stat.Never"]
        : PersianFormat.Date(_history.Records.Min(r => r.StartedAt));

    /// <summary>Mean session length taken from the recorded session history.</summary>
    public string AverageSessionText
    {
        get
        {
            IReadOnlyList<SessionRecord> records = _history.Records;
            if (records.Count == 0)
            {
                return Loc["Stat.Never"];
            }

            double averageSeconds = records.Average(r => (double)Math.Max(0, r.DurationSeconds));
            return PersianFormat.Elapsed(TimeSpan.FromSeconds(averageSeconds));
        }
    }

    /// <summary>Opt-in: launch straight into the tray instead of showing the window.</summary>
    public bool StartMinimizedEnabled
    {
        get => _startMinimizedEnabled;
        set
        {
            if (SetProperty(ref _startMinimizedEnabled, value))
            {
                _settings.UpdateStartMinimized(value);
            }
        }
    }

    public System.Drawing.Icon? TrayIcon => _icons.GetIcon(GamePath);

    public ImageSource? WindowIcon => _icons.GetImageSource(GamePath);

    public string TargetDateText => PersianFormat.Date(_targetDate);

    /// <summary>The date actually applied to game sessions (parsed from settings).</summary>
    public DateTime TargetGameDate => _targetDate;

    public string GamePath
    {
        get => _gamePath;
        set
        {
            if (SetProperty(ref _gamePath, value ?? string.Empty))
            {
                RefreshPathStatus();
                _openFolderCommand.RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>Editable game date (yyyy-MM-dd); committed on every valid keystroke batch.</summary>
    public string TargetDateInput
    {
        get => _targetDateInput;
        set
        {
            if (!SetProperty(ref _targetDateInput, value ?? string.Empty))
            {
                return;
            }

            if (DateTime.TryParseExact(
                    _targetDateInput.Trim(),
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateTime parsed) && parsed != _targetDate)
            {
                _targetDate = parsed;
                _settings.UpdateTargetDate(parsed.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                OnPropertyChanged(nameof(TargetDateText));
                OnPropertyChanged(nameof(TargetGameDate));
            }
        }
    }

    public bool AutoStartEnabled
    {
        get => _autoStartEnabled;
        set
        {
            if (!SetProperty(ref _autoStartEnabled, value))
            {
                return;
            }

            try
            {
                AutoStartService.SetEnabled(value);
                _settings.UpdateAutoStart(value);
            }
            catch (Exception ex)
            {
                Trace.WriteLine($"[GtaVPlayApp] Auto-start toggle failed: {ex.Message}");
                _autoStartEnabled = !value;
                OnPropertyChanged();
                AddLog("Log.AutoStartFailed", DangerBrush, ex.Message);
            }
        }
    }

    public bool AutoTrayEnabled
    {
        get => _autoTrayEnabled;
        set
        {
            if (SetProperty(ref _autoTrayEnabled, value))
            {
                _settings.UpdateAutoMinimizeToTray(value);
            }
        }
    }

    public bool HotkeyEnabled
    {
        get => _hotkeyEnabled;
        set
        {
            if (SetProperty(ref _hotkeyEnabled, value))
            {
                _settings.UpdateHotkey(value);
            }
        }
    }

    public bool HasHistory
    {
        get => _hasHistory;
        private set => SetProperty(ref _hasHistory, value);
    }

    public string PathStatusText
    {
        get => _pathStatusText;
        private set => SetProperty(ref _pathStatusText, value);
    }

    public Brush PathStatusBrush
    {
        get => _pathStatusBrush;
        private set => SetProperty(ref _pathStatusBrush, value);
    }

    public string CurrentDateText
    {
        get => _currentDateText;
        private set => SetProperty(ref _currentDateText, value);
    }

    public string SessionElapsedText
    {
        get => _sessionElapsedText;
        private set => SetProperty(ref _sessionElapsedText, value);
    }

    public string GameStatusText
    {
        get => _gameStatusText;
        private set => SetProperty(ref _gameStatusText, value);
    }

    public Brush GameStatusBrush
    {
        get => _gameStatusBrush;
        private set => SetProperty(ref _gameStatusBrush, value);
    }

    public string AutoTimeText
    {
        get => _autoTimeText;
        private set => SetProperty(ref _autoTimeText, value);
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public Brush StatusBrush
    {
        get => _statusBrush;
        private set => SetProperty(ref _statusBrush, value);
    }

    public string StatusDetail
    {
        get => _statusDetail;
        private set => SetProperty(ref _statusDetail, value);
    }

    public bool IsProgressVisible
    {
        get => _isProgressVisible;
        private set => SetProperty(ref _isProgressVisible, value);
    }

    public bool IsProgressIndeterminate
    {
        get => _isProgressIndeterminate;
        private set => SetProperty(ref _isProgressIndeterminate, value);
    }

    public bool SystemWarningVisible
    {
        get => _systemWarningVisible;
        private set => SetProperty(ref _systemWarningVisible, value);
    }

    public string SystemWarningText
    {
        get => _systemWarningText;
        private set => SetProperty(ref _systemWarningText, value);
    }

    // ═══════════ Commands ═══════════

    public ICommand LaunchGameCommand => _launchCommand;
    public ICommand RestoreDateCommand => _restoreCommand;
    public ICommand BrowsePathCommand => _browseCommand;
    public ICommand SavePathCommand => _savePathCommand;
    public ICommand ClearLogCommand => _clearLogCommand;
    public ICommand ToggleLanguageCommand => _toggleLanguageCommand;
    public ICommand ClearHistoryCommand => _clearHistoryCommand;
    public ICommand ShowAboutCommand => _showAboutCommand;
    public ICommand OpenFolderCommand => _openFolderCommand;
    public ICommand TestPathCommand => _testPathCommand;
    public ICommand CopyPathCommand => _copyPathCommand;
    public ICommand ExportLogCommand => _exportLogCommand;
    public ICommand CopyLogCommand => _copyLogCommand;
    public ICommand BackupSettingsCommand => _backupCommand;
    public ICommand ImportSettingsCommand => _importCommand;
    public ICommand CopyDiagnosticsCommand => _diagnosticsCommand;
    public ICommand FactoryResetCommand => _factoryResetCommand;
    public ICommand OpenGitHubCommand => _openGitHubCommand;
    public ICommand OpenDataFolderCommand => _openDataFolderCommand;
    public ICommand OpenSettingsFileCommand => _openSettingsFileCommand;
    public ICommand CopyStatisticsCommand => _copyStatisticsCommand;
    public ICommand ResetTargetDateCommand => _resetTargetDateCommand;
    public ICommand SetChartRangeCommand => _setChartRangeCommand;

    public ICommand SetChartMetricCommand => _setChartMetricCommand;
    public ICommand OpenExternalLinkCommand => _openExternalLinkCommand;
    public ICommand CopyDeveloperEmailCommand => _copyDeveloperEmailCommand;

    /// <summary>Developer contact card values (static by design — this is the author's identity).</summary>
    public string DeveloperName => "DeZ4p";

    public string DeveloperTelegram => "https://t.me/DeZ4p";

    public string DeveloperGitHub => "https://github.com/DeZ4p";

    public string DeveloperEmail => "babak.inj3ct0r@gmail.com";

    public string DeveloperMailto => "mailto:babak.inj3ct0r@gmail.com";

    // ═══════════ Lifecycle ═══════════

    /// <summary>
    /// Startup health check (runs every launch): restores a leftover date change, resumes
    /// watching a still-running game, or warns when the clock sits in the past with no snapshot.
    /// </summary>
    public async Task InitializeAsync()
    {
        try
        {
            if (_stateStore.HasPending)
            {
                RestoreSnapshot? pending = _stateStore.Load();
                if (GameProcessWatcher.IsAnyGameRunning())
                {
                    AddLog("Log.ResumeWatch", WarningBrush);
                    _sessionStartedAt = pending?.CapturedAtUtc.ToLocalTime();
                    StartWatchSession();
                }
                else
                {
                    AddLog("Log.RestoreLeftover", WarningBrush);
                    _ = await RestoreDateCoreAsync(interactive: false);
                }
            }
            else if (DateTime.Now.Year < 2020)
            {
                SystemWarningText = Loc["Warn.DatePast"];
                SystemWarningVisible = true;
                AddLog("Log.PastDate", WarningBrush);
            }
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"[GtaVPlayApp] Startup check failed: {ex}");
            AddLog("Log.StartupCheckFailed", WarningBrush, ex.Message);
        }
    }

    /// <summary>Cleanup for a normal window close (no live session): best-effort restore, fast.</summary>
    public void PrepareShutdown()
    {
        _watchCts?.Cancel();
        _clockTimer.Stop();

        try
        {
            if (_stateStore.HasPending && !GameProcessWatcher.IsAnyGameRunning())
            {
                RestoreSnapshot? snapshot = _stateStore.Load();
                if (snapshot is not null)
                {
                    RestoreReport report = _timeService.Restore(snapshot, forceResync: false);
                    if (report.TimeSet || report.Resynced)
                    {
                        _stateStore.Clear();
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"[GtaVPlayApp] Shutdown restore failed: {ex}");
        }

        // Icon release is intentionally NOT done here: the tray icon may still be alive
        // until MainWindow.OnWindowClosed disposes it (call ReleaseIconResources there).
    }

    /// <summary>
    /// Tray exit while the game is running: stop watching but KEEP the pending snapshot so the
    /// next launch (or its health check) restores the date automatically.
    /// </summary>
    public void PrepareShutdownForExit()
    {
        _watchCts?.Cancel();
        EndSessionFlags();
        _clockTimer.Stop();
        // Icon release happens in MainWindow.OnWindowClosed, after the tray is disposed.
    }

    /// <summary>
    /// Releases cached icon resources. Must be called only after the tray NotifyIcon
    /// has been disposed (its icon clone is independent, but the shared instance dies here).
    /// </summary>
    public void ReleaseIconResources() => _icons.Release();

    /// <summary>Tray menu entry — same guarded manual restore as the UI button.</summary>
    public void RestoreDateFromTray()
    {
        _ = RestoreDateCoreAsync(interactive: true);
    }

    // ═══════════ Launch flow ═══════════

    private bool CanLaunch() => !_isBusy && !_sessionActive;

    private async Task LaunchGameAsync()
    {
        if (_isBusy || _sessionActive)
        {
            return;
        }

        string gamePath = GamePath.Trim();
        if (string.IsNullOrEmpty(gamePath) || !Path.IsPathRooted(gamePath))
        {
            AddLog("Log.InvalidPath", DangerBrush);
            SetState(UiState.Error, "Detail.PathInvalid");
            return;
        }

        if (!File.Exists(gamePath))
        {
            AddLog("Log.PathNotFound", DangerBrush, gamePath);
            SetState(UiState.Error, "Detail.FileMissing");
            RefreshPathStatus();
            return;
        }

        _isBusy = true;
        LaunchBannerVisible = true;
        RefreshCommandStates();
        RestoreSnapshot? snapshot = null;

        try
        {
            SetState(UiState.PreparingDate, "Detail.PrepareTime");
            _sessionStartedAt = DateTime.Now; // real wall clock, captured before the date change

            _settings.UpdateGamePath(gamePath);
            RefreshPathStatus();
            OnPropertyChanged(nameof(WindowIcon));
            OnPropertyChanged(nameof(TrayIcon));

            snapshot = await Task.Run(() =>
            {
                int originalStart = _timeService.ReadW32TimeStart();
                bool wasRunning = _timeService.IsServiceRunning();
                RestoreSnapshot captured = RestoreSnapshot.Capture(originalStart, wasRunning);

                // Persist BEFORE any mutation: a crash from here on is still recoverable.
                _stateStore.Save(captured);
                _timeService.DisableAutomaticTime();
                _timeService.SetLocalDate(_targetDate);
                return captured;
            });

            AddLog("Log.AutoTimeOff", SuccessBrush);
            AddLog("Log.DateSet", SuccessBrush, _targetDate);
            RefreshAutoTimeStatus();

            SetState(UiState.Launching, "Detail.Launching");
            var startInfo = new ProcessStartInfo
            {
                FileName = gamePath,
                WorkingDirectory = Path.GetDirectoryName(gamePath) ?? string.Empty,
                UseShellExecute = true,
            };

            using (Process? process = Process.Start(startInfo))
            {
                if (process is null)
                {
                    throw new InvalidOperationException("Process.Start returned null.");
                }
            }

            AddLog("Log.GameLaunched", InfoBrush);
            _totalLaunches++;
            _lastPlayedLocal = DateTime.Now;
            PersistStatistics();
            RefreshStatistics();
            StartWatchSession();
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"[GtaVPlayApp] Launch failed: {ex}");
            LaunchBannerVisible = false;
            AddLog("Log.LaunchFailed", DangerBrush, ex.Message);
            SetState(UiState.Error, "Detail.LaunchError");
            await RollbackAfterFailureAsync(snapshot);
        }
        finally
        {
            _isBusy = false;
            RefreshCommandStates();
        }
    }

    private async Task RollbackAfterFailureAsync(RestoreSnapshot? snapshot)
    {
        if (snapshot is null || !_stateStore.HasPending)
        {
            return;
        }

        try
        {
            await Task.Run(() =>
            {
                RestoreReport report = _timeService.Restore(snapshot, forceResync: true);
                if (report.TimeSet || report.Resynced)
                {
                    _stateStore.Clear();
                }
            });
            AddLog("Log.Rollback", SuccessBrush);
            RefreshAutoTimeStatus();
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"[GtaVPlayApp] Rollback failed: {ex}");
            AddLog("Log.RollbackFailed", DangerBrush);
        }
    }

    // ═══════════ Watch session ═══════════

    private void StartWatchSession()
    {
        _watchCts = new CancellationTokenSource();
        _sessionActive = true;
        _sessionStopwatch = Stopwatch.StartNew();
        _sessionStartedAt ??= DateTime.Now;
        OnPropertyChanged(nameof(IsSessionActive));
        RefreshCommandStates();

        SetState(UiState.Monitoring, "Detail.Monitoring");
        SetGameStatus(running: false);
        _ = WatchLoopAsync(_watchCts.Token);
    }

    private async Task WatchLoopAsync(CancellationToken token)
    {
        try
        {
            WatchOutcome outcome = await _watcher.WatchAsync(
                Environment.TickCount64,
                name =>
                {
                    AddLog("Log.ProcessSeen", InfoBrush, name);
                    LaunchBannerVisible = false;
                    SetGameStatus(running: true);
                    SetState(UiState.GameRunning, "Detail.GameRunning");
                    if (AutoTrayEnabled)
                    {
                        RequestHideForGame?.Invoke();
                    }
                },
                () => AddLog("Log.WaitingStart", InfoBrush),
                token);

            await HandleWatchOutcomeAsync(outcome);
        }
        catch (OperationCanceledException)
        {
            // Intentional cancellation (manual restore or shutdown) — nothing to clean up here.
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"[GtaVPlayApp] Watch failed: {ex}");
            AddLog("Log.WatchFailed", DangerBrush, ex.Message);
            SetState(UiState.Error, "Detail.WatchError");
            EndSessionFlags();
        }
    }

    private async Task HandleWatchOutcomeAsync(WatchOutcome outcome)
    {
        DateTime startedAt = _sessionStartedAt ?? DateTime.Now;
        TimeSpan duration = _sessionStopwatch?.Elapsed ?? TimeSpan.Zero;
        EndSessionFlags();

        if (outcome == WatchOutcome.GameExited)
        {
            AddLog("Log.GameClosed", SuccessBrush);
        }
        else
        {
            AddLog("Log.NeverStarted", WarningBrush);
        }

        SetGameStatus(running: false);
        _totalPlaySeconds += (long)Math.Max(0, duration.TotalSeconds);
        PersistStatistics();
        RefreshStatistics();
        bool restored = await RestoreDateCoreAsync(interactive: false);

        if (restored && CloseAfterRestore)
        {
            RequestExitApplication?.Invoke();
        }

        _history.Add(new SessionRecord
        {
            StartedAt = startedAt,
            DurationSeconds = (int)Math.Max(0, duration.TotalSeconds),
            Outcome = outcome == WatchOutcome.GameExited ? "completed" : "never-started",
            Restored = restored,
        });
        RefreshHistory();
    }

    private void EndSessionFlags()
    {
        LaunchBannerVisible = false;
        _sessionActive = false;
        _sessionStopwatch?.Stop();
        _sessionStopwatch = null;
        _sessionStartedAt = null;
        _watchCts?.Dispose();
        _watchCts = null;
        OnPropertyChanged(nameof(IsSessionActive));
        RefreshCommandStates();
        SessionElapsedText = PersianFormat.Elapsed(TimeSpan.Zero);
    }

    // ═══════════ Restore flow ═══════════

    private void RestoreDateInteractive() => _ = RestoreDateCoreAsync(interactive: true);

    /// <summary>
    /// The single restore path used by the UI button, the tray menu, the session-end hook,
    /// and the startup health check. Returns true when the clock is known to be correct again.
    /// </summary>
    private async Task<bool> RestoreDateCoreAsync(bool interactive)
    {
        if (_isBusy)
        {
            return false;
        }

        if (_sessionActive)
        {
            if (!interactive)
            {
                return false;
            }

            System.Windows.MessageBoxResult answer = System.Windows.MessageBox.Show(
                Loc["Msg.RestoreConfirm"],
                App.MainWindowTitle,
                System.Windows.MessageBoxButton.YesNo,
                System.Windows.MessageBoxImage.Warning);
            if (answer != System.Windows.MessageBoxResult.Yes)
            {
                return false;
            }

            _watchCts?.Cancel();
            EndSessionFlags();
        }

        _isBusy = true;
        IsRestoringDate = true;
        RefreshCommandStates();

        try
        {
            SetState(UiState.Restoring, "Detail.Restoring");

            RestoreSnapshot? snapshot = _stateStore.Load();
            if (snapshot is not null)
            {
                RestoreReport report = await Task.Run(() => _timeService.Restore(snapshot, forceResync: true));
                return ApplyRestoreReport(report, fromSnapshot: true);
            }

            return await RestoreWithoutSnapshotAsync(interactive);
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"[GtaVPlayApp] Restore failed: {ex}");
            AddLog("Log.RestoreFailed", DangerBrush, ex.Message);
            SetState(UiState.Error, "Detail.RestoreError");
            return false;
        }
        finally
        {
            _isBusy = false;
            IsRestoringDate = false;
            RefreshCommandStates();
            RefreshAutoTimeStatus();
        }
    }

    private async Task<bool> RestoreWithoutSnapshotAsync(bool interactive)
    {
        int startValue = _timeService.ReadW32TimeStart();

        if (startValue == SystemTimeService.StartDisabledValue)
        {
            if (!interactive)
            {
                AddLog("Msg.StartupNoSync", WarningBrush);
                SetState(UiState.Idle, string.Empty);
                return false;
            }

            System.Windows.MessageBoxResult enable = System.Windows.MessageBox.Show(
                Loc["Msg.AutoTimeEnable"],
                App.MainWindowTitle,
                System.Windows.MessageBoxButton.YesNo,
                System.Windows.MessageBoxImage.Question);
            if (enable != System.Windows.MessageBoxResult.Yes)
            {
                AddLog("Msg.AutoTimeGuidance", WarningBrush);
                SetState(UiState.Idle, string.Empty);
                return false;
            }

            RestoreReport enableReport = await Task.Run(() => _timeService.EnableAutomaticAndResync());
            return ApplyRestoreReport(enableReport, fromSnapshot: false);
        }

        RestoreReport syncReport = await Task.Run(() => _timeService.SyncClock());
        return ApplyRestoreReport(syncReport, fromSnapshot: false);
    }

    private bool ApplyRestoreReport(RestoreReport report, bool fromSnapshot)
    {
        if (report.TimeSet || report.Resynced)
        {
            if (fromSnapshot)
            {
                _stateStore.Clear();
            }

            if (report.Resynced)
            {
                AddLog("Log.Resynced", SuccessBrush);
            }
            else
            {
                AddLog("Log.RestoredSaved", SuccessBrush);
            }

            if (!report.ServiceRestored)
            {
                AddLog("Log.ServiceWarn", WarningBrush);
            }

            SystemWarningVisible = false;
            SetState(UiState.Restored, "Detail.Restored");
            if (NotificationsEnabled)
            {
                NotificationRequested?.Invoke("GTA V Play App", Loc["Tray.BalloonRestored"]);
            }
            RequestShowAfterGame?.Invoke();
            return true;
        }

            AddLog("Log.SyncFailed", WarningBrush);
        SetState(UiState.Error, "Detail.ManualCheck");
        return false;
    }

    // ═══════════ Path / date / settings ═══════════

    private void BrowseForGamePath()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = Loc["Btn.Browse"],
            Filter = "EXE (*.exe)|*.exe",
            CheckFileExists = true,
        };

        try
        {
            string initialDirectory = Path.GetDirectoryName(GamePath) ?? string.Empty;
            if (Directory.Exists(initialDirectory))
            {
                dialog.InitialDirectory = initialDirectory;
            }
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            Trace.WriteLine($"[GtaVPlayApp] Initial directory rejected: {ex.Message}");
        }

        if (dialog.ShowDialog() == true)
        {
            GamePath = dialog.FileName;
        }
    }

    private void SaveGamePath()
    {
        string path = GamePath.Trim();
        bool rooted;
        try
        {
            rooted = Path.IsPathRooted(path);
        }
        catch (ArgumentException ex)
        {
            Trace.WriteLine($"[GtaVPlayApp] Invalid path rejected: {ex.Message}");
            rooted = false;
        }

        if (string.IsNullOrEmpty(path) || !rooted)
        {
            AddLog("Log.InvalidPath", DangerBrush);
            return;
        }

        _settings.UpdateGamePath(path);
        RefreshPathStatus();
        OnPropertyChanged(nameof(WindowIcon));
        OnPropertyChanged(nameof(TrayIcon));
            AddLog("Log.PathSaved", SuccessBrush);
    }

    private void ToggleLanguage()
    {
        Loc.SetLanguage(Loc.Language == "fa" ? "en" : "fa");
        _settings.UpdateLanguage(Loc.Language);
    }

    private void ClearLog()
    {
        Logs.Clear();
        AddLog("Log.LogCleared", InfoBrush);
    }

    private void ClearHistory()
    {
        _history.Clear();
        RefreshHistory();
    }

    // ═══════════ Helpers ═══════════

    private enum UiState
    {
        Idle,
        PreparingDate,
        Launching,
        Monitoring,
        GameRunning,
        Restoring,
        Restored,
        Error,
    }

    private void SetState(UiState state, string detailKey, params object[] args)
    {
        _currentState = state;
        _detailKey = detailKey;
        _detailArgs = args;
        ApplyState();
    }

    /// <summary>Re-renders the status pill from the current state key (also used on language switch).</summary>
    private void ApplyState()
    {
        StatusDetail = string.IsNullOrEmpty(_detailKey)
            ? string.Empty
            : string.Format(Loc[_detailKey], _detailArgs);

        switch (_currentState)
        {
            case UiState.Idle:
                StatusText = Loc["Status.Idle"];
                StatusBrush = InfoBrush;
                IsProgressVisible = false;
                IsProgressIndeterminate = false;
                break;

            case UiState.PreparingDate:
                StatusText = Loc["Status.Preparing"];
                StatusBrush = WarningBrush;
                IsProgressVisible = true;
                IsProgressIndeterminate = true;
                break;

            case UiState.Launching:
                StatusText = Loc["Status.Launching"];
                StatusBrush = WarningBrush;
                IsProgressVisible = true;
                IsProgressIndeterminate = true;
                break;

            case UiState.Monitoring:
                StatusText = Loc["Status.Monitoring"];
                StatusBrush = InfoBrush;
                IsProgressVisible = false;
                IsProgressIndeterminate = false;
                break;

            case UiState.GameRunning:
                StatusText = Loc["Status.GameRunning"];
                StatusBrush = SuccessBrush;
                IsProgressVisible = false;
                IsProgressIndeterminate = false;
                break;

            case UiState.Restoring:
                StatusText = Loc["Status.Restoring"];
                StatusBrush = WarningBrush;
                IsProgressVisible = true;
                IsProgressIndeterminate = true;
                break;

            case UiState.Restored:
                StatusText = Loc["Status.Restored"];
                StatusBrush = SuccessBrush;
                IsProgressVisible = false;
                IsProgressIndeterminate = false;
                break;

            case UiState.Error:
                StatusText = Loc["Status.Error"];
                StatusBrush = DangerBrush;
                IsProgressVisible = false;
                IsProgressIndeterminate = false;
                break;
        }
    }

    private void SetGameStatus(bool running)
    {
        _gameRunning = running;
        GameStatusText = Loc[running ? "Game.Running" : "Game.Closed"];
        GameStatusBrush = running ? SuccessBrush : MutedBrush;
    }

    private void RefreshPathStatus()
    {
        string path = GamePath.Trim();
        if (string.IsNullOrEmpty(path))
        {
            PathStatusText = Loc["Path.NotSet"];
            PathStatusBrush = WarningBrush;
            return;
        }

        bool rooted;
        try
        {
            rooted = Path.IsPathRooted(path);
        }
        catch (ArgumentException)
        {
            rooted = false;
        }

        if (!rooted)
        {
            PathStatusText = Loc["Path.Invalid"];
            PathStatusBrush = DangerBrush;
        }
        else if (!File.Exists(path))
        {
            PathStatusText = Loc["Path.NotFound"];
            PathStatusBrush = DangerBrush;
        }
        else
        {
            PathStatusText = Loc["Path.Valid"];
            PathStatusBrush = SuccessBrush;
        }
    }

    private void RefreshAutoTimeStatus()
    {
        try
        {
            int startValue = _timeService.ReadW32TimeStart();
            AutoTimeText = Loc[startValue == SystemTimeService.StartDisabledValue ? "Auto.Off" : "Auto.On"];
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"[GtaVPlayApp] Auto-time status read failed: {ex.Message}");
            AutoTimeText = Loc["Auto.Unknown"];
        }
    }

    private void RefreshHistory()
    {
        HistoryItems.Clear();
        foreach (SessionRecord record in _history.Records)
        {
            HistoryItems.Add(FormatRecord(record));
        }

        HasHistory = HistoryItems.Count > 0;
    }

    private string FormatRecord(SessionRecord record)
    {
        string outcome = record.Outcome switch
        {
            "never-started" => Loc["Hist.NeverStarted"],
            _ when !record.Restored => Loc["Hist.RestoreFailed"],
            _ => Loc["Hist.Completed"],
        };

        return PersianFormat.DateTimeText(record.StartedAt)
            + "  ·  " + PersianFormat.Elapsed(TimeSpan.FromSeconds(record.DurationSeconds))
            + "  ·  " + outcome;
    }

    private void RefreshClock()
    {
        DateTime now = DateTime.Now;
        CurrentDateText = PersianFormat.Date(now);

        SessionElapsedText = _sessionStopwatch is { IsRunning: true }
            ? PersianFormat.Elapsed(_sessionStopwatch.Elapsed)
            : PersianFormat.Elapsed(TimeSpan.Zero);
    }

    private void OnClockTick(object? sender, EventArgs e)
    {
        RefreshClock();
        RefreshStatusSurface();
    }

    /// <summary>
    /// Re-raises every status read-out once a second. WPF can miss a notification that was
    /// raised while a page was being re-templated, which used to leave the dashboard showing a
    /// stale game state until the user switched tabs — this makes the surface self-healing.
    /// </summary>
    private void RefreshStatusSurface()
    {
        OnPropertyChanged(nameof(GameStatusText));
        OnPropertyChanged(nameof(GameStatusBrush));
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(StatusBrush));
        OnPropertyChanged(nameof(DashboardMetaText));
        OnPropertyChanged(nameof(IsSessionActive));
        OnPropertyChanged(nameof(SessionElapsedText));
        OnPropertyChanged(nameof(IsRestoringDate));
    }

    /// <summary>Recomputes every language-dependent derived string after a switch.</summary>
    private void OnLanguageChanged()
    {
        // Pass 1 (synchronous, cheap): every visible string flips in the same layout pass,
        // so the switch reads as instant. The UI never waits for charts or history.
        ApplyState();
        SetGameStatus(_gameRunning);
        RefreshPathStatus();
        RefreshAutoTimeStatus();
        foreach (LogEntry entry in Logs)
        {
            entry.NotifyLanguageChanged();
        }

        RefreshClock();
        OnPropertyChanged(nameof(VersionText));
        OnPropertyChanged(nameof(TargetDateText));
        OnPropertyChanged(nameof(ChartPeakText));
        OnPropertyChanged(nameof(LaunchBannerText));
        if (SystemWarningVisible)
        {
            SystemWarningText = Loc["Warn.DatePast"];
        }

        // Pass 2 (deferred, off the critical path): data-heavy aggregates rebuild once the
        // text is already on screen — perceived switch time drops to a single frame.
        RunDeferred(() =>
        {
            RefreshHistory();
            RefreshStatistics();
        });
    }

    /// <summary>Queues work at background dispatcher priority; falls back to inline when there is no dispatcher.</summary>
    private static void RunDeferred(Action work)
    {
        System.Windows.Threading.Dispatcher? dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess() is false)
        {
            dispatcher?.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, work);
            return;
        }

        dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, work);
    }

    private void RefreshCommandStates()
    {
        _launchCommand.RaiseCanExecuteChanged();
        _restoreCommand.RaiseCanExecuteChanged();
        _browseCommand.RaiseCanExecuteChanged();
        _savePathCommand.RaiseCanExecuteChanged();
        _openFolderCommand.RaiseCanExecuteChanged();
        _copyPathCommand.RaiseCanExecuteChanged();
        _exportLogCommand.RaiseCanExecuteChanged();
        _copyLogCommand.RaiseCanExecuteChanged();
        _factoryResetCommand.RaiseCanExecuteChanged();
    }

    /// <summary>Opens the game folder in Explorer (selects nothing — the directory itself).</summary>
    private void OpenGameFolder()
    {
        try
        {
            string directory = Path.GetDirectoryName(GamePath.Trim()) ?? string.Empty;
            if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
            {
                AddLog("Log.PathNotFound", DangerBrush, GamePath);
                return;
            }

            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{directory}\"")
            {
                UseShellExecute = true,
            });
        }
        catch (Exception ex)
        {
            // Localized microcopy follows (what happened + what to do next, §24.5).
            Trace.WriteLine($"[GtaVPlayApp] Open game folder failed: {ex}");
            AddLog("Log.OpenFolderFailed", WarningBrush, ex.Message);
        }
    }

    /// <summary>Verifies the install on disk: finds the launcher file (PlayGTAV.exe / GTA5.exe)
    /// or reports the most common cause — a Defender quarantine (§24.5 microcopy).</summary>
    private void TestGameInstallation()
    {
        string directory = Path.GetDirectoryName(GamePath.Trim()) ?? string.Empty;
        if (string.IsNullOrWhiteSpace(directory))
        {
            PathStatusText = Loc["Path.NotSet"];
            PathStatusBrush = WarningBrush;
            AddLog("Path.NotSet", WarningBrush);
            return;
        }

        string playGtav = Path.Combine(directory, "PlayGTAV.exe");
        string gta5 = Path.Combine(directory, "GTA5.exe");

        if (File.Exists(playGtav))
        {
            PathStatusText = string.Format(CultureInfo.CurrentCulture, Loc["Path.TestOk"], "PlayGTAV.exe");
            PathStatusBrush = SuccessBrush;
            AddLog("Path.TestOk", SuccessBrush, "PlayGTAV.exe");
        }
        else if (File.Exists(gta5))
        {
            PathStatusText = string.Format(CultureInfo.CurrentCulture, Loc["Path.TestOk"], "GTA5.exe");
            PathStatusBrush = SuccessBrush;
            AddLog("Path.TestOk", SuccessBrush, "GTA5.exe");
        }
        else
        {
            PathStatusText = Loc["Path.TestMissing"];
            PathStatusBrush = DangerBrush;
            AddLog("Path.TestMissing", DangerBrush);
        }
    }

    // ═══════════ Tools: detection, clipboard, export, backup, reset (§25.2) ═══════════

    private void CopyGamePath() => CopyToClipboard(GamePath, "Log.PathCopied");

    /// <summary>Opens the project page in the default browser; falls back to showing the URL.</summary>
    private void OpenGitHub()
    {
        try
        {
            Process.Start(new ProcessStartInfo(AppLinks.GitHubUrl) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"[GtaVPlayApp] GitHub launch failed: {ex.Message}");
            System.Windows.MessageBox.Show(
                AppLinks.GitHubUrl,
                App.MainWindowTitle,
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Information);
        }
    }

    private void CopyLog()
    {
        if (Logs.Count == 0)
        {
            return;
        }

        CopyToClipboard(string.Join(Environment.NewLine, BuildLogLines()), "Log.LogCopied");
    }

    /// <summary>Clipboard access is best-effort: another process may hold the clipboard open.</summary>
    private void CopyToClipboard(string text, string successKey)
    {
        try
        {
            System.Windows.Clipboard.SetText(text ?? string.Empty);
            AddLog(successKey, SuccessBrush);
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"[GtaVPlayApp] Clipboard write failed: {ex}");
            AddLog("Log.ClipboardFailed", DangerBrush, ex.Message);
        }
    }

    private List<string> BuildLogLines()
    {
        List<string> lines = [$"GTA V Play App — {VersionText} — {PersianFormat.DateTimeText(DateTime.Now)}"];
        foreach (LogEntry entry in Logs)
        {
            lines.Add($"{entry.Time}  {entry.Message}");
        }

        return lines;
    }

    private void ExportLog()
    {
        Microsoft.Win32.SaveFileDialog dialog = new()
        {
            Title = Loc["Btn.ExportLog"],
            Filter = "Text (*.txt)|*.txt|All files (*.*)|*.*",
            DefaultExt = ".txt",
            FileName = "GtaVPlayApp-log-" + DateTime.Now.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture) + ".txt",
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            File.WriteAllLines(dialog.FileName, BuildLogLines());
            AddLog("Log.LogExported", SuccessBrush, Path.GetFileName(dialog.FileName));
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"[GtaVPlayApp] Log export failed: {ex}");
            AddLog("Log.ExportFailed", DangerBrush, ex.Message);
        }
    }

    private void BackupSettings()
    {
        Microsoft.Win32.SaveFileDialog dialog = new()
        {
            Title = Loc["Btn.Backup"],
            Filter = "JSON (*.json)|*.json|All files (*.*)|*.*",
            DefaultExt = ".json",
            FileName = "GtaVPlayApp-settings-" + DateTime.Now.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture) + ".json",
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        if (_settings.ExportTo(dialog.FileName))
        {
            AddLog("Log.BackupSaved", SuccessBrush, Path.GetFileName(dialog.FileName));
        }
        else
        {
            AddLog("Log.BackupFailed", DangerBrush, dialog.FileName);
        }
    }

    private void ImportSettings()
    {
        Microsoft.Win32.OpenFileDialog dialog = new()
        {
            Title = Loc["Btn.Import"],
            Filter = "JSON (*.json)|*.json|All files (*.*)|*.*",
            DefaultExt = ".json",
            CheckFileExists = true,
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        if (!_settings.ImportFrom(dialog.FileName))
        {
            AddLog("Log.BackupFailed", DangerBrush, Path.GetFileName(dialog.FileName));
            return;
        }

        ReloadFromSettings();
        AddLog("Log.BackupRestored", SuccessBrush);
    }

    /// <summary>Re-reads every bound value after an import or a factory reset.</summary>
    private void ReloadFromSettings()
    {
        GamePath = _settings.GamePath;

        _targetDateInput = _settings.TargetDate;
        OnPropertyChanged(nameof(TargetDateInput));
        if (DateTime.TryParseExact(
                _settings.TargetDate,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateTime parsedTarget))
        {
            _targetDate = parsedTarget;
            OnPropertyChanged(nameof(TargetDateText));
            OnPropertyChanged(nameof(TargetGameDate));
        }

        _autoTrayEnabled = _settings.AutoMinimizeToTray;
        OnPropertyChanged(nameof(AutoTrayEnabled));
        _hotkeyEnabled = _settings.HotkeyEnabled;
        OnPropertyChanged(nameof(HotkeyEnabled));
        _autoStartEnabled = AutoStartService.IsEnabled();
        OnPropertyChanged(nameof(AutoStartEnabled));
        _startMinimizedEnabled = _settings.StartMinimized;
        OnPropertyChanged(nameof(StartMinimizedEnabled));
        _alwaysOnTopEnabled = _settings.AlwaysOnTop;
        OnPropertyChanged(nameof(AlwaysOnTopEnabled));
        _notificationsEnabled = _settings.NotificationsEnabled;
        OnPropertyChanged(nameof(NotificationsEnabled));
        _closeAfterRestore = _settings.CloseAfterRestore;
        OnPropertyChanged(nameof(CloseAfterRestore));

        LoadStatisticsFromSettings();
        RefreshStatistics();
        RefreshHistory();
    }

    private void LoadStatisticsFromSettings()
    {
        _totalLaunches = _settings.TotalLaunches;
        _totalPlaySeconds = _settings.TotalPlaySeconds;
        _lastPlayedLocal = DateTime.TryParse(
            _settings.LastPlayedUtc,
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind,
            out DateTime parsedLastPlayed)
            ? parsedLastPlayed.ToLocalTime()
            : null;
    }

    private void PersistStatistics() =>
        _settings.UpdateStatistics(
            _totalLaunches,
            _totalPlaySeconds,
            _lastPlayedLocal?.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture) ?? string.Empty);

    /// <summary>Log search predicate — matches the localized message or the timestamp.</summary>
    private bool FilterLogEntry(object item)
    {
        if (string.IsNullOrWhiteSpace(_logSearchText) || item is not LogEntry entry)
        {
            return true;
        }

        return entry.Message.Contains(_logSearchText, StringComparison.CurrentCultureIgnoreCase) ||
               entry.Time.Contains(_logSearchText, StringComparison.CurrentCultureIgnoreCase);
    }

    /// <summary>Opens %LOCALAPPDATA%\GtaVPlayApp (settings, session history, restore snapshot).</summary>
    /// <summary>Opens a whitelisted external link (https or mailto only — never arbitrary schemes).</summary>
    /// <summary>Copies the author email to the clipboard (developer page shortcut).</summary>
    private void CopyDeveloperEmail() => CopyToClipboard(DeveloperEmail, "Log.EmailCopied");

    private void OpenExternalLink(object? parameter)
    {
        string target = parameter?.ToString() ?? string.Empty;
        if (!Uri.TryCreate(target, UriKind.Absolute, out Uri? uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeMailto))
        {
            AddLog("Log.BadLink", DangerBrush);
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo { FileName = uri.AbsoluteUri, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"[GtaVPlayApp] Link failed: {ex}");
            AddLog("Log.LinkFailed", DangerBrush, ex.Message);
        }
    }

    private void OpenDataFolder()
    {
        try
        {
            string directory = Path.GetDirectoryName(SettingsService.SettingsFilePath) ?? string.Empty;
            if (Directory.Exists(directory))
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"\"{directory}\"")
                {
                    UseShellExecute = true,
                });
            }
            else
            {
                AddLog("Log.PathNotFound", WarningBrush, directory);
            }
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"[GtaVPlayApp] Open data folder failed: {ex}");
            AddLog("Log.OpenFolderFailed", WarningBrush, ex.Message);
        }
    }

    /// <summary>Opens settings.json in the default editor (diagnostics / manual tweaks).</summary>
    private void OpenSettingsFile()
    {
        try
        {
            string path = SettingsService.SettingsFilePath;
            if (!File.Exists(path))
            {
                _settings.UpdateGamePath(_settings.GamePath); // touch: writes the file with current values
            }

            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"[GtaVPlayApp] Open settings file failed: {ex}");
            AddLog("Log.OpenFolderFailed", WarningBrush, ex.Message);
        }
    }

    /// <summary>Copy the whole statistics block (support, sharing, bug reports).</summary>
    private void CopyStatistics()
    {
        List<string> lines =
        [
            "GTA V Play App — statistics",
            $"{Loc["Stat.Launches"]}: {LaunchesText}",
            $"{Loc["Stat.Sessions"]}: {SessionsCountText}",
            $"{Loc["Stat.TotalPlay"]}: {TotalPlayText}",
            $"{Loc["Stat.Average"]}: {AverageSessionText}",
            $"{Loc["Stat.Longest"]}: {LongestSessionText}",
            $"{Loc["Stat.Shortest"]}: {ShortestSessionText}",
            $"{Loc["Stat.Completion"]}: {CompletionRateText}",
            $"{Loc["Stat.Restored"]}: {RestoredCountText}",
            $"{Loc["Stat.NeverStarted"]}: {NeverStartedCountText}",
            $"{Loc["Stat.Today"]}: {TodayPlayText}",
            $"{Loc["Stat.Week"]}: {WeekPlayText}",
            $"{Loc["Stat.ActiveDays"]}: {ActiveDaysText}",
            $"{Loc["Stat.LastPlayed"]}: {LastPlayedText}",
            $"{Loc["Stat.FirstUsed"]}: {FirstUsedText}",
        ];

        CopyToClipboard(string.Join(Environment.NewLine, lines), "Log.StatsCopied");
    }

    /// <summary>Restores the documented default game date (2017-10-18).</summary>
    private void ResetTargetDate()
    {
        TargetDateInput = SettingsService.DefaultTargetDate;
        AddLog("Log.DateReset", SuccessBrush, SettingsService.DefaultTargetDate);
    }

    /// <summary>Rainbow ramp used by the charts — one hue per data point, in visual order.</summary>
    private static readonly string[] ChartRamp =
    [
        "#FBBF24", "#FB923C", "#F87171", "#F472B6", "#C084FC", "#818CF8", "#38BDF8", "#22D3EE",
    ];

    /// <summary>Completion ring geometry (radius 30, thickness 9 → 20.94 dash units per turn).</summary>
    private const double CompletionRingCircumference = 20.94;

    /// <summary>Percentage of sessions that ended cleanly, 0 when there is no history at all.</summary>
    public double CompletionRateValue
    {
        get
        {
            IReadOnlyList<SessionRecord> records = _history.Records;
            if (records.Count == 0)
            {
                return 0;
            }

            int completed = records.Count(r => string.Equals(r.Outcome, "completed", StringComparison.Ordinal));
            return completed * 100.0 / records.Count;
        }
    }

    /// <summary>Dash pattern for the completion ring: [visible arc, full turn].</summary>
    public DoubleCollection CompletionRingDash
    {
        get
        {
            double filled = Math.Clamp(CompletionRateValue, 0, 100) / 100 * CompletionRingCircumference;
            return [Math.Max(0.0001, filled), CompletionRingCircumference];
        }
    }

    /// <summary>Builds a vertical gradient (opaque hue at the cap, transparent foot) for one bar.</summary>
    private static Brush BuildBarBrush(string hex, double opacityAtCap = 1.0)
    {
        Color baseColor = (Color)ColorConverter.ConvertFromString(hex);
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0.5, 0),
            EndPoint = new Point(0.5, 1),
        };
        brush.GradientStops.Add(new GradientStop(baseColor, 0));
        brush.GradientStops.Add(new GradientStop(
            Color.FromArgb((byte)(255 * 0.45 * opacityAtCap), baseColor.R, baseColor.G, baseColor.B), 1));
        brush.Freeze();
        return brush;
    }

    /// <summary>Switches the chart window (7 days … 2 years) and rebuilds every series.</summary>
    private void SetChartRange(object? parameter)
    {
        if (!int.TryParse(parameter?.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int days) ||
            days is not (7 or 30 or 90 or 270 or 365 or 730) ||
            days == _chartRangeDays)
        {
            return;
        }

        _chartRangeDays = days;
        _settings.UpdateChartRangeDays(days);
        OnPropertyChanged(nameof(ChartRangeDays));
        OnPropertyChanged(nameof(IsRange7));
        OnPropertyChanged(nameof(IsRange30));
        OnPropertyChanged(nameof(IsRange90));
        OnPropertyChanged(nameof(IsRange270));
        OnPropertyChanged(nameof(IsRange365));
        OnPropertyChanged(nameof(IsRange730));
        RefreshCharts();
    }

    /// <summary>Switches what the bars measure (time / sessions / daily average).</summary>
    private void SetChartMetric(object? parameter)
    {
        if (!int.TryParse(parameter?.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int metric) ||
            metric is not (0 or 1 or 2) ||
            metric == _chartMetric)
        {
            return;
        }

        _chartMetric = metric;
        _settings.UpdateChartMetric(metric);
        OnPropertyChanged(nameof(ChartMetric));
        OnPropertyChanged(nameof(IsMetricTime));
        OnPropertyChanged(nameof(IsMetricSessions));
        OnPropertyChanged(nameof(IsMetricAverage));
        RefreshCharts();
    }

    /// <summary>Rebuilds every chart series (range buckets, recent sessions, month comparison).</summary>
    private void RefreshCharts()
    {
        const double MaxBarHeight = 118;
        const double MinBarHeight = 6;

        // Bucket width per window: 1 day (week view) → 60 days (two-year view), capped at 18 bars.
        int bucketDays = _chartRangeDays switch
        {
            <= 7 => 1,
            <= 30 => 3,
            <= 90 => 7,
            <= 270 => 15,
            <= 365 => 30,
            _ => 60,
        };

        int bucketCount = (int)Math.Ceiling(_chartRangeDays / (double)bucketDays);
        List<(string Label, double Seconds, int Sessions)> buckets = [];
        for (int bucket = bucketCount - 1; bucket >= 0; bucket--)
        {
            DateTime bucketStart = DateTime.Today.AddDays(-bucket * bucketDays - (bucketDays - 1));
            DateTime bucketEnd = bucketStart.AddDays(bucketDays);
            List<SessionRecord> inBucket = [.. _history.Records
                .Where(r => r.StartedAt >= bucketStart && r.StartedAt < bucketEnd)];

            double seconds = inBucket.Sum(r => (double)Math.Max(0, r.DurationSeconds));
            string label = bucketDays switch
            {
                1 => PersianFormat.Digits(bucketStart.ToString("ddd", CultureInfo.CurrentCulture)),
                <= 15 => PersianFormat.Digits(bucketStart.ToString("dd/MM", CultureInfo.InvariantCulture)),
                _ => PersianFormat.Digits(bucketStart.ToString("MM/yy", CultureInfo.InvariantCulture)),
            };

            buckets.Add((label, seconds, inBucket.Count));
        }

        // The metric decides what a bar means; the peak scales every bar of that metric.
        double MetricValue(double seconds, int sessions) => _chartMetric switch
        {
            1 => sessions,
            2 => seconds / bucketDays,
            _ => seconds,
        };

        List<double> values = [.. buckets.Select(b => MetricValue(b.Seconds, b.Sessions))];
        double peak = values.Count == 0 ? 0 : values.Max();
        _weeklyPeakSeconds = buckets.Count == 0 ? 0 : buckets.Max(b => b.Seconds);
        _chartPeakValue = peak;
        double scaleMax = Math.Max(1, peak);

        WeeklyBars.Clear();
        for (int index = 0; index < buckets.Count; index++)
        {
            (string label, double seconds, int sessions) = buckets[index];
            double value = values[index];
            bool empty = value <= 0;
            string valueText = empty ? "—" : FormatMetricValue(value);
            WeeklyBars.Add(new ChartBar(
                label,
                valueText,
                empty ? MinBarHeight : Math.Max(MinBarHeight, value / scaleMax * MaxBarHeight),
                BuildBarBrush(ChartRamp[index % ChartRamp.Length]),
                empty));
        }

        RecentSessionBars.Clear();
        List<SessionRecord> recent = [.. _history.Records.OrderByDescending(r => r.StartedAt).Take(8).Reverse()];
        double recentMax = Math.Max(1, recent.Count == 0 ? 1 : recent.Max(r => (double)Math.Max(0, r.DurationSeconds)));
        for (int index = 0; index < recent.Count; index++)
        {
            SessionRecord record = recent[index];
            bool completed = string.Equals(record.Outcome, "completed", StringComparison.Ordinal);
            RecentSessionBars.Add(new ChartBar(
                PersianFormat.Digits(record.StartedAt.ToString("dd", CultureInfo.InvariantCulture)),
                PersianFormat.Elapsed(TimeSpan.FromSeconds(Math.Max(0, record.DurationSeconds))),
                Math.Max(MinBarHeight, Math.Max(0, record.DurationSeconds) / recentMax * 210),
                BuildBarBrush(completed ? ChartRamp[index % ChartRamp.Length] : "#FB7185")));
        }

        BuildMonthComparison();
        BuildHeatmap();
        BuildSparkline();

        OnPropertyChanged(nameof(CompletionRateValue));
        OnPropertyChanged(nameof(CompletionRingDash));
        OnPropertyChanged(nameof(ChartPeakText));
    }

    /// <summary>Builds the 12-week × 7-day activity heatmap with quartile shading.</summary>
    private void BuildHeatmap()
    {
        const int Weeks = 12;
        HeatmapCells.Clear();

        // Anchor on the Monday of the current week so the grid always ends with today's week.
        int todayOffset = ((int)DateTime.Today.DayOfWeek + 6) % 7;
        DateTime gridStart = DateTime.Today.AddDays(-todayOffset - (Weeks - 1) * 7);

        Dictionary<DateTime, double> perDay = _history.Records
            .GroupBy(r => r.StartedAt.Date)
            .ToDictionary(g => g.Key, g => g.Sum(r => (double)Math.Max(0, r.DurationSeconds)));

        double peak = perDay.Count == 0 ? 0 : perDay.Values.Max();
        string[] ramp = ["#0E4F3C", "#12795A", "#16A34A", "#34D399"];

        for (int day = 0; day < 7; day++)
        {
            for (int week = 0; week < Weeks; week++)
            {
                DateTime date = gridStart.AddDays(week * 7 + day);
                perDay.TryGetValue(date, out double seconds);

                int intensity = 0;
                if (seconds > 0 && peak > 0)
                {
                    intensity = Math.Clamp((int)Math.Ceiling(seconds / peak * 4), 1, 4);
                }

                string tooltip = date > DateTime.Today
                    ? string.Empty
                    : date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "  ·  " +
                      PersianFormat.Elapsed(TimeSpan.FromSeconds(seconds));

                HeatmapCells.Add(new HeatCell(
                    tooltip,
                    intensity,
                    intensity == 0 ? Brushes.Transparent : Frozen(ramp[intensity - 1])));
            }
        }
    }

    /// <summary>Projects the weekly buckets into a polyline + filled area (fixed 480×110 space).</summary>
    private void BuildSparkline()
    {
        const double Width = 480;
        const double Height = 110;
        const double Floor = 104;

        SparklinePoints.Clear();
        SparklineArea.Clear();

        List<double> values = [.. WeeklyBars.Select(b => Math.Max(0, b.Height))];
        if (values.Count < 2)
        {
            return;
        }

        double max = Math.Max(1, values.Max());
        for (int index = 0; index < values.Count; index++)
        {
            double x = values.Count == 1 ? 0 : index / (double)(values.Count - 1) * Width;
            double y = Floor - (values[index] / max) * (Height - 12);
            SparklinePoints.Add(new Point(x, y));
        }

        SparklineArea.Add(new Point(0, Floor));
        foreach (Point point in SparklinePoints)
        {
            SparklineArea.Add(point);
        }

        SparklineArea.Add(new Point(Width, Floor));
    }

    /// <summary>Builds five week-buckets comparing the current month with the previous one.</summary>
    private void BuildMonthComparison()
    {
        const double MaxBarHeight = 96;

        MonthComparisonBars.Clear();
        DateTime today = DateTime.Today;
        DateTime thisMonthStart = new(today.Year, today.Month, 1);
        DateTime previousMonthStart = thisMonthStart.AddMonths(-1);

        List<(string Label, double Current, double Previous)> buckets = [];
        for (int week = 0; week < 5; week++)
        {
            DateTime currentFrom = thisMonthStart.AddDays(week * 7);
            DateTime currentTo = currentFrom.AddDays(7);
            DateTime previousFrom = previousMonthStart.AddDays(week * 7);
            DateTime previousTo = previousFrom.AddDays(7);

            double currentSeconds = _history.Records
                .Where(r => r.StartedAt >= currentFrom && r.StartedAt < currentTo)
                .Sum(r => Math.Max(0, r.DurationSeconds));
            double previousSeconds = _history.Records
                .Where(r => r.StartedAt >= previousFrom && r.StartedAt < previousTo)
                .Sum(r => Math.Max(0, r.DurationSeconds));

            if (currentFrom > today && previousFrom > today)
            {
                break;
            }

            buckets.Add((PersianFormat.Digits((week + 1).ToString(CultureInfo.InvariantCulture)), currentSeconds, previousSeconds));
        }

        double max = Math.Max(1, buckets.Count == 0 ? 1 : buckets.Max(b => Math.Max(b.Current, b.Previous)));
        foreach ((string label, double currentSeconds, double previousSeconds) in buckets)
        {
            MonthComparisonBars.Add(new ComparisonBar(
                label,
                Math.Max(3, currentSeconds / max * MaxBarHeight),
                Math.Max(3, previousSeconds / max * MaxBarHeight),
                currentSeconds <= 0 ? "—" : PersianFormat.Elapsed(TimeSpan.FromSeconds(currentSeconds)),
                previousSeconds <= 0 ? "—" : PersianFormat.Elapsed(TimeSpan.FromSeconds(previousSeconds)),
                BuildBarBrush("#34D399"),
                BuildBarBrush("#475569")));
        }
    }

    /// <summary>Peak value of the active range, shown as a caption next to the chart title.</summary>
    public string ChartPeakText => _chartPeakValue <= 0
        ? Loc["Chart.Empty"]
        : FormatMetricValue(_chartPeakValue);

    /// <summary>Renders one bar value in the unit of the active metric.</summary>
    private string FormatMetricValue(double value) => _chartMetric switch
    {
        1 => PersianFormat.Digits(((int)Math.Round(value)).ToString(CultureInfo.InvariantCulture)),
        2 => PersianFormat.Elapsed(TimeSpan.FromSeconds(value)),
        _ => PersianFormat.Elapsed(TimeSpan.FromSeconds(value)),
    };

    private void RefreshStatistics()
    {
        RefreshCharts();
        OnPropertyChanged(nameof(SessionsCountText));
        OnPropertyChanged(nameof(LongestSessionText));
        OnPropertyChanged(nameof(ShortestSessionText));
        OnPropertyChanged(nameof(CompletionRateText));
        OnPropertyChanged(nameof(RestoredCountText));
        OnPropertyChanged(nameof(NeverStartedCountText));
        OnPropertyChanged(nameof(TodayPlayText));
        OnPropertyChanged(nameof(WeekPlayText));
        OnPropertyChanged(nameof(ActiveDaysText));
        OnPropertyChanged(nameof(FirstUsedText));
        OnPropertyChanged(nameof(LaunchesText));
        OnPropertyChanged(nameof(TotalPlayText));
        OnPropertyChanged(nameof(LastPlayedText));
        OnPropertyChanged(nameof(AverageSessionText));
        OnPropertyChanged(nameof(DashboardMetaText));
    }

    /// <summary>Support report: app, OS, runtime, path, settings and counters — no personal data.</summary>
    private void CopyDiagnostics()
    {
        List<string> lines =
        [
            "GTA V Play App — diagnostics",
            $"Version: {VersionText}",
            $"OS: {Environment.OSVersion}",
            $"Runtime: {Environment.Version}",
            $"64-bit process: {Environment.Is64BitProcess}",
            $"Game path: {GamePath}",
            $"Path status: {PathStatusText}",
            $"Target date: {TargetDateText}",
            $"Auto time off: {AutoTimeText}",
            $"Launches: {_totalLaunches}",
            $"Total play: {TotalPlayText}",
            $"Last launch: {LastPlayedText}",
            $"Log entries: {Logs.Count}",
            $"Settings file: {SettingsService.SettingsFilePath}",
        ];

        CopyToClipboard(string.Join(Environment.NewLine, lines), "Log.DiagnosticsCopied");
    }

    /// <summary>Destructive: restores defaults, clears statistics, history and the log (confirmed first).</summary>
    private void FactoryReset()
    {
        System.Windows.MessageBoxResult answer = System.Windows.MessageBox.Show(
            Loc["Msg.FactoryResetConfirm"],
            App.MainWindowTitle,
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning);

        if (answer != System.Windows.MessageBoxResult.Yes)
        {
            return;
        }

        _settings.ResetToDefaults();
        _history.Clear();
        Logs.Clear();
        ReloadFromSettings();
        AddLog("Log.FactoryReset", SuccessBrush);
    }

    private void AddLog(string messageKey, Brush brush, params object[] messageArgs)
    {
        string levelKey = ReferenceEquals(brush, DangerBrush) ? "Level.Error"
            : ReferenceEquals(brush, WarningBrush) ? "Level.Warning"
            : ReferenceEquals(brush, SuccessBrush) ? "Level.Success"
            : "Level.Info";

        Logs.Add(new LogEntry(DateTime.Now, messageKey, messageArgs, brush, Loc) { LevelKey = levelKey });
        while (Logs.Count > MaxLogEntries)
        {
            Logs.RemoveAt(0);
        }
    }

    private static Brush Frozen(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }

    private static Brush Frozen(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }
}

// ═══════════════════════════════════════════════════════════════
// File        : MainWindow.xaml.cs (.cs)
// Description : Window code-behind — tray icon, minimize-to-tray, close confirm, title bar, hotkey, about.
// ───────────────────────────────────────────────────────────────
// Author      : DeZ4p
// Telegram    : https://t.me/DeZ4p
// GitHub      : https://github.com/DeZ4p
// Email       : babak.inj3ct0r@gmail.com
// ═══════════════════════════════════════════════════════════════
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using GtaVPlayApp.Core;
using GtaVPlayApp.ViewModels;
using Forms = System.Windows.Forms;

namespace GtaVPlayApp;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private Forms.NotifyIcon? _trayIcon;

    // v1.1.0: auto-hide when the game starts, auto-show after the date is restored.
    private bool _hiddenByAutoTray;

    /// <summary>How long the launcher stays on screen after the game window appears.</summary>
    private const double AutoTrayDelaySeconds = 3.5;

    private DispatcherTimer? _autoTrayTimer;

    // v1.1.0: global hotkey Ctrl+Alt+L (works even when the window is in the tray).
    private const int HotkeyId = 0xBEEF;
    private const uint ModControl = 0x0002;
    private const uint ModAlt = 0x0001;
    private const uint ModNoRepeat = 0x4000;
    private const uint KeyL = 0x4C;
    private const int WmHotkey = 0x0312;
    private HwndSource? _hotkeySource;
    private HwndSource? _windowSource;
    private bool _hotkeyRegistered;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
        Title = App.MainWindowTitle; // single source with the single-instance FindWindow check

        ApplySavedWindowBounds();

        // Keyboard navigation: Ctrl+1/2/3 switch sections (documented shortcuts, §18.2).
        InputBindings.Add(new KeyBinding(new RelayCommand(_ => ShowSection("dashboard")), Key.D1, ModifierKeys.Control));
        InputBindings.Add(new KeyBinding(new RelayCommand(_ => ShowSection("settings")), Key.D2, ModifierKeys.Control));
        InputBindings.Add(new KeyBinding(new RelayCommand(_ => ShowSection("tools")), Key.D3, ModifierKeys.Control));
        InputBindings.Add(new KeyBinding(new RelayCommand(_ => ShowSection("log")), Key.D4, ModifierKeys.Control));
        InputBindings.Add(new KeyBinding(new RelayCommand(_ => ShowSection("about")), Key.D5, ModifierKeys.Control));
        InputBindings.Add(new KeyBinding(new RelayCommand(_ => ShowSection("developer")), Key.D6, ModifierKeys.Control));
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    // ── Smooth wheel scrolling ─────────────────────────────────────────────────────────────
    // WPF's default wheel jumps three lines at a time, which reads as a lurch on tall pages.
    // We animate a short eased travel (~190 ms) toward the target offset instead.
    private const double ScrollTravelMs = 190;
    private const double ScrollNotchPixels = 96;

    private ScrollViewer? _activeScroller;
    private DispatcherTimer? _scrollTimer;
    private double _scrollFrom;
    private double _scrollTo;
    private DateTime _scrollStartedUtc;

    private void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        {
            return; // leave Ctrl+wheel gestures to the focused control
        }

        ScrollViewer? scroller = FindScrollableAncestor(e.OriginalSource as DependencyObject);
        if (scroller is null)
        {
            return;
        }

        e.Handled = true;

        double direction = e.Delta > 0 ? -1 : 1;
        double distance = Math.Abs(e.Delta) / 120.0 * ScrollNotchPixels;
        double target = Math.Clamp(scroller.VerticalOffset + direction * distance, 0, scroller.ScrollableHeight);

        if (Math.Abs(target - scroller.VerticalOffset) < 0.5)
        {
            return;
        }

        _activeScroller = scroller;
        _scrollFrom = scroller.VerticalOffset;
        _scrollTo = target;
        _scrollStartedUtc = DateTime.UtcNow;

        _scrollTimer ??= new DispatcherTimer(
            TimeSpan.FromMilliseconds(16), DispatcherPriority.Render, OnScrollTick, Dispatcher);
        _scrollTimer.Start();
    }

    private void OnScrollTick(object? sender, EventArgs e)
    {
        if (_activeScroller is null)
        {
            _scrollTimer?.Stop();
            return;
        }

        double progress = Math.Clamp((DateTime.UtcNow - _scrollStartedUtc).TotalMilliseconds / ScrollTravelMs, 0, 1);
        double eased = 1 - Math.Pow(1 - progress, 3); // ease-out cubic
        _activeScroller.ScrollToVerticalOffset(_scrollFrom + (_scrollTo - _scrollFrom) * eased);

        if (progress >= 1)
        {
            _scrollTimer?.Stop();
            _activeScroller = null;
        }
    }

    /// <summary>Walks up from the event source to the first scroll viewer that can actually move.</summary>
    private static ScrollViewer? FindScrollableAncestor(DependencyObject? node)
    {
        while (node is not null)
        {
            if (node is ScrollViewer candidate && candidate.ScrollableHeight > 0)
            {
                return candidate;
            }

            node = node is Visual || node is Visual3D
                ? VisualTreeHelper.GetParent(node)
                : LogicalTreeHelper.GetParent(node);
        }

        return null;
    }

    private void OnWindowLoaded(object sender, RoutedEventArgs e)
    {
        NativeMethods.TryEnableDarkTitleBar(new WindowInteropHelper(this).Handle);

        // Custom titlebar hook: keeps maximized windows inside the monitor work area.
        _windowSource = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
        _windowSource?.AddHook(WindowHook);

        InitializeTrayIcon();

        // v1.1.0 wiring: localized tray menu (rebuilt on language switch), game auto-tray, About.
        _viewModel.Loc.LanguageChanged += RebuildTrayMenu;
        _viewModel.Loc.LanguageChanged += ApplyUiFont;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        _viewModel.RequestHideForGame += OnRequestHideForGame;
        _viewModel.RequestShowAfterGame += OnRequestShowAfterGame;
        _viewModel.RequestShowAbout += OnRequestShowAbout;
        _viewModel.RequestExitApplication += OnRequestExitApplication;

        ApplyUiFont();
        Topmost = _viewModel.AlwaysOnTopEnabled;
        SetupHotkey();

        // Opt-in start-minimized, but never "hide" on startup: collapsing to the taskbar keeps a
        // real window button on screen, so the user can see the launcher is opening (a hidden
        // window looks like the app never started at all).
        if (SettingsService.Load().StartMinimized)
        {
            WindowState = WindowState.Minimized;
        }
    }

    private void OnWindowClosing(object? sender, CancelEventArgs e)
    {
        // An active game session must never be terminated by a stray window close:
        // the watcher keeps running in-process and the close is turned into a hide-to-tray.
        if (_viewModel.IsSessionActive)
        {
            e.Cancel = true;
            HideToTray();
            return;
        }

        try
        {
            _viewModel.PrepareShutdown();
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"[GtaVPlayApp] Shutdown cleanup failed: {ex}");
        }
    }

    private void OnWindowClosed(object? sender, EventArgs e)
    {
        _viewModel.Loc.LanguageChanged -= RebuildTrayMenu;
        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        _viewModel.RequestHideForGame -= OnRequestHideForGame;
        _viewModel.RequestShowAfterGame -= OnRequestShowAfterGame;
        _viewModel.RequestShowAbout -= OnRequestShowAbout;
        _viewModel.RequestExitApplication -= OnRequestExitApplication;

        TeardownHotkey();
        TeardownWindowHook();
        SaveWindowBounds();

        if (_trayIcon is not null)
        {
            // Dispose order matters: hide the shell icon first, then the NotifyIcon,
            // then our private clone — only after that may the shared provider icon go.
            System.Drawing.Icon? ownedClone = _trayIcon.Icon;
            _trayIcon.Visible = false;
            _trayIcon.ContextMenuStrip?.Dispose();
            _trayIcon.Dispose();
            _trayIcon = null;
            ownedClone?.Dispose();
        }

        _viewModel.ReleaseIconResources();
    }

    // ═══════════ Tray ═══════════

    private void InitializeTrayIcon()
    {
        var icon = _viewModel.TrayIcon;
        if (icon is null)
        {
            _trayIcon = null;
            return;
        }

        // The provider may dispose/recreate its cached Icon on path change or Release();
        // the tray must own a private clone so it can never touch a disposed instance.
        _trayIcon = new Forms.NotifyIcon
        {
            Icon = (System.Drawing.Icon)icon.Clone(),
            Text = App.MainWindowTitle,
            Visible = true,
            ContextMenuStrip = CreateTrayMenu(),
        };

        _trayIcon.MouseDoubleClick += (_, _) => ShowFromTray();
    }

    private void RebuildTrayMenu()
    {
        if (_trayIcon is null)
        {
            return;
        }

        Forms.ContextMenuStrip? old = _trayIcon.ContextMenuStrip;
        _trayIcon.ContextMenuStrip = CreateTrayMenu();
        old?.Dispose();
    }

    private Forms.ContextMenuStrip CreateTrayMenu()
    {
        var menu = new Forms.ContextMenuStrip { Font = new System.Drawing.Font("Segoe UI", 9f) };

        // Non-interactive header so the menu reads like a standard Windows app menu.
        menu.Items.Add(new Forms.ToolStripMenuItem(_viewModel.VersionText) { Enabled = false });
        menu.Items.Add(new Forms.ToolStripSeparator());

        var showItem = new Forms.ToolStripMenuItem(_viewModel.Loc["Tray.Show"]);
        showItem.Font = new System.Drawing.Font(showItem.Font, System.Drawing.FontStyle.Bold);
        showItem.Click += (_, _) => ShowFromTray();
        menu.Items.Add(showItem);

        var restoreItem = new Forms.ToolStripMenuItem(_viewModel.Loc["Tray.Restore"]);
        restoreItem.Click += (_, _) => _viewModel.RestoreDateFromTray();
        menu.Items.Add(restoreItem);

        menu.Items.Add(new Forms.ToolStripSeparator());

        var exitItem = new Forms.ToolStripMenuItem(_viewModel.Loc["Tray.Exit"]);
        exitItem.Click += (_, _) => ExitApplication();
        menu.Items.Add(exitItem);

        return menu;
    }

    private void HideToTray()
    {
        if (_trayIcon is null)
        {
            // Without a tray icon we can't reliably come back — keep the window visible.
            return;
        }

        Hide();
        _trayIcon.ShowBalloonTip(
            3000,
            App.MainWindowTitle,
            _viewModel.Loc["Tray.BalloonSession"],
            System.Windows.Forms.ToolTipIcon.Info);
    }

    private void ShowFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    private void ExitApplication()
    {
        // ShutdownMode=OnMainWindowClose: hiding the window would keep the app alive, so close it.
        try
        {
            _viewModel.PrepareShutdownForExit();
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"[GtaVPlayApp] Tray-exit cleanup failed: {ex}");
        }

        if (_trayIcon is not null)
        {
            _trayIcon.Visible = false;
        }

        Close();
    }

    // ═══════════ v1.1.0: auto-hide / auto-show ═══════════

    private void OnRequestHideForGame()
    {
        if (!IsVisible || WindowState == WindowState.Minimized)
        {
            return;
        }

        // The game process is up, but hiding instantly looks like a crash: hold the window for a
        // moment (status already reads "running") so the transition is legible, then hide.
        _autoTrayTimer ??= new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(AutoTrayDelaySeconds),
        };

        _autoTrayTimer.Tick -= OnAutoTrayDelayElapsed;
        _autoTrayTimer.Tick += OnAutoTrayDelayElapsed;
        _autoTrayTimer.Start();
    }

    private void OnAutoTrayDelayElapsed(object? sender, EventArgs e)
    {
        _autoTrayTimer?.Stop();
        if (_autoTrayTimer is not null)
        {
            _autoTrayTimer.Tick -= OnAutoTrayDelayElapsed;
        }

        if (!IsVisible || WindowState == WindowState.Minimized)
        {
            return;
        }

        HideToTray();
        _hiddenByAutoTray = true;
    }

    private void OnRequestShowAfterGame()
    {
        if (_hiddenByAutoTray)
        {
            _hiddenByAutoTray = false;
            ShowFromTray();
        }
    }

    /// <summary>“Close after restoring the clock” — quit cleanly once the session is restored.</summary>
    private void OnRequestExitApplication() => ExitApplication();

    private void OnRequestShowAbout()
    {
        // Inline section in the same shell (§24.1 — no separate window, one mental model).
        ShowFromTray();
        ShowSection("about");
        Activate();
    }

    // ── Section navigation (icon rail: dashboard / settings / log & history) ──
    private void NavDash_Click(object sender, RoutedEventArgs e) => ShowSection("dashboard");

    private void NavSet_Click(object sender, RoutedEventArgs e) => ShowSection("settings");

    /// <summary>
    /// Persian UI renders with Estedad (Iran's premium UI face) and English with Inter —
    /// a deliberate choice per language instead of relying on glyph fallback chains.
    /// </summary>
    private void ApplyUiFont()
    {
        string resourceKey = _viewModel.Loc.IsRtl ? "VazirFont" : "LatinFont";
        if (TryFindResource(resourceKey) is FontFamily family)
        {
            FontFamily = family;
        }
    }

    private void NavTools_Click(object sender, RoutedEventArgs e) => ShowSection("tools");

    private void NavAbout_Click(object sender, RoutedEventArgs e) => ShowSection("about");

    private void NavLog_Click(object sender, RoutedEventArgs e) => ShowSection("log");

    private void NavDev_Click(object sender, RoutedEventArgs e) => ShowSection("developer");

    /// <summary>Switches the visible body section and moves the rail's active marker.</summary>
    private void ShowSection(string section)
    {
        SectionDashboard.Visibility = section == "dashboard" ? Visibility.Visible : Visibility.Collapsed;
        SectionSettings.Visibility = section == "settings" ? Visibility.Visible : Visibility.Collapsed;
        SectionTools.Visibility = section == "tools" ? Visibility.Visible : Visibility.Collapsed;
        SectionAbout.Visibility = section == "about" ? Visibility.Visible : Visibility.Collapsed;
        SectionLogHistory.Visibility = section == "log" ? Visibility.Visible : Visibility.Collapsed;

        navAbout.Style = (Style)FindResource(section == "about" ? "NavItemActiveRose" : "NavItem");
        navDash.Style = (Style)FindResource(section == "dashboard" ? "NavItemActiveGold" : "NavItem");
        navSet.Style = (Style)FindResource(section == "settings" ? "NavItemActiveSky" : "NavItem");
        navTools.Style = (Style)FindResource(section == "tools" ? "NavItemActiveViolet" : "NavItem");
        navLog.Style = (Style)FindResource(section == "log" ? "NavItemActiveEmerald" : "NavItem");
        navDev.Style = (Style)FindResource(section == "developer" ? "NavItemActiveSky" : "NavItem");

        if (SectionDeveloper is not null)
        {
            SectionDeveloper.Visibility = section == "developer" ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    // ── Custom caption buttons (WindowChrome, system-matched §24.8) ──
    private void CaptionMin_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void CaptionMax_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void CaptionClose_Click(object sender, RoutedEventArgs e) => Close();

    /// <summary>Swaps the maximize/restore glyph to match the live window state.</summary>
    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        if (captionMaxGlyph is not null)
        {
            captionMaxGlyph.Text = WindowState == WindowState.Maximized ? "\uE923" : "\uE922";
        }
    }

    // ── Window bounds persistence (§18.2) ──
    private void ApplySavedWindowBounds()
    {
        SettingsService settings = SettingsService.Load();
        if (settings.WindowWidth < 640 || settings.WindowHeight < 480)
        {
            return; // never saved — keep CenterScreen defaults from XAML
        }

        // Only trust bounds that still land on a connected screen (never open off-screen).
        bool onScreen =
            settings.WindowLeft > SystemParameters.VirtualScreenLeft - 300 &&
            settings.WindowLeft < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 100 &&
            settings.WindowTop > SystemParameters.VirtualScreenTop - 200 &&
            settings.WindowTop < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 100;

        if (onScreen)
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = settings.WindowLeft;
            Top = settings.WindowTop;
        }

        Width = Math.Max(settings.WindowWidth, MinWidth);
        Height = Math.Max(settings.WindowHeight, MinHeight);

        if (settings.WindowMaximized)
        {
            WindowState = WindowState.Maximized;
        }
    }

    private void SaveWindowBounds()
    {
        try
        {
            Rect bounds = WindowState == WindowState.Maximized && RestoreBounds.Width > 0
                ? RestoreBounds
                : new Rect(Left, Top, Width, Height);

            SettingsService.Load().UpdateWindowBounds(
                bounds.X, bounds.Y, bounds.Width, bounds.Height,
                WindowState == WindowState.Maximized);
        }
        catch (Exception ex)
        {
            // A failed settings write must never block window teardown.
            Trace.WriteLine($"[GtaVPlayApp] Window bounds save failed: {ex.Message}");
        }
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        // Global hotkey follows the settings checkbox live.
        if (e.PropertyName == nameof(MainViewModel.HotkeyEnabled))
        {
            if (_viewModel.HotkeyEnabled)
            {
                SetupHotkey();
            }
            else
            {
                TeardownHotkey();
            }
        }
        else if (e.PropertyName == nameof(MainViewModel.AlwaysOnTopEnabled))
        {
            Topmost = _viewModel.AlwaysOnTopEnabled;
        }
        else if (e.PropertyName == nameof(MainViewModel.SessionElapsedText))
        {
            // Live session clock in the title bar — glanceable without switching windows.
            Title = _viewModel.IsSessionActive
                ? $"{App.MainWindowTitle} — {_viewModel.SessionElapsedText}"
                : App.MainWindowTitle;
        }
        else if (e.PropertyName == nameof(MainViewModel.TrayIcon))
        {
            // The game path changed → refresh the tray's own icon clone (old clone disposed here).
            var newIcon = _viewModel.TrayIcon;
            if (_trayIcon is not null && newIcon is not null)
            {
                var previous = _trayIcon.Icon;
                _trayIcon.Icon = (System.Drawing.Icon)newIcon.Clone();
                previous?.Dispose();
            }
        }
    }

    // ═══════════ v1.1.0: global hotkey Ctrl+Alt+L ═══════════

    private void SetupHotkey()
    {
        if (_hotkeyRegistered || !_viewModel.HotkeyEnabled)
        {
            return;
        }

        IntPtr handle = new WindowInteropHelper(this).Handle;
        _hotkeySource = HwndSource.FromHwnd(handle);
        _hotkeySource?.AddHook(HotkeyHook);

        bool ok = RegisterHotKey(handle, HotkeyId, ModControl | ModAlt | ModNoRepeat, KeyL);
        _hotkeyRegistered = ok;
        if (!ok)
        {
            // Another app owns the combo — the feature simply stays inert, never crashes.
            int error = Marshal.GetLastWin32Error();
            Trace.WriteLine($"[GtaVPlayApp] RegisterHotKey failed (Win32 {error}).");
        }
    }

    private void TeardownHotkey()
    {
        if (!_hotkeyRegistered && _hotkeySource is null)
        {
            return;
        }

        IntPtr handle = new WindowInteropHelper(this).Handle;
        if (_hotkeyRegistered && handle != IntPtr.Zero)
        {
            UnregisterHotKey(handle, HotkeyId);
            _hotkeyRegistered = false;
        }

        _hotkeySource?.RemoveHook(HotkeyHook);
        _hotkeySource = null;
    }

    private IntPtr HotkeyHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam.ToInt32() == HotkeyId)
        {
            handled = true;
            if (_viewModel.LaunchGameCommand.CanExecute(null))
            {
                _viewModel.LaunchGameCommand.Execute(null);
            }
        }

        return IntPtr.Zero;
    }

    // ═══════════ Custom titlebar: work-area limits for maximized windows ═══════════

    private const int WmGetMinMaxInfo = 0x0024;

    [StructLayout(LayoutKind.Sequential)]
    private struct PointL
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MinMaxInfoData
    {
        public PointL PtReserved;
        public PointL PtMaxSize;
        public PointL PtMaxPosition;
        public PointL PtMinTrackSize;
        public PointL PtMaxTrackSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MonitorInfoData
    {
        public int CbSize;
        public NativeRect RcMonitor;
        public NativeRect RcWork;
        public int DwFlags;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MonitorInfoData lpmi);

    private void TeardownWindowHook()
    {
        _windowSource?.RemoveHook(WindowHook);
        _windowSource?.Dispose();
        _windowSource = null;
    }

    private IntPtr WindowHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmGetMinMaxInfo)
        {
            // Keep a maximized chromeless window inside the monitor's work area (never over the taskbar).
            const uint MonitorDefaultToNearest = 2;
            IntPtr monitor = MonitorFromWindow(hwnd, MonitorDefaultToNearest);
            if (monitor != IntPtr.Zero)
            {
                MonitorInfoData info = new() { CbSize = Marshal.SizeOf<MonitorInfoData>() };
                if (GetMonitorInfo(monitor, ref info))
                {
                    MinMaxInfoData mmi = Marshal.PtrToStructure<MinMaxInfoData>(lParam);
                    mmi.PtMaxPosition.X = info.RcWork.Left - info.RcMonitor.Left;
                    mmi.PtMaxPosition.Y = info.RcWork.Top - info.RcMonitor.Top;
                    mmi.PtMaxSize.X = info.RcWork.Right - info.RcWork.Left;
                    mmi.PtMaxSize.Y = info.RcWork.Bottom - info.RcWork.Top;
                    Marshal.StructureToPtr(mmi, lParam, true);
                }
            }
        }

        return IntPtr.Zero;
    }
}

// ═══════════════════════════════════════════════════════════════
// File        : App.xaml.cs (.cs)
// Description : Application bootstrap — single instance, composition root, global error handling.
// ───────────────────────────────────────────────────────────────
// Author      : DeZ4p
// Telegram    : https://t.me/DeZ4p
// GitHub      : https://github.com/DeZ4p
// Email       : babak.inj3ct0r@gmail.com
// ═══════════════════════════════════════════════════════════════
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using GtaVPlayApp.Core;
using GtaVPlayApp.ViewModels;

namespace GtaVPlayApp;

public partial class App : Application
{
    /// <summary>Must match the Title of MainWindow exactly (used by FindWindow).</summary>
    internal const string MainWindowTitle = "GTA V Play App";

    private Mutex? _instanceMutex;
    private bool _ownsInstanceMutex;
    private LocalizationService? _localization;

    /// <summary>Guards against stacked error dialogs when several exceptions arrive at once.</summary>
    private bool _errorDialogShown;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Single-instance guard: a second launch activates the running window instead.
        _instanceMutex = new Mutex(true, @"Local\GtaVPlayApp.SingleInstance", out bool isFirstInstance);
        _ownsInstanceMutex = isFirstInstance;
        if (!isFirstInstance)
        {
            IntPtr existing = NativeMethods.FindWindowByTitle(MainWindowTitle);
            if (existing != IntPtr.Zero)
            {
                NativeMethods.ActivateWindow(existing);
            }
            Shutdown();
            return;
        }

        DispatcherUnhandledException += OnDispatcherUnhandledException;

        // Anything that kills the process before a window exists (missing runtime file, broken
        // font resource, bad theme dictionary) leaves no trace otherwise — record it to disk.
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            WriteStartupError("AppDomain", args.ExceptionObject as Exception);

        // Composition root: manual container for this single-window application.
        SettingsService settings = SettingsService.Load();

        // Theme first: the swatch dictionary must exist before any DynamicResource is resolved.
        ThemeService.Apply(settings.Theme);
        LocalizationService localization = new(settings.Language);
        _localization = localization;
        RestoreStateStore stateStore = new();
        SystemTimeService timeService = new();
        GameIconProvider iconProvider = new();
        SessionHistoryService history = new();

        MainViewModel viewModel;
        try
        {
            viewModel = new MainViewModel(settings, stateStore, timeService, iconProvider, history, localization);
            MainWindow window = new(viewModel);
            MainWindow = window;
            window.Show();
        }
        catch (Exception ex)
        {
            // Fail closed: never linger invisibly while holding the single-instance mutex —
            // an invisible holder makes every later launch exit silently (§5.10).
            Trace.WriteLine($"[GtaVPlayApp] Startup failed: {ex}");
            MessageBox.Show(
                string.Format(_localization["Msg.UnexpectedError"], Describe(ex)),
                MainWindowTitle,
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        // Startup health check: restores a leftover date change or resumes watching a live session.
        _ = viewModel.InitializeAsync();
    }

    /// <summary>
    /// Appends a fatal startup exception to %LOCALAPPDATA%\GtaVPlayApp\startup-error.log so a
    /// silent "the exe does nothing" report can be diagnosed without a debugger.
    /// </summary>
    private static void WriteStartupError(string source, Exception? exception)
    {
        try
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GtaVPlayApp");
            Directory.CreateDirectory(folder);
            File.AppendAllText(
                Path.Combine(folder, "startup-error.log"),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {source}: {exception}{Environment.NewLine}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Trace.WriteLine($"[GtaVPlayApp] Could not write the startup error log: {ex.Message}");
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        DispatcherUnhandledException -= OnDispatcherUnhandledException;
        if (_instanceMutex is not null)
        {
            if (_ownsInstanceMutex)
            {
                _instanceMutex.ReleaseMutex();
            }
            _instanceMutex.Dispose();
        }
        base.OnExit(e);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Trace.WriteLine($"[GtaVPlayApp] Unhandled UI exception: {e.Exception}");

        // One dialog per run: a single bad binding must not stack modal boxes forever.
        if (!_errorDialogShown)
        {
            _errorDialogShown = true;

            // Localized, actionable microcopy (what happened + what to do next), per §24.5.
            // The inner exception carries the real cause (e.g. "Cannot find resource named 'X'").
            string message = _localization is null
                ? "An unexpected error occurred:\n" + Describe(e.Exception) +
                  "\n\nIf the game date was already changed, reopen the app to restore the clock."
                : string.Format(_localization["Msg.UnexpectedError"], Describe(e.Exception));

            MessageBox.Show(
                message,
                MainWindowTitle,
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }

        e.Handled = true;

        // If no window is up, the app would idle invisibly while holding the
        // single-instance mutex — exit instead of blocking every future launch.
        if (MainWindow is null || !MainWindow.IsLoaded)
        {
            Shutdown(1);
        }
    }

    /// <summary>Flattens the exception chain so dialogs show the real root cause.</summary>
    private static string Describe(Exception ex)
    {
        string result = ex.Message;
        for (Exception? inner = ex.InnerException; inner is not null; inner = inner.InnerException)
        {
            result += "\n→ " + inner.Message;
        }

        return result;
    }
}

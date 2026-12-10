// ═══════════════════════════════════════════════════════════════
// File        : NativeMethods.cs (.cs)
// Description : Win32 interop — SetLocalTime, window activation, and dark title bar helpers.
// ───────────────────────────────────────────────────────────────
// Author      : DeZ4p
// Telegram    : https://t.me/DeZ4p
// GitHub      : https://github.com/DeZ4p
// Email       : babak.inj3ct0r@gmail.com
// ═══════════════════════════════════════════════════════════════
using System.Runtime.InteropServices;

namespace GtaVPlayApp.Core;

internal static class NativeMethods
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct SystemTime
    {
        public ushort Year;
        public ushort Month;
        public ushort DayOfWeek;
        public ushort Day;
        public ushort Hour;
        public ushort Minute;
        public ushort Second;
        public ushort Milliseconds;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool SetLocalTime(ref SystemTime time);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    internal static extern IntPtr FindWindow(string? lpClassName, string lpWindowName);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("dwmapi.dll", PreserveSig = true)]
    internal static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int attributeValue, int attributeSize);

    private const int SwRestore = 9;

    /// <summary>Finds a top-level window by its exact title.</summary>
    internal static IntPtr FindWindowByTitle(string title) => FindWindow(null, title);

    /// <summary>Restores and foregrounds a window belonging to the running instance.</summary>
    internal static void ActivateWindow(IntPtr hwnd)
    {
        _ = ShowWindow(hwnd, SwRestore);
        _ = SetForegroundWindow(hwnd);
    }

    /// <summary>Enables the dark title bar on Windows 10 2004+ / Windows 11 (best effort).</summary>
    internal static void TryEnableDarkTitleBar(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        const int dwmwaUseImmersiveDarkMode = 20;
        const int dwmwaUseImmersiveDarkModeOlder = 19;
        int on = 1;
        int result = DwmSetWindowAttribute(hwnd, dwmwaUseImmersiveDarkMode, ref on, sizeof(int));
        if (result != 0)
        {
            _ = DwmSetWindowAttribute(hwnd, dwmwaUseImmersiveDarkModeOlder, ref on, sizeof(int));
        }
    }
}

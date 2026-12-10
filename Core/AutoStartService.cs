// ═══════════════════════════════════════════════════════════════
// File        : AutoStartService.cs (.cs)
// Description : Toggles "start with Windows" via the per-user HKCU Run registry key.
// ───────────────────────────────────────────────────────────────
// Author      : DeZ4p
// Telegram    : https://t.me/DeZ4p
// GitHub      : https://github.com/DeZ4p
// Email       : babak.inj3ct0r@gmail.com
// ═══════════════════════════════════════════════════════════════
using System.Diagnostics;
using Microsoft.Win32;

namespace GtaVPlayApp.Core;

/// <summary>
/// Per-user auto start (HKCU\...\Run) — no administrator rights required.
/// </summary>
public static class AutoStartService
{
    private const string RunKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "GtaVPlayApp";

    public static bool IsEnabled()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
            return key?.GetValue(ValueName) is string;
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"[GtaVPlayApp] AutoStart read failed: {ex.Message}");
            return false;
        }
    }

    public static void SetEnabled(bool enabled)
    {
        try
        {
            using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath)
                ?? throw new InvalidOperationException("Cannot open the HKCU Run key.");

            if (enabled)
            {
                string? exePath = Environment.ProcessPath;
                if (string.IsNullOrEmpty(exePath))
                {
                    throw new InvalidOperationException("Cannot resolve the current executable path.");
                }

                key.SetValue(ValueName, "\"" + exePath + "\"");
            }
            else
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
            }
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"[GtaVPlayApp] AutoStart write failed: {ex.Message}");
            throw;
        }
    }
}

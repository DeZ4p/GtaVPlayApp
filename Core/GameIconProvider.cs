// ═══════════════════════════════════════════════════════════════
// File        : GameIconProvider.cs (.cs)
// Description : Extracts the game executable's own icon for the window and tray (with caching and fallback).
// ───────────────────────────────────────────────────────────────
// Author      : DeZ4p
// Telegram    : https://t.me/DeZ4p
// GitHub      : https://github.com/DeZ4p
// Email       : babak.inj3ct0r@gmail.com
// ═══════════════════════════════════════════════════════════════
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace GtaVPlayApp.Core;

/// <summary>
/// The launcher shows the game's own icon (PlayGTAV.exe) in the title bar, header, and tray.
/// Extraction is cached per path; when the game file is unavailable the launcher's own
/// executable icon is used as a fallback so the tray always has an icon.
/// Consumers that hand the icon to WinForms (NotifyIcon) MUST clone it: this provider
/// disposes its cached instance on path change / Release(), and a disposed Icon held by
/// the tray throws ObjectDisposedException ("Object name: 'Icon'").
/// </summary>
public sealed class GameIconProvider
{
    private readonly object _gate = new();
    private string? _cachedPath;
    private System.Drawing.Icon? _icon;
    private ImageSource? _imageSource;

    /// <summary>Win32 icon handle source for WinForms NotifyIcon; null when extraction fails.</summary>
    public System.Drawing.Icon? GetIcon(string path) => Get(path).Icon;

    /// <summary>Freezable WPF image source for the window/header; null when extraction fails.</summary>
    public ImageSource? GetImageSource(string path) => Get(path).ImageSource;

    /// <summary>
    /// Disposes the cached icon. Call only when no other component can still reference it
    /// (the window clones the icon for its tray, so tray lifetime is independent).
    /// </summary>
    public void Release()
    {
        lock (_gate)
        {
            _icon?.Dispose();
            _icon = null;
            _imageSource = null;
            _cachedPath = null;
        }
    }

    private (System.Drawing.Icon? Icon, ImageSource? ImageSource) Get(string path)
    {
        lock (_gate)
        {
            string normalized = path?.Trim() ?? string.Empty;
            if (string.Equals(_cachedPath, normalized, StringComparison.OrdinalIgnoreCase))
            {
                return (_icon, _imageSource);
            }

            ReleaseCore();

            try
            {
                if (normalized.Length > 0 && File.Exists(normalized))
                {
                    _icon = System.Drawing.Icon.ExtractAssociatedIcon(normalized);
                }

                // Fallback: the launcher's own executable icon — guarantees a tray icon
                // even when the game path is missing or invalid at startup.
                if (_icon is null)
                {
                    string? selfPath = Environment.ProcessPath;
                    if (!string.IsNullOrEmpty(selfPath) && File.Exists(selfPath))
                    {
                        _icon = System.Drawing.Icon.ExtractAssociatedIcon(selfPath);
                    }
                }

                if (_icon is not null)
                {
                    BitmapSource bitmap = Imaging.CreateBitmapSourceFromHIcon(
                        _icon.Handle,
                        Int32Rect.Empty,
                        BitmapSizeOptions.FromEmptyOptions());
                    bitmap.Freeze();
                    _imageSource = bitmap;
                }
            }
            catch (Exception ex) when (
                ex is ArgumentException or IOException or Win32Exception or NotSupportedException
                    or System.Security.SecurityException
                    or OutOfMemoryException) // documented as "invalid image" by ExtractAssociatedIcon
            {
                Trace.WriteLine($"[GtaVPlayApp] Icon extraction failed for '{normalized}': {ex.Message}");
                _icon?.Dispose();
                _icon = null;
                _imageSource = null;
            }

            _cachedPath = normalized;
            return (_icon, _imageSource);
        }
    }

    private void ReleaseCore()
    {
        _icon?.Dispose();
        _icon = null;
        _imageSource = null;
        _cachedPath = null;
    }
}

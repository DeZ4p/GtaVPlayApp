// ═══════════════════════════════════════════════════════════════
// File        : ThemeService.cs (.cs)
// Description : Hot-swaps the colour swatch dictionary (dark ↔ light) at runtime and remembers the choice.
// ───────────────────────────────────────────────────────────────
// Author      : DeZ4p
// Telegram    : https://t.me/DeZ4p
// GitHub      : https://github.com/DeZ4p
// Email       : babak.inj3ct0r@gmail.com
// ═══════════════════════════════════════════════════════════════
using System.Diagnostics;
using System.Windows;

namespace GtaVPlayApp.Core;

/// <summary>
/// Owns the single theme slot in <see cref="Application.Resources"/>.
/// Every colour in the UI is referenced with DynamicResource, so replacing the dictionary
/// repaints the whole window instantly — no restart, no flicker.
/// </summary>
public static class ThemeService
{
    public const string Dark = "dark";
    public const string Light = "light";

    private static readonly Dictionary<string, string> Sources = new(StringComparer.OrdinalIgnoreCase)
    {
        [Dark] = "Themes/DarkTheme.xaml",
        [Light] = "Themes/LightTheme.xaml",
    };

    /// <summary>Normalises any persisted value to a known theme name.</summary>
    public static string Normalize(string? theme) =>
        string.Equals(theme, Light, StringComparison.OrdinalIgnoreCase) ? Light : Dark;

    /// <summary>
    /// Replaces theme slot #0 with the requested swatch set.
    /// A failure keeps the previous theme and is traced — the UI never goes blank.
    /// </summary>
    public static void Apply(string? theme)
    {
        Application? app = Application.Current;
        if (app is null)
        {
            return;
        }

        string normalized = Normalize(theme);
        try
        {
            var dictionary = new ResourceDictionary
            {
                Source = new Uri(Sources[normalized], UriKind.Relative),
            };

            if (app.Resources.MergedDictionaries.Count == 0)
            {
                app.Resources.MergedDictionaries.Add(dictionary);
                return;
            }

            app.Resources.MergedDictionaries[0] = dictionary;
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"[GtaVPlayApp] Theme '{normalized}' could not be applied: {ex}");
        }
    }
}

// ═══════════════════════════════════════════════════════════════
// File        : PersianFormat.cs (.cs)
// Description : Gregorian date/time formatting with optional Persian digits driven by the active language.
// ───────────────────────────────────────────────────────────────
// Author      : DeZ4p
// Telegram    : https://t.me/DeZ4p
// GitHub      : https://github.com/DeZ4p
// Email       : babak.inj3ct0r@gmail.com
// ═══════════════════════════════════════════════════════════════
using System.Globalization;

namespace GtaVPlayApp.Core;

/// <summary>
/// Formats Gregorian dates (the launcher works with the same 10-18-2017 date as the original .bat).
/// Persian digits are applied only while the active UI language is Persian.
/// </summary>
public static class PersianFormat
{
    private static readonly char[] PersianDigits = ['۰', '۱', '۲', '۳', '۴', '۵', '۶', '۷', '۸', '۹'];

    /// <summary>Toggled by <see cref="LocalizationService"/>; true = Persian digits, false = ASCII.</summary>
    public static bool UsePersianDigits { get; set; } = true;

    /// <summary>Replaces ASCII digits 0-9 with Persian digits when Persian digits are active.</summary>
    public static string Digits(string value)
    {
        if (!UsePersianDigits)
        {
            return value;
        }

        char[] chars = value.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
        {
            if (chars[i] is >= '0' and <= '9')
            {
                chars[i] = PersianDigits[chars[i] - '0'];
            }
        }

        return new string(chars);
    }

    public static string Date(DateTime value) =>
        Digits(value.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture));

    public static string Time(DateTime value) =>
        Digits(value.ToString("HH:mm:ss", CultureInfo.InvariantCulture));

    public static string DateTimeText(DateTime value) => Date(value) + " — " + Time(value);

    public static string Elapsed(TimeSpan value)
    {
        string pattern = value.TotalHours >= 1 ? @"hh\:mm\:ss" : @"mm\:ss";
        return Digits(value.ToString(pattern, CultureInfo.InvariantCulture));
    }
}

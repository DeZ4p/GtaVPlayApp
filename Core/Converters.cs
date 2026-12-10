// ═══════════════════════════════════════════════════════════════
// File        : Converters.cs (.cs)
// Description : Small WPF value converters — boolean to FlowDirection for RTL/LTR switching.
// ───────────────────────────────────────────────────────────────
// Author      : DeZ4p
// Telegram    : https://t.me/DeZ4p
// GitHub      : https://github.com/DeZ4p
// Email       : babak.inj3ct0r@gmail.com
// ═══════════════════════════════════════════════════════════════
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace GtaVPlayApp.Core;

/// <summary>true → RightToLeft (Persian), false → LeftToRight (English).</summary>
public sealed class BoolToFlowDirectionConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is FlowDirection flow && flow == FlowDirection.RightToLeft;
}

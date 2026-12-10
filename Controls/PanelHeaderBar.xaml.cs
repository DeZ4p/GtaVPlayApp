// ═══════════════════════════════════════════════════════════════
// File        : PanelHeaderBar.xaml.cs (.cs)
// Description : Code-behind for the unified card header — five dependency properties, no logic.
// ───────────────────────────────────────────────────────────────
// Author      : DeZ4p
// Telegram    : https://t.me/DeZ4p
// GitHub      : https://github.com/DeZ4p
// Email       : babak.inj3ct0r@gmail.com
// ═══════════════════════════════════════════════════════════════
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace GtaVPlayApp.Controls;

/// <summary>
/// One header structure for every card: an icon in a tinted squircle, a gradient title,
/// a muted subtitle and a right-aligned slot for actions.
/// </summary>
public partial class PanelHeaderBar : UserControl
{
    public static readonly DependencyProperty IconGlyphProperty =
        DependencyProperty.Register(nameof(IconGlyph), typeof(string), typeof(PanelHeaderBar),
            new PropertyMetadata("\uE8A5"));

    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(PanelHeaderBar),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty SubtitleProperty =
        DependencyProperty.Register(nameof(Subtitle), typeof(string), typeof(PanelHeaderBar),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty AccentProperty =
        DependencyProperty.Register(nameof(Accent), typeof(Brush), typeof(PanelHeaderBar),
            new PropertyMetadata(Brushes.Gray));

    public static readonly DependencyProperty TitleGradientProperty =
        DependencyProperty.Register(nameof(TitleGradient), typeof(Brush), typeof(PanelHeaderBar),
            new PropertyMetadata(null));

    public static readonly DependencyProperty ActionsProperty =
        DependencyProperty.Register(nameof(Actions), typeof(object), typeof(PanelHeaderBar),
            new PropertyMetadata(null));

    public PanelHeaderBar()
    {
        InitializeComponent();
    }

    /// <summary>Segoe MDL2 Assets glyph shown in the squircle.</summary>
    public string IconGlyph
    {
        get => (string)GetValue(IconGlyphProperty);
        set => SetValue(IconGlyphProperty, value);
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Subtitle
    {
        get => (string)GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }

    /// <summary>Section hue — drives the wash, the hairline and the icon.</summary>
    public Brush Accent
    {
        get => (Brush)GetValue(AccentProperty);
        set => SetValue(AccentProperty, value);
    }

    /// <summary>Gradient used for the title text (falls back to the accent when unset).</summary>
    public Brush TitleGradient
    {
        get => (Brush)GetValue(TitleGradientProperty);
        set => SetValue(TitleGradientProperty, value);
    }

    /// <summary>Optional action row pinned to the trailing edge.</summary>
    public object Actions
    {
        get => GetValue(ActionsProperty);
        set => SetValue(ActionsProperty, value);
    }
}

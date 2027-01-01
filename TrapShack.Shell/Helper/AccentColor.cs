using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using iNKORE.UI.WPF.Modern;
using iNKORE.UI.WPF.Modern.Helpers;
using TrapShack.Shell.Infrastructure;

namespace TrapShack.Shell.Helper;

/// <summary>
/// Applies the accent color to every window.
/// </summary>
public static class AccentColor
{
    private static readonly Color DarkBackground = Color.FromRgb(0x0C, 0x0C, 0x0E);

    // Enough for symbols and bold text, while keeping strong colors such as the default red exactly as picked
    private const double MinContrast = 3;

    // Text and symbols on top of the accent color
    private static readonly string[] OnAccentKeys =
    [
        "AccentButtonForeground",
        "CheckBoxCheckGlyphForegroundChecked",
        "CheckBoxCheckGlyphForegroundIndeterminate",
        "RadioButtonCheckGlyphFill",
        "ToggleButtonForegroundChecked",
        "ToggleSwitchKnobFillOn"
    ];

    private static bool _applying;

    /// <summary>
    /// Raised on the UI thread after the color changed.
    /// </summary>
    public static event Action Changed;

    /// <summary>
    /// The color in use, which is the Windows accent color when the user follows that.
    /// </summary>
    public static Color Current => ThemeManager.Current.ActualAccentColor;

    /// <summary>
    /// Same as <see cref="Current"/>, for use on any thread.
    /// </summary>
    public static Color Value { get; private set; } = DefaultColor;

    /// <summary>
    /// The color in use, adjusted if needed so that text and symbols in it stay readable.
    /// </summary>
    public static Color Readable { get; private set; } = DefaultColor;

    public static void Initialize(string code)
    {
        Apply(code);
        // Switching between light and dark loads other brushes, which need the color too
        ThemeManager.Current.ActualApplicationThemeChanged += (_, _) => UpdateResources();
        ThemeManager.Current.ActualAccentColorChanged += (_, _) => UpdateResources();
    }

    /// <summary>
    /// Applies a color code. An empty code follows the Windows accent color.
    /// </summary>
    public static void Apply(string code)
    {
        _applying = true;
        try
        {
            if (string.IsNullOrEmpty(code)) ThemeManager.Current.AccentColor = null;
            else ThemeManager.Current.AccentColor = ColorCode.TryParse(code, out var color) ? color : DefaultColor;
        }
        finally
        {
            _applying = false;
        }

        UpdateResources();
    }

    public static Color DefaultColor => ColorCode.TryParse(Constant.DefaultAccentColor, out var color) ? color : Colors.Red;

    private static void UpdateResources()
    {
        if (_applying) return;

        var accent = Current;
        var isDark = ThemeManager.Current.ActualApplicationTheme == ApplicationTheme.Dark;
        var background = isDark ? DarkBackground : Colors.White;
        Value = accent;
        Readable = ColorCode.MakeReadable(accent, background, MinContrast);
        var onAccent = ColorCode.Contrast(accent, Colors.White) >= 3.5 ? Colors.White : Colors.Black;

        // The library derives paler and darker shades for controls. Use the exact color instead.
        var shades = ColorsHelper.Current.Colors;
        shades["SystemAccentColorLight1"] = accent;
        shades["SystemAccentColorLight2"] = accent;
        shades["SystemAccentColorDark1"] = accent;
        shades["SystemAccentColorLight3"] = ColorCode.MakeReadable(accent, DarkBackground, MinContrast);
        shades["SystemAccentColorDark2"] = ColorCode.MakeReadable(accent, Colors.White, MinContrast);

        var resources = Application.Current.Resources;
        if (ThemeResources.Current is { } theme)
        {
            UpdateBrushes(theme, shades);
        }

        var focusedBorder = CreateFocusedBorderBrush(accent, isDark);
        resources["TextControlBorderBrushFocused"] = focusedBorder;
        resources["TextControlElevationBorderFocusedBrush"] = focusedBorder;

        foreach (var key in OnAccentKeys)
        {
            foreach (var state in new[] { "", "PointerOver", "Pressed" })
            {
                resources[key + state] = CreateBrush(onAccent);
            }
        }

        resources["AccentBrush"] = CreateBrush(accent);
        resources["AccentTextBrush"] = CreateBrush(Readable);
        resources["AccentSelectionBrush"] = CreateBrush(accent, 0.20);
        resources["AccentBorderBrush"] = CreateBrush(accent, 0.55);
        resources["OnAccentBrush"] = CreateBrush(onAccent);
        resources["AccentBackdropBrush"] = CreateBackdrop(accent);
        UpdateSelection(resources);
        AppLogo.Update(Readable);
        Changed?.Invoke();
    }

    /// <summary>
    /// A dark background with a glow in the accent color from two corners.
    /// </summary>
    private static DrawingBrush CreateBackdrop(Color accent)
    {
        var area = new RectangleGeometry(new Rect(0, 0, 16, 9));
        var drawing = new DrawingGroup
        {
            Children =
            {
                new GeometryDrawing(CreateBrush(DarkBackground), null, area),
                new GeometryDrawing(CreateGlow(accent, 0.60, new Point(0, 1)), null, area),
                new GeometryDrawing(CreateGlow(accent, 0.35, new Point(1, 0)), null, area)
            }
        };
        var brush = new DrawingBrush(drawing) { Stretch = Stretch.Fill };
        brush.Freeze();
        return brush;
    }

    private static RadialGradientBrush CreateGlow(Color color, double opacity, Point center)
    {
        var start = color;
        start.A = (byte)Math.Round(255 * opacity);
        var end = color;
        end.A = 0;
        return new RadialGradientBrush(start, end) { Center = center, GradientOrigin = center, RadiusX = 0.75, RadiusY = 1.1 };
    }

    /// <summary>
    /// The line under a focused text box is in the accent color and the rest of the border is subtle.
    /// </summary>
    private static LinearGradientBrush CreateFocusedBorderBrush(Color accent, bool isDark)
    {
        var border = isDark ? Color.FromArgb(0x12, 0xFF, 0xFF, 0xFF) : Color.FromArgb(0x0F, 0, 0, 0);
        var brush = new LinearGradientBrush
        {
            MappingMode = BrushMappingMode.Absolute,
            StartPoint = new Point(0, 0),
            EndPoint = new Point(0, 2),
            // Measures from the bottom
            RelativeTransform = new ScaleTransform { ScaleY = -1, CenterY = 0.5 },
            GradientStops = { new GradientStop(accent, 1), new GradientStop(border, 1) }
        };
        brush.Freeze();
        return brush;
    }

    private static void UpdateSelection(ResourceDictionary dictionary)
    {
        if (dictionary.Keys.OfType<string>().Contains("IsSelectionInAccentColor"))
            dictionary["ItemSelectedBackgroundColor"] = Application.Current.Resources["AccentSelectionBrush"];
        foreach (var merged in dictionary.MergedDictionaries)
        {
            UpdateSelection(merged);
        }
    }

    private static void UpdateBrushes(ResourceDictionary dictionary, ResourceDictionary shades)
    {
        ColorsHelper.UpdateBrushes(dictionary, shades);
        foreach (var merged in dictionary.MergedDictionaries)
        {
            UpdateBrushes(merged, shades);
        }
    }

    private static SolidColorBrush CreateBrush(Color color, double opacity = 1)
    {
        color.A = (byte)Math.Round(255 * opacity);
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}

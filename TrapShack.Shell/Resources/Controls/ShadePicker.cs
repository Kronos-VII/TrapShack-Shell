using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Media;
using TrapShack.Shell.Infrastructure;

namespace TrapShack.Shell.Resources.Controls;

/// <summary>
/// Picks a color from an area with all shades of one hue, and the hue from a bar below it.
/// The arrow keys change the shade, and the hue with Ctrl.
/// </summary>
public class ShadePicker : FrameworkElement
{
    private const double BarHeight = 12;
    private const double Gap = 16;
    private const double MarkerRadius = 8;

    private static readonly Brush WhiteFade = CreateGradient(0, Colors.White, Color.FromArgb(0, 255, 255, 255));
    private static readonly Brush BlackFade = CreateGradient(90, Color.FromArgb(0, 0, 0, 0), Colors.Black);
    private static readonly Brush Hues = CreateGradient(0, [.. Enumerable.Range(0, 7).Select(i => ColorCode.FromHsv(i * 60 % 360, 1, 1))]);

    private double _hue;
    private double _saturation = 1;
    private double _brightness = 1;
    private bool _isPickingHue;
    private bool _updating;

    public static readonly DependencyProperty SelectedColorProperty = DependencyProperty.Register(
        nameof(SelectedColor), typeof(Color), typeof(ShadePicker),
        new FrameworkPropertyMetadata(Colors.Red,
            FrameworkPropertyMetadataOptions.BindsTwoWayByDefault | FrameworkPropertyMetadataOptions.AffectsRender,
            (d, _) => ((ShadePicker)d).OnSelectedColorChanged()));

    public Color SelectedColor
    {
        get => (Color)GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }

    public ShadePicker()
    {
        Focusable = true;
        FocusVisualStyle = null;
        Cursor = Cursors.Hand;
    }

    private Rect Area => new(0, 0, ActualWidth, Math.Max(0, ActualHeight - Gap - BarHeight - 2));

    private Rect Bar => new(0, ActualHeight - BarHeight - 2, ActualWidth, BarHeight);

    private void OnSelectedColorChanged()
    {
        if (_updating) return;

        var (hue, saturation, brightness) = ColorCode.ToHsv(SelectedColor);
        // Gray has no hue and black has no saturation either, so keep the markers where they were
        if (saturation > 0) _hue = hue;
        if (brightness > 0) _saturation = saturation;
        _brightness = brightness;
    }

    private void UpdateColor()
    {
        _updating = true;
        SetCurrentValue(SelectedColorProperty, ColorCode.FromHsv(_hue % 360, _saturation, _brightness));
        _updating = false;
        // The marker can move without changing the color, such as the hue of black
        InvalidateVisual();
    }

    private void Pick(Point position)
    {
        var x = Math.Clamp(position.X / ActualWidth, 0, 1);
        if (_isPickingHue)
        {
            _hue = x * 360;
        }
        else
        {
            _saturation = x;
            _brightness = 1 - Math.Clamp(position.Y / Area.Height, 0, 1);
        }

        UpdateColor();
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        Focus();
        CaptureMouse();
        var position = e.GetPosition(this);
        _isPickingHue = position.Y > Area.Bottom + Gap / 2;
        Pick(position);
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (IsMouseCaptured) Pick(e.GetPosition(this));
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) => ReleaseMouseCapture();

    protected override void OnKeyDown(KeyEventArgs e)
    {
        const double step = 0.02;
        var isHue = Keyboard.Modifiers == ModifierKeys.Control;
        switch (e.Key)
        {
            case Key.Left when isHue: _hue = (_hue + 357) % 360; break;
            case Key.Right when isHue: _hue = (_hue + 3) % 360; break;
            case Key.Left: _saturation = Math.Max(_saturation - step, 0); break;
            case Key.Right: _saturation = Math.Min(_saturation + step, 1); break;
            case Key.Up: _brightness = Math.Min(_brightness + step, 1); break;
            case Key.Down: _brightness = Math.Max(_brightness - step, 0); break;
            default: return;
        }

        UpdateColor();
        e.Handled = true;
    }

    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e) => InvalidateVisual();

    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e) => InvalidateVisual();

    protected override AutomationPeer OnCreateAutomationPeer() => new FrameworkElementAutomationPeer(this);

    protected override HitTestResult HitTestCore(PointHitTestParameters parameters) => new PointHitTestResult(this, parameters.HitPoint);

    protected override void OnRender(DrawingContext dc)
    {
        if (ActualWidth <= 0 || Area.Height <= 0) return;

        var hue = ColorCode.FromHsv(_hue % 360, 1, 1);
        foreach (var brush in new[] { new SolidColorBrush(hue), WhiteFade, BlackFade })
        {
            dc.DrawRoundedRectangle(brush, null, Area, 8, 8);
        }

        dc.DrawRoundedRectangle(Hues, null, Bar, BarHeight / 2, BarHeight / 2);

        DrawMarker(dc, new Point(_saturation * ActualWidth, (1 - _brightness) * Area.Height), Area, SelectedColor, IsKeyboardFocused);
        DrawMarker(dc, new Point(_hue / 360 * ActualWidth, Bar.Top + BarHeight / 2), Bar, hue, false);
    }

    private static void DrawMarker(DrawingContext dc, Point center, Rect bounds, Color color, bool isFocused)
    {
        // Keep the whole marker inside, except where the bar is thinner than the marker
        center.X = Math.Clamp(center.X, bounds.Left + MarkerRadius, bounds.Right - MarkerRadius);
        if (bounds.Height > MarkerRadius * 2) center.Y = Math.Clamp(center.Y, bounds.Top + MarkerRadius, bounds.Bottom - MarkerRadius);

        dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(90, 0, 0, 0)), null, center, MarkerRadius + 1, MarkerRadius + 1);
        dc.DrawEllipse(new SolidColorBrush(color), new Pen(Brushes.White, isFocused ? 4 : 2.5), center, MarkerRadius - 1.5, MarkerRadius - 1.5);
    }

    private static LinearGradientBrush CreateGradient(double angle, params Color[] colors)
    {
        var brush = new LinearGradientBrush(
            new GradientStopCollection(colors.Select((c, i) => new GradientStop(c, (double)i / (colors.Length - 1)))), angle);
        brush.Freeze();
        return brush;
    }
}

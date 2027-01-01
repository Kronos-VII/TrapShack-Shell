using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CommunityToolkit.Mvvm.DependencyInjection;
using TrapShack.Shell.Infrastructure.UserSettings;

namespace TrapShack.Shell.Helper;

/// <summary>
/// Shows an icon file in the accent color and updates it when the color changes.
/// Plugins use it through the AccentIcon style, which takes the path from the image's Tag.
/// </summary>
public static class AccentImage
{
    private static readonly string ClassName = nameof(AccentImage);

    public static readonly DependencyProperty PathProperty = DependencyProperty.RegisterAttached(
        "Path", typeof(string), typeof(AccentImage), new PropertyMetadata(null, OnChanged));

    public static readonly DependencyProperty AccentProperty = DependencyProperty.RegisterAttached(
        "Accent", typeof(Brush), typeof(AccentImage), new PropertyMetadata(null, OnChanged));

    public static string GetPath(DependencyObject obj) => (string)obj.GetValue(PathProperty);
    public static void SetPath(DependencyObject obj, string value) => obj.SetValue(PathProperty, value);

    public static Brush GetAccent(DependencyObject obj) => (Brush)obj.GetValue(AccentProperty);
    public static void SetAccent(DependencyObject obj, Brush value) => obj.SetValue(AccentProperty, value);

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "VSTHRD100:Avoid async void methods", Justification = "Property changed callback")]
    private static async void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not Image image) return;

        var path = GetPath(image);
        if (string.IsNullOrEmpty(path))
        {
            image.Source = null;
            return;
        }

        try
        {
            var source = await App.API.LoadImageAsync(path);
            // The list may have reused this image for another row in the meantime
            if (GetPath(image) == path)
                image.Source = AccentIcons.Apply(source, path, Ioc.Default.GetRequiredService<Settings>().MatchAppIcons);
        }
        catch (Exception exception)
        {
            App.API.LogException(ClassName, $"Failed to load icon {path}", exception);
        }
    }
}

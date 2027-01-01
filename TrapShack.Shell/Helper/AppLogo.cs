using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using TrapShack.Shell.Infrastructure.UserSettings;

namespace TrapShack.Shell.Helper;

/// <summary>
/// The app's logo in the accent color. The image files hold the same logo in the default color,
/// see Artworks/build-logo.ps1.
/// </summary>
public static class AppLogo
{
    public const string ResourceKey = "AppLogo";

    private static readonly Color PausedColor = Color.FromRgb(0x8A, 0x8A, 0x98);

    // A command prompt with a slash cut, in a 1024 x 1024 box
    private static readonly Geometry Upper = Geometry.Parse("M196,262 L372,262 640,512 632,520 365,592 444,512 Z");
    private static readonly Geometry Lower = Geometry.Parse("M196,762 L330,627 592,556 372,762 Z");
    private static readonly Geometry Cursor = Geometry.Parse("M588,670 L862,670 838,762 564,762 Z");

    private static Color _color;

    public static ImageSource Image { get; private set; }

    /// <summary>
    /// Draws the logo in another color, which updates every window.
    /// </summary>
    internal static void Update(Color color)
    {
        if (Image != null && _color == color) return;

        _color = color;
        Image = Render(color, 256);
        Application.Current.Resources[ResourceKey] = Image;
    }

    /// <summary>
    /// The logo for the notification area, which is gray while hotkeys are paused.
    /// </summary>
    public static System.Drawing.Icon CreateTrayIcon(bool isPaused)
    {
        var size = System.Windows.Forms.SystemInformation.SmallIconSize.Width;
        var png = CreatePng(isPaused ? PausedColor : _color, size);

        // An icon file with one image
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write((ushort)0);
        writer.Write((ushort)1);
        writer.Write((ushort)1);
        writer.Write((byte)size);
        writer.Write((byte)size);
        writer.Write((ushort)0);
        writer.Write((ushort)1);
        writer.Write((ushort)32);
        writer.Write(png.Length);
        writer.Write(22);
        writer.Write(png);
        stream.Position = 0;
        return new System.Drawing.Icon(stream);
    }

    /// <summary>
    /// The logo as a file, for Windows notifications.
    /// </summary>
    public static string GetFile()
    {
        var directory = Path.Combine(DataLocation.CacheDirectory, "Logo");
        var path = Path.Combine(directory, $"{_color.R:X2}{_color.G:X2}{_color.B:X2}.png");
        if (!File.Exists(path))
        {
            Directory.CreateDirectory(directory);
            File.WriteAllBytes(path, CreatePng(_color, 256));
        }

        return path;
    }

    private static BitmapSource Render(Color color, int size)
    {
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.PushTransform(new ScaleTransform(size / 1024.0, size / 1024.0));
            context.DrawDrawing(Draw(color));
        }

        var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }

    private static byte[] CreatePng(Color color, int size)
    {
        var encoder = new PngBitmapEncoder { Frames = { BitmapFrame.Create(Render(color, size)) } };
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    private static DrawingGroup Draw(Color color)
    {
        const double edge = 40;
        const double radius = 200;
        var main = new SolidColorBrush(color);
        var shade = new SolidColorBrush(AccentIcons.Scale(color, 0.48));
        var tile = new LinearGradientBrush(Color.FromRgb(0x14, 0x14, 0x17), Color.FromRgb(0x06, 0x06, 0x07), 90);
        var border = new Pen(new LinearGradientBrush(main.Color, shade.Color, 90), edge);

        var drawing = new DrawingGroup();
        using var context = drawing.Open();
        context.DrawRoundedRectangle(tile, null, new Rect(0, 0, 1024, 1024), radius, radius);
        context.DrawRoundedRectangle(null, border, new Rect(edge / 2, edge / 2, 1024 - edge, 1024 - edge), radius - edge / 2, radius - edge / 2);
        context.PushTransform(new ScaleTransform(1.14, 1.24, 529, 512));
        context.DrawGeometry(main, null, Upper);
        context.DrawGeometry(shade, null, Lower);
        context.DrawGeometry(main, null, Cursor);
        return drawing;
    }
}

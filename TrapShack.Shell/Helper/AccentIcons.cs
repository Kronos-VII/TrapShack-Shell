using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using TrapShack.Shell.Infrastructure;
using TrapShack.Shell.Infrastructure.UserSettings;

namespace TrapShack.Shell.Helper;

/// <summary>
/// Makes icons match the accent color. Built-in icons become symbols in the accent color,
/// and icons of apps, files and plugins are recolored in shades of it.
/// </summary>
public static class AccentIcons
{
    private static readonly string[] PictureExtensions = [".png", ".jpg", ".jpeg", ".gif", ".bmp", ".tiff", ".webp", ".svg"];

    // Pictures in these places are icons: those of plugins and of apps from the Microsoft Store
    private static readonly string[] IconDirectories =
    [
        DataLocation.DataDirectory(),
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        Environment.GetFolderPath(Environment.SpecialFolder.Windows)
    ];

    // Symbols of Segoe Fluent Icons by file name of the built-in images
    internal static readonly Dictionary<string, string> Symbols = new(StringComparer.OrdinalIgnoreCase)
    {
        ["admin"] = "\uE7EF",
        ["bookmark"] = "\uE734",
        ["Browser"] = "\uE774",
        ["calculator"] = "\uE8EF",
        ["cancel"] = "\uE711",
        ["checkupdate"] = "\uE895",
        ["close"] = "\uE8BB",
        ["cmd"] = "\uE756",
        ["color"] = "\uE790",
        ["context_menu"] = "\uE712",
        ["ControlPanel_Small"] = "\uE770",
        ["copy"] = "\uE8C8",
        ["copylink"] = "\uE71B",
        ["delete"] = "\uE74D",
        ["deletefilefolder"] = "\uE74D",
        ["disable"] = "\uECE4",
        ["down"] = "\uE74B",
        ["Error"] = "\uE783",
        ["everything_error"] = "\uE783",
        ["Exclamation"] = "\uE7BA",
        ["excludeindexpath"] = "\uECE4",
        ["explorer"] = "\uE838",
        ["file"] = "\uE8A5",
        ["find"] = "\uE721",
        ["folder"] = "\uE8B7",
        ["hibernate"] = "\uE708",
        ["history"] = "\uE81C",
        ["image"] = "\uE8B9",
        ["index_error"] = "\uE783",
        ["index_error2"] = "\uE783",
        ["indexoption"] = "\uE773",
        ["info"] = "\uE946",
        ["Information"] = "\uE946",
        ["keyboard"] = "\uE765",
        ["Link"] = "\uE71B",
        ["lock"] = "\uE72E",
        ["logoff"] = "\uF3B1",
        ["New Message"] = "\uE8BD",
        ["ok"] = "\uE73E",
        ["open"] = "\uE8A7",
        ["openrecyclebin"] = "\uE74D",
        ["pictures"] = "\uE8B9",
        ["plugin"] = "\uEA86",
        ["plugins"] = "\uEA86",
        ["pluginsmanager"] = "\uEA86",
        ["program"] = "\uE71D",
        ["proxy"] = "\uE968",
        ["Question"] = "\uE897",
        ["quickaccess"] = "\uE718",
        ["recyclebin"] = "\uE74D",
        ["removequickaccess"] = "\uE77A",
        ["request"] = "\uE8BD",
        ["restart"] = "\uE72C",
        ["restart_advanced"] = "\uE72C",
        ["robot_error"] = "\uE783",
        ["search"] = "\uE721",
        ["settings"] = "\uE713",
        ["shell"] = "\uE756",
        ["shutdown"] = "\uE7E8",
        ["sleep"] = "\uE708",
        ["sourcecode"] = "\uE943",
        ["store"] = "\uE719",
        ["theme"] = "\uE790",
        ["theme_selector"] = "\uE790",
        ["up"] = "\uE74A",
        ["update"] = "\uE895",
        ["url"] = "\uE774",
        ["user"] = "\uE77B",
        ["web_search"] = "\uE721",
        ["WindowsSettings.light"] = "\uE713",
        ["windowsindexingoptions"] = "\uE773",
        ["work"] = "\uE765",
        ["zipfolder"] = "\uF012"
    };

    private static readonly Dictionary<(string Symbol, Color Color), ImageSource> SymbolImages = [];

    // Recolored icons live as long as the original, which the image cache keeps or drops
    private static ConditionalWeakTable<ImageSource, ImageSource> _recolored = [];
    private static Color _recoloredWith;

    /// <param name="source">The loaded icon.</param>
    /// <param name="path">Where the icon came from, or empty if a plugin made it.</param>
    /// <param name="recolorOthers">Also recolor icons that don't belong to this app.</param>
    public static ImageSource Apply(ImageSource source, string path, bool recolorOthers)
    {
        if (source == null) return null;

        var accent = AccentColor.Readable;
        if (IsBuiltIn(path))
        {
            var name = Path.GetFileNameWithoutExtension(path);
            // The process killer's icon has the same file name as the app's logo
            if (name == "app" && path.Contains("ProcessKiller", StringComparison.OrdinalIgnoreCase)) return GetSymbol("\uEA39", accent);
            if (Symbols.TryGetValue(name, out var symbol)) return GetSymbol(symbol, accent);
            if (name == "app") return AppLogo.Image;

            return Recolor(source, accent);
        }

        // Thumbnails of pictures must show the picture
        return recolorOthers && !IsPicture(path) ? Recolor(source, accent) : source;
    }

    private static bool IsBuiltIn(string path) =>
        path != null && path.StartsWith(Constant.ProgramDirectory, StringComparison.OrdinalIgnoreCase)
                     && !path.StartsWith(DataLocation.DataDirectory(), StringComparison.OrdinalIgnoreCase)
                     && PictureExtensions.Contains(Path.GetExtension(path).ToLowerInvariant());

    private static bool IsPicture(string path) =>
        !string.IsNullOrEmpty(path) && Path.IsPathRooted(path)
                                    && PictureExtensions.Contains(Path.GetExtension(path).ToLowerInvariant())
                                    && !IconDirectories.Any(d => path.StartsWith(d, StringComparison.OrdinalIgnoreCase));

    private static ImageSource GetSymbol(string symbol, Color color)
    {
        lock (SymbolImages)
        {
            if (SymbolImages.TryGetValue((symbol, color), out var image)) return image;

            // Picking a color can go through hundreds of colors
            if (SymbolImages.Count > 200) SymbolImages.Clear();
            return SymbolImages[(symbol, color)] = DrawSymbol(symbol, color);
        }
    }

    internal static Typeface SymbolTypeface { get; } =
        new(new FontFamily(new Uri(Path.Combine(Constant.ProgramDirectory, ".")), "./Resources/#Segoe Fluent Icons"),
            FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

    private static DrawingImage DrawSymbol(string symbol, Color color)
    {
        const double size = 32;
        const double symbolSize = 24;
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        var text = new FormattedText(symbol, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, SymbolTypeface, symbolSize, brush, 1);
        var group = new DrawingGroup();
        // The transparent square keeps the margin around the symbol
        group.Children.Add(new GeometryDrawing(Brushes.Transparent, null, new RectangleGeometry(new Rect(0, 0, size, size))));
        group.Children.Add(new GeometryDrawing(brush, null, text.BuildGeometry(new Point((size - text.Width) / 2, (size - text.Height) / 2))));
        var image = new DrawingImage(group);
        image.Freeze();
        return image;
    }

    private static ImageSource Recolor(ImageSource source, Color accent)
    {
        if (source is not BitmapSource { IsFrozen: true } bitmap) return source;

        if (_recoloredWith != accent)
        {
            _recolored = [];
            _recoloredWith = accent;
        }

        return _recolored.GetValue(source, _ => RecolorBitmap(bitmap, accent));
    }

    /// <summary>
    /// Maps the icon's darkest to lightest parts onto a dark shade of the color up to the color itself.
    /// Nothing is lighter than the color, because a light red would look pink.
    /// </summary>
    internal static BitmapSource RecolorBitmap(BitmapSource source, Color accent)
    {
        var converted = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        var stride = converted.PixelWidth * 4;
        var pixels = new byte[stride * converted.PixelHeight];
        converted.CopyPixels(pixels, stride, 0);

        int darkest = 255, lightest = 0;
        for (var i = 0; i < pixels.Length; i += 4)
        {
            // Smooth edges are mixed with the background and would distort the range
            if (pixels[i + 3] < 200) continue;

            var light = GetLightness(i);
            darkest = Math.Min(darkest, light);
            lightest = Math.Max(lightest, light);
        }

        // Nearly uniform icons are drawn in the plain color
        var range = lightest - darkest;
        var shades = new Color[256];
        for (var i = 0; i < 256; i++)
        {
            var amount = range < 24 ? 1 : Math.Clamp((double)(i - darkest) / range, 0, 1);
            shades[i] = Scale(accent, 0.16 + 0.84 * amount);
        }

        for (var i = 0; i < pixels.Length; i += 4)
        {
            if (pixels[i + 3] == 0) continue;

            var shade = shades[GetLightness(i)];
            pixels[i] = shade.B;
            pixels[i + 1] = shade.G;
            pixels[i + 2] = shade.R;
        }

        var result = BitmapSource.Create(converted.PixelWidth, converted.PixelHeight, source.DpiX, source.DpiY,
            PixelFormats.Bgra32, null, pixels, stride);
        result.Freeze();
        return result;

        int GetLightness(int i) => (pixels[i] * 29 + pixels[i + 1] * 150 + pixels[i + 2] * 77) >> 8;
    }

    internal static Color Scale(Color color, double factor) =>
        Color.FromRgb((byte)Math.Round(color.R * factor), (byte)Math.Round(color.G * factor), (byte)Math.Round(color.B * factor));
}

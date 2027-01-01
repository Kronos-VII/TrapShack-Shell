using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using NUnit.Framework;
using TrapShack.Shell.Helper;

namespace TrapShack.Shell.Test;

[TestFixture]
[Apartment(ApartmentState.STA)]
public class AccentIconsTest
{
    [Test]
    public void EverySymbolExistsInTheFont()
    {
        var directory = TestContext.CurrentContext.TestDirectory;
        while (!File.Exists(Path.Combine(directory, "TrapShack.Shell.sln"))) directory = Path.GetDirectoryName(directory);
        var file = Path.Combine(directory, "src", "TrapShack.Shell", "Resources", "SegoeFluentIcons.ttf");
        var glyphs = new GlyphTypeface(new System.Uri(file)).CharacterToGlyphMap;

        Assert.That(AccentIcons.Symbols.Where(s => !glyphs.ContainsKey(s.Value[0])).Select(s => s.Key), Is.Empty);
    }

    [Test]
    public void Recolor_KeepsTransparencyAndOrderOfBrightness()
    {
        byte[] pixels = [0, 0, 0, 255, 128, 128, 128, 255, 255, 255, 255, 255, 10, 20, 30, 0];
        var source = BitmapSource.Create(4, 1, 96, 96, PixelFormats.Bgra32, null, pixels, 16);
        var accent = Color.FromRgb(0xE5, 0x09, 0x20);

        var result = new byte[16];
        AccentIcons.RecolorBitmap(source, accent).CopyPixels(result, 16, 0);

        Assert.That(result[2], Is.LessThan(result[6]));
        Assert.That(result[6], Is.LessThan(result[10]));
        Assert.That(new[] { result[3], result[7], result[11], result[15] }, Is.EqualTo(new byte[] { 255, 255, 255, 0 }));
        // The lightest part is exactly the accent color, so a red icon never turns pink
        Assert.That(new[] { result[10], result[9], result[8] }, Is.EqualTo(new[] { accent.R, accent.G, accent.B }));
    }

    [Test]
    public void Recolor_KeepsLogosWithoutBackgroundVisible()
    {
        // One dark and one light pixel, the rest is transparent
        byte[] pixels = [0, 0, 0, 255, 255, 255, 255, 255, 0, 0, 0, 0, 0, 0, 0, 0];
        var source = BitmapSource.Create(4, 1, 96, 96, PixelFormats.Bgra32, null, pixels, 16);

        var result = new byte[16];
        AccentIcons.RecolorBitmap(source, Color.FromRgb(200, 0, 0)).CopyPixels(result, 16, 0);

        Assert.That(result[2], Is.EqualTo(90));
        Assert.That(result[6], Is.EqualTo(200));
    }
}

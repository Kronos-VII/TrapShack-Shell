using System.Windows.Media;
using NUnit.Framework;
using TrapShack.Shell.Infrastructure;

namespace TrapShack.Shell.Test;

[TestFixture]
public class ColorCodeTest
{
    [TestCase("#E50920", "#E50920")]
    [TestCase("e50920", "#E50920")]
    [TestCase("0xE50920", "#E50920")]
    [TestCase("#f0a", "#FF00AA")]
    [TestCase("#80E50920", "#E50920")]
    [TestCase(" rgb(229, 9, 32); ", "#E50920")]
    [TestCase("rgba(229, 9, 32, 0.5)", "#E50920")]
    [TestCase("229 9 32", "#E50920")]
    [TestCase("hsl(120, 100%, 50%)", "#00FF00")]
    [TestCase("hsv(240, 100%, 100%)", "#0000FF")]
    [TestCase("hsl(0, 0%, 0%)", "#000000")]
    [TestCase("Red", "#FF0000")]
    public void TryParse_ReadsColorCodes(string text, string expected)
    {
        Assert.That(ColorCode.TryParse(text, out var color), Is.True);
        Assert.That(ColorCode.ToHex(color), Is.EqualTo(expected));
        Assert.That(color.A, Is.EqualTo(255));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("#")]
    [TestCase("#12345")]
    [TestCase("notacolor")]
    [TestCase("transparent")]
    [TestCase("rgb(300, 0, 0)")]
    [TestCase("rgb(-1, 0, 0)")]
    [TestCase("1, 2")]
    [TestCase("hsl(400, 10%, 10%)")]
    public void TryParse_RejectsOtherText(string text)
    {
        Assert.That(ColorCode.TryParse(text, out _), Is.False);
    }

    [Test]
    public void Hsv_RoundTrips()
    {
        foreach (var code in new[] { "#E50920", "#000000", "#FFFFFF", "#8A8A98", "#00B7FF", "#123456" })
        {
            ColorCode.TryParse(code, out var color);
            var (hue, saturation, brightness) = ColorCode.ToHsv(color);

            Assert.That(ColorCode.ToHex(ColorCode.FromHsv(hue, saturation, brightness)), Is.EqualTo(code));
        }
    }

    [TestCase("#E50920")]
    [TestCase("#000000")]
    [TestCase("#0000FF")]
    [TestCase("#FFFF00")]
    public void MakeReadable_ReachesContrastOnDarkAndLight(string code)
    {
        ColorCode.TryParse(code, out var color);

        foreach (var background in new[] { Colors.Black, Colors.White })
        {
            Assert.That(ColorCode.Contrast(ColorCode.MakeReadable(color, background), background), Is.GreaterThanOrEqualTo(4.5));
        }
    }
}

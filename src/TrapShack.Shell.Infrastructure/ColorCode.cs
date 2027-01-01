using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Media;

namespace TrapShack.Shell.Infrastructure
{
    /// <summary>
    /// Reads and writes color codes and converts between color models.
    /// </summary>
    public static partial class ColorCode
    {
        /// <summary>
        /// Reads a color written as hex (E50920, #E50920 or #E92), rgb(229, 9, 32), hsl(354, 92%, 47%),
        /// hsv(354, 96%, 90%) or a color name such as "red". Transparency is ignored.
        /// </summary>
        public static bool TryParse(string text, out Color color)
        {
            color = default;
            text = text?.Trim().TrimEnd(';').ToLowerInvariant();
            if (string.IsNullOrEmpty(text)) return false;

            var hex = HexRegex().Match(text);
            if (hex.Success)
            {
                var digits = hex.Groups[1].Value;
                if (digits.Length is 3 or 4) digits = string.Concat(digits.Select(c => new string(c, 2)));
                // Eight digits are read as #AARRGGBB, the order used by Windows and by theme files
                color = FromRgb(Convert.ToInt32(digits[^6..], 16));
                return true;
            }

            var function = FunctionRegex().Match(text);
            if (function.Success) return TryParseFunction(function, out color);

            // Only plain words, because the converter also accepts other formats and resource references
            if (!text.All(char.IsAsciiLetter)) return false;
            try
            {
                color = (Color)ColorConverter.ConvertFromString(text);
                color.A = 255;
                return text != "transparent";
            }
            catch (FormatException)
            {
                return false;
            }
        }

        private static bool TryParseFunction(Match match, out Color color)
        {
            color = default;
            var model = match.Groups[1].Value;
            var values = NumberRegex().Matches(match.Groups[2].Value)
                .Select(m => double.Parse(m.Value, CultureInfo.InvariantCulture))
                .ToArray();
            if (values.Length is not (3 or 4) || values.Any(v => v < 0)) return false;

            if (model is "" or "rgb")
            {
                if (values.Take(3).Any(v => v > 255)) return false;
                color = Color.FromRgb((byte)Math.Round(values[0]), (byte)Math.Round(values[1]), (byte)Math.Round(values[2]));
                return true;
            }

            if (values[0] > 360 || values[1] > 100 || values[2] > 100) return false;

            var saturation = values[1] / 100;
            var third = values[2] / 100;
            if (model == "hsl")
            {
                var brightness = third + saturation * Math.Min(third, 1 - third);
                saturation = brightness == 0 ? 0 : 2 * (1 - third / brightness);
                third = brightness;
            }

            color = FromHsv(values[0], saturation, third);
            return true;
        }

        public static string ToHex(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";

        /// <param name="hue">0 to 360</param>
        /// <param name="saturation">0 to 1</param>
        /// <param name="brightness">0 to 1</param>
        public static Color FromHsv(double hue, double saturation, double brightness)
        {
            return Color.FromRgb(Channel(5), Channel(3), Channel(1));

            byte Channel(int n)
            {
                var k = (n + hue / 60) % 6;
                return (byte)Math.Round(255 * (brightness - brightness * saturation * Math.Clamp(Math.Min(k, 4 - k), 0, 1)));
            }
        }

        public static (double Hue, double Saturation, double Brightness) ToHsv(Color color)
        {
            double r = color.R / 255.0, g = color.G / 255.0, b = color.B / 255.0;
            var max = Math.Max(r, Math.Max(g, b));
            var range = max - Math.Min(r, Math.Min(g, b));

            double hue = 0;
            if (range > 0)
            {
                if (max == r) hue = (g - b) / range;
                else if (max == g) hue = (b - r) / range + 2;
                else hue = (r - g) / range + 4;
                hue = (hue * 60 + 360) % 360;
            }

            return (hue, max == 0 ? 0 : range / max, max);
        }

        /// <summary>
        /// Contrast ratio between two colors, from 1 (equal) to 21 (black on white), as defined by WCAG.
        /// </summary>
        public static double Contrast(Color a, Color b)
        {
            double x = Luminance(a), y = Luminance(b);
            return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
        }

        /// <summary>
        /// Lightens or darkens a color just enough to be readable on a background.
        /// </summary>
        public static Color MakeReadable(Color color, Color background, double contrast = 4.5)
        {
            var isDark = Luminance(background) < 0.18;
            if (isDark && Contrast(color, background) < contrast)
            {
                // Brighten first, because mixing with white turns strong colors into pastels
                var (hue, saturation, brightness) = ToHsv(color);
                for (; brightness < 1 && Contrast(color, background) < contrast; brightness += 0.05)
                {
                    color = FromHsv(hue, saturation, brightness);
                }
            }

            var target = isDark ? Colors.White : Colors.Black;
            for (var amount = 0.0; amount < 1; amount += 0.05)
            {
                var mixed = Mix(color, target, amount);
                if (Contrast(mixed, background) >= contrast) return mixed;
            }

            return target;
        }

        private static Color Mix(Color from, Color to, double amount)
        {
            return Color.FromRgb(Channel(from.R, to.R), Channel(from.G, to.G), Channel(from.B, to.B));
            byte Channel(byte x, byte y) => (byte)Math.Round(x + (y - x) * amount);
        }

        private static double Luminance(Color color)
        {
            return 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);

            static double Linear(byte channel)
            {
                var c = channel / 255.0;
                return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
            }
        }

        private static Color FromRgb(int value) => Color.FromRgb((byte)(value >> 16), (byte)(value >> 8), (byte)value);

        [GeneratedRegex(@"^(?:#|0x)?([0-9a-f]{3,4}|[0-9a-f]{6}|[0-9a-f]{8})$")]
        private static partial Regex HexRegex();

        [GeneratedRegex(@"^(rgb|hsl|hsv|)a?\(?([\d\s.,%°/-]+)\)?$")]
        private static partial Regex FunctionRegex();

        [GeneratedRegex(@"-?\d+(?:\.\d+)?")]
        private static partial Regex NumberRegex();
    }
}

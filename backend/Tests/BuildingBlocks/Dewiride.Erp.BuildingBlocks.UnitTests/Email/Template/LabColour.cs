using System.Globalization;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Email.Template;

// CIELAB over the white point D65, as sRGB defines it (IEC 61966-2-1).
internal sealed record LabColour(double Lightness, double A, double B)
{
    private const double WhiteX = 0.95047;

    private const double WhiteZ = 1.08883;

    public static LabColour Of(string hex)
    {
        var (red, green, blue) = (Linear(hex, 1), Linear(hex, 3), Linear(hex, 5));
        var x = Root(((0.4124 * red) + (0.3576 * green) + (0.1805 * blue)) / WhiteX);
        var y = Root((0.2126 * red) + (0.7152 * green) + (0.0722 * blue));
        var z = Root(((0.0193 * red) + (0.1192 * green) + (0.9505 * blue)) / WhiteZ);

        return new LabColour((116 * y) - 16, 500 * (x - y), 200 * (y - z));
    }

    public static double Contrast(string one, string other)
    {
        var (first, second) = (Luminance(one), Luminance(other));

        return (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05);
    }

    public double DistanceTo(LabColour other) =>
        Math.Sqrt(Math.Pow(Lightness - other.Lightness, 2) + Math.Pow(A - other.A, 2) + Math.Pow(B - other.B, 2));

    public string ToHex()
    {
        var y = (Lightness + 16) / 116;
        var x = Cube((A / 500) + y) * WhiteX;
        var z = Cube(y - (B / 200)) * WhiteZ;
        var linear = Cube(y);
        var (red, green, blue) = (
            Channel((3.2406 * x) - (1.5372 * linear) - (0.4986 * z)),
            Channel((-0.9689 * x) + (1.8758 * linear) + (0.0415 * z)),
            Channel((0.0557 * x) - (0.204 * linear) + (1.057 * z)));

        return string.Create(CultureInfo.InvariantCulture, $"#{red:X2}{green:X2}{blue:X2}");
    }

    private static double Luminance(string hex) => (0.2126 * Linear(hex, 1)) + (0.7152 * Linear(hex, 3)) + (0.0722 * Linear(hex, 5));

    private static double Linear(string hex, int start)
    {
        var value = int.Parse(hex.AsSpan(start, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;

        return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }

    private static int Channel(double linear)
    {
        var value = linear <= 0.0031308 ? linear * 12.92 : (1.055 * Math.Pow(linear, 1 / 2.4)) - 0.055;

        return (int)Math.Round(Math.Clamp(value, 0, 1) * 255);
    }

    private static double Root(double value) => value > 0.008856 ? Math.Cbrt(value) : (7.787 * value) + (16.0 / 116);

    private static double Cube(double value) => Math.Pow(value, 3) > 0.008856 ? Math.Pow(value, 3) : (value - (16.0 / 116)) / 7.787;
}

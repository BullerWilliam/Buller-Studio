namespace BullerStudio.Services;

internal static class ColorContrastMath
{
    internal static double Luminance(float red, float green, float blue)
    {
        static double Linearize(float value)
        {
            var channel = Math.Clamp((double)value, 0, 1);
            return channel <= .04045 ? channel / 12.92 : Math.Pow((channel + .055) / 1.055, 2.4);
        }
        return .2126 * Linearize(red) + .7152 * Linearize(green) + .0722 * Linearize(blue);
    }

    internal static double Ratio(double first, double second) =>
        (Math.Max(first, second) + .05) / (Math.Min(first, second) + .05);

    internal static string ExpandHex(string hex)
    {
        var digits = hex.StartsWith('#') ? hex[1..] : hex;
        return digits.Length == 3 && digits.All(Uri.IsHexDigit)
            ? "#" + string.Concat(digits.Select(digit => new string(digit, 2)))
            : hex.Length > 0 && !hex.StartsWith('#') ? "#" + hex : hex;
    }
}

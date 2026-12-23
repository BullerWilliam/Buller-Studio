namespace System.Windows
{
    public readonly record struct CornerRadius(double TopLeft, double TopRight, double BottomRight, double BottomLeft);
}

namespace System.Windows.Media
{
    public readonly record struct Color(byte A, byte R, byte G, byte B)
    {
        public static Color FromRgb(byte red, byte green, byte blue) => new(255, red, green, blue);
    }

    public static class Colors
    {
        public static Color White => Color.FromRgb(255, 255, 255);
    }

    public static class ColorConverter
    {
        public static object ConvertFromString(string text)
        {
            if (text.Length == 7 && text[0] == '#' && uint.TryParse(text.AsSpan(1), Globalization.NumberStyles.HexNumber, Globalization.CultureInfo.InvariantCulture, out var rgb))
                return Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
            if (text.Length == 9 && text[0] == '#' && uint.TryParse(text.AsSpan(1), Globalization.NumberStyles.HexNumber, Globalization.CultureInfo.InvariantCulture, out var argb))
                return new Color((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);
            var named = Drawing.Color.FromName(text);
            if (!named.IsKnownColor) throw new FormatException("Unsupported headless color.");
            return new Color(named.A, named.R, named.G, named.B);
        }
    }
}

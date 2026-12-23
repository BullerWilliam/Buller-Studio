using System.Globalization;

namespace BullerStudio.Services;

internal static class LightingClock
{
    internal static bool TryFromHours(double hours, out float value)
    {
        value = 0;
        if (!double.IsFinite(hours)) return false;
        var wrapped = hours % 24;
        if (wrapped < 0) wrapped += 24;
        value = (float)wrapped;
        if (value >= 24) value = 0;
        return true;
    }

    internal static bool TryFromMinutes(double minutes, out float value) =>
        TryFromHours(minutes % 1440 / 60, out value);

    internal static bool TryParse(string text, out float value)
    {
        value = 0;
        var pieces = text.Trim().Split(':');
        if (pieces.Length is < 2 or > 3 || pieces.Any(piece => piece.Length is < 1 or > 2 || !piece.All(char.IsAsciiDigit))) return false;
        var hours = int.Parse(pieces[0], CultureInfo.InvariantCulture);
        var minutes = int.Parse(pieces[1], CultureInfo.InvariantCulture);
        var seconds = pieces.Length == 3 ? int.Parse(pieces[2], CultureInfo.InvariantCulture) : 0;
        if (hours >= 24 || minutes >= 60 || seconds >= 60) return false;
        return TryFromHours(hours + minutes / 60d + seconds / 3600d, out value);
    }

    internal static float Hours(float hours) => TryFromHours(hours, out var value) ? value : 0;

    internal static double Minutes(float hours) => Hours(hours) * 60d;

    internal static string Format(float hours)
    {
        var seconds = (int)Math.Round(Hours(hours) * 3600d, MidpointRounding.AwayFromZero) % 86400;
        return string.Create(CultureInfo.InvariantCulture, $"{seconds / 3600:00}:{seconds / 60 % 60:00}:{seconds % 60:00}");
    }
}

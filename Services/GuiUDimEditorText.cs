namespace BullerStudio.Services;

internal static class GuiUDimEditorText
{
    public static float[]? ParseGuiUDim2(string value)
    {
        var parts = value.Split([',', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length is not (2 or 4)) return null;
        var result = new float[4];
        if (parts.Length == 2)
        {
            if (!float.TryParse(parts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out result[1])
                || !float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out result[3])
                || !float.IsFinite(result[1]) || !float.IsFinite(result[3])) return null;
            return result;
        }
        for (var index = 0; index < 4; index++)
            if (!float.TryParse(parts[index], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out result[index]) || !float.IsFinite(result[index])) return null;
        return result;
    }
    public static float[]? ParseGuiUDim(string value)
    {
        var parts = value.Split([',', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length is not (1 or 2)) return null;
        var result = new float[2];
        for (var index = 0; index < parts.Length; index++)
            if (!float.TryParse(parts[index], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var number) || !float.IsFinite(number)) return null;
            else result[parts.Length == 1 ? 1 : index] = number;
        return result;
    }
    public static string GuiUDimText(float[] value) => string.Join(", ", value.Select(number => number.ToString("R", System.Globalization.CultureInfo.InvariantCulture)));
    public static string GuiUDim2Text(float[] offset, float[] scale) => string.Join(", ", new[] { scale[0], offset[0], scale[1], offset[1] }.Select(number => number.ToString("R", System.Globalization.CultureInfo.InvariantCulture)));
}

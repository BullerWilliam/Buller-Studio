using System.Globalization;
using System.IO;

namespace BullerStudio.Services;

internal readonly record struct BrickColorEntry(int Number, string Name, int? PaletteIndex, string Hex)
{
    internal int Red => int.Parse(Hex.AsSpan(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
    internal int Green => int.Parse(Hex.AsSpan(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
    internal int Blue => int.Parse(Hex.AsSpan(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
}

internal static class BrickColorPalette
{
    internal const int DefaultNumber = 194;
    private static readonly BrickColorEntry[] Colors = LoadEntries();
    private static readonly Dictionary<int, BrickColorEntry> Numbers = Colors.ToDictionary(color => color.Number);
    private static readonly Dictionary<string, BrickColorEntry> Names = Colors.GroupBy(color => color.Name, StringComparer.Ordinal)
        .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
    private static readonly BrickColorEntry[] Palette = Colors.Where(color => color.PaletteIndex.HasValue)
        .OrderBy(color => color.PaletteIndex).ToArray();

    internal static int Count => Colors.Length;
    internal static int PaletteCount => Palette.Length;
    internal static bool TryNumber(int number, out BrickColorEntry color) => Numbers.TryGetValue(number, out color);
    internal static BrickColorEntry FromNumber(int number) => Numbers.GetValueOrDefault(number, Numbers[DefaultNumber]);
    internal static bool TryName(string name, out BrickColorEntry color) => Names.TryGetValue(name, out color);
    internal static BrickColorEntry FromName(string name) => Names.GetValueOrDefault(name, Numbers[DefaultNumber]);
    internal static string FormatEditorValue(BrickColorEntry color) =>
        $"{color.Name} ({color.Number.ToString(CultureInfo.InvariantCulture)})";

    internal static bool TryEditorValue(string text, out BrickColorEntry color)
    {
        text = text.Trim();
        if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
            return TryNumber(number, out color);
        if (TryName(text, out color)) return true;

        var suffix = text.LastIndexOf(" (", StringComparison.Ordinal);
        return suffix >= 0 && text.EndsWith(')')
            && int.TryParse(text.AsSpan(suffix + 2, text.Length - suffix - 3), NumberStyles.None,
                CultureInfo.InvariantCulture, out number)
            && TryNumber(number, out color) && text.Equals(FormatEditorValue(color), StringComparison.Ordinal);
    }

    internal static BrickColorEntry FromPalette(int index) => Palette[index];
    internal static BrickColorEntry RandomColor() => Palette[Random.Shared.Next(Palette.Length)];

    internal static BrickColorEntry Closest(double red, double green, double blue)
    {
        if (!double.IsFinite(red) || !double.IsFinite(green) || !double.IsFinite(blue)) return FromNumber(DefaultNumber);
        red = Math.Clamp(red, 0, 1) * 255;
        green = Math.Clamp(green, 0, 1) * 255;
        blue = Math.Clamp(blue, 0, 1) * 255;
        var best = Colors[0];
        var distance = double.PositiveInfinity;
        foreach (var color in Colors)
        {
            var candidate = Math.Abs(color.Red - red) + Math.Abs(color.Green - green) + Math.Abs(color.Blue - blue);
            if (candidate >= distance) continue;
            best = color;
            distance = candidate;
        }
        return best;
    }

    private static BrickColorEntry[] LoadEntries()
    {
        using var stream = typeof(BrickColorPalette).Assembly.GetManifestResourceStream("BullerStudio.BrickColors.tsv")
            ?? throw new InvalidDataException("BrickColor palette data is missing.");
        using var reader = new StreamReader(stream);
        var colors = new List<BrickColorEntry>();
        while (reader.ReadLine() is { } line)
        {
            var parts = line.Split('\t');
            int? index = parts[2].Length == 0 ? null : int.Parse(parts[2], CultureInfo.InvariantCulture);
            colors.Add(new BrickColorEntry(int.Parse(parts[0], CultureInfo.InvariantCulture), parts[1], index, parts[3]));
        }
        if (colors.Count != 208 || !colors.Where(color => color.PaletteIndex.HasValue).Select(color => color.PaletteIndex!.Value)
            .Order().SequenceEqual(Enumerable.Range(0, 128))) throw new InvalidDataException("BrickColor palette data is incomplete.");
        return colors.ToArray();
    }
}

using BullerStudio.Services;

if (BrickColorPalette.Count != 208 || BrickColorPalette.PaletteCount != 128
    || BrickColorPalette.FromPalette(0).Number != 141 || BrickColorPalette.FromPalette(127).Number != 1003)
    throw new Exception("Incorrect palette coverage or ordering.");
if (BrickColorPalette.FromNumber(21).Hex != "C4281C" || BrickColorPalette.FromName("Bright red").Number != 21
    || BrickColorPalette.FromName("bright red").Number != 194 || BrickColorPalette.FromNumber(-5000).Number != 194)
    throw new Exception("BrickColor ID/name/default lookup failed.");
if (BrickColorPalette.Closest(1, 0, 191d / 255).Number != 1032 || BrickColorPalette.Closest(1, 0, 0).Number != 1004)
    throw new Exception("Closest documented RGB color was incorrect.");
for (var index = 0; index < BrickColorPalette.PaletteCount; index++)
{
    var entry = BrickColorPalette.FromPalette(index);
    if (entry.PaletteIndex != index || BrickColorPalette.FromNumber(entry.Number) != entry)
        throw new Exception($"Palette/number mapping failed at {index}.");
}
for (var index = 0; index < 64; index++)
    if (BrickColorPalette.RandomColor().PaletteIndex is null)
        throw new Exception("Random returned a color outside the Studio palette.");
Console.WriteLine("Official BrickColor palette passed.");

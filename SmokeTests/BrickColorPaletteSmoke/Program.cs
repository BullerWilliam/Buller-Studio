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
if (!BrickColorPalette.TryEditorValue("333", out var gold) || BrickColorPalette.FormatEditorValue(gold) != "Gold (333)")
    throw new Exception("Editor input did not preserve the numbered Gold identity.");
for (var cycle = 0; cycle < 2; cycle++)
    if (!BrickColorPalette.TryEditorValue(BrickColorPalette.FormatEditorValue(gold), out gold) || gold.Number != 333)
        throw new Exception("An unchanged editor value must not collapse duplicate labels.");
if (!BrickColorPalette.TryEditorValue("Gold (127)", out var earlier) || earlier.Number != 127
    || !BrickColorPalette.TryEditorValue("Gold", out earlier) || earlier.Number != 127
    || BrickColorPalette.TryEditorValue("Bright red (333)", out _)
    || BrickColorPalette.TryEditorValue("Gold (9999)", out _)
    || BrickColorPalette.FromName("Gold").Number != 127)
    throw new Exception("Editor formatting must not change bare-name or Lua palette lookup.");
Console.WriteLine("Official BrickColor palette passed.");

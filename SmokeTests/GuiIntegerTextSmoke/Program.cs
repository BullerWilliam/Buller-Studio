using System.Globalization;
using BullerStudio.Models;
using BullerStudio.Services;

CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("da-DK");
var fields = new (string, string, Action<SceneNode, int>)[]
{
    ("Frame", "ZIndex", (SceneNode node, int x) => node.ZIndex = x),
    ("Frame", "LayoutOrder", (SceneNode node, int x) => node.LayoutOrder = x),
    ("ScreenGui", "DisplayOrder", (SceneNode node, int x) => node.DisplayOrder = x),
    ("UIPageLayout", "CurrentPageIndex", (SceneNode node, int x) => node.CurrentPageIndex = x),
    ("UIGridLayout", "FillDirectionMaxCells", (SceneNode node, int x) => node.FillDirectionMaxCells = x),
    ("ScrollingFrame", "ScrollBarThickness", (SceneNode node, int x) => node.ScrollBarThickness = x),
    ("UITableLayout", "TableColumns", (SceneNode node, int x) => node.TableColumns = x)
};
foreach (var (type, property, assign) in fields)
{
    foreach (var number in new[] { int.MaxValue, int.MinValue, 16777217, -16777217, 0, 100 })
    {
        var node = new SceneNode { Type = type };
        assign(node, number);
        var text = GuiIntegerPropertyText.Format(node, property);
        if (!GuiIntegerPropertyText.RequiresInteger(property) || text != number.ToString(CultureInfo.InvariantCulture)
            || !int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var restored) || restored != number)
            throw new Exception($"Integer precision lost in {property}: {number} -> {text}");
    }
}
var frame = new SceneNode { Type = "Frame", BorderSizePixel = 23 };
if (GuiIntegerPropertyText.Format(frame, "DisplayOrder") != null || GuiIntegerPropertyText.Format(frame, "Transparency") != null
    || GuiIntegerPropertyText.RequiresInteger("BorderSizePixel") || GuiIntegerPropertyText.Format(frame, "BorderSizePixel") != "23")
    throw new Exception("Unrelated property routing or existing rounded border size changed.");
Console.WriteLine("GUI exact integer formatting passed.");

namespace BullerStudio.Models;

public sealed class StyleRuleData
{
    public string Selector { get; set; } = string.Empty;
    public int Priority { get; set; }
    public Dictionary<string, SceneAttributeValue> Declarations { get; set; } = new(StringComparer.Ordinal);

    public static bool IsStyleBase(SceneNode node) => node.Type is "StyleSheet" or "StyleRule";
    public static readonly IReadOnlyDictionary<string, string> PropertyTypes = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["AnchorPoint"] = "Vector2", ["Size"] = "UDim2", ["Position"] = "UDim2",
        ["BackgroundColor3"] = "Color3", ["BorderColor3"] = "Color3", ["TextColor3"] = "Color3", ["TextStrokeColor3"] = "Color3",
        ["ImageColor3"] = "Color3", ["ScrollBarImageColor3"] = "Color3", ["Color"] = "Color3",
        ["BackgroundTransparency"] = "Number", ["BorderSizePixel"] = "Number", ["Rotation"] = "Number",
        ["LayoutOrder"] = "Number", ["ZIndex"] = "Number", ["TextSize"] = "Number", ["TextTransparency"] = "Number",
        ["TextStrokeTransparency"] = "Number", ["ImageTransparency"] = "Number", ["ScrollBarThickness"] = "Number",
        ["Thickness"] = "Number", ["Transparency"] = "Number", ["Scale"] = "Number",
        ["Visible"] = "Boolean", ["Active"] = "Boolean", ["ClipsDescendants"] = "Boolean", ["TextWrapped"] = "Boolean",
        ["TextScaled"] = "Boolean", ["RichText"] = "Boolean", ["AutoButtonColor"] = "Boolean",
        ["Text"] = "String", ["Image"] = "String",
        ["CornerRadius"] = "UDim", ["Padding"] = "UDim", ["PaddingLeft"] = "UDim", ["PaddingRight"] = "UDim",
        ["PaddingTop"] = "UDim", ["PaddingBottom"] = "UDim", ["CellSize"] = "UDim2", ["CellPadding"] = "UDim2",
        ["CanvasSize"] = "UDim2", ["CanvasPosition"] = "Vector2",
        ["AspectRatio"] = "Number", ["MinSize"] = "Vector2", ["MaxSize"] = "Vector2", ["MinTextSize"] = "Number", ["MaxTextSize"] = "Number"
    };
}

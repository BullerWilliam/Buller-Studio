using System.Globalization;
using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class GuiIntegerPropertyText
{
    internal static bool RequiresInteger(string property) => property is "TableColumns" or "FillDirectionMaxCells" or "CurrentPageIndex" or "ZIndex" or "LayoutOrder" or "DisplayOrder" or "ScrollBarThickness" or "MaxVisibleGraphemes";

    internal static string? Format(SceneNode node, string property)
    {
        int? value = property switch
        {
            "TableColumns" => node.TableColumns,
            "ScrollBarThickness" when node.Type == "ScrollingFrame" => node.ScrollBarThickness,
            "MaxVisibleGraphemes" when node.Type is ("TextLabel" or "TextButton")=>node.MaxVisibleGraphemes,
            "BorderSizePixel" => node.BorderSizePixel,
            "FillDirectionMaxCells" => node.FillDirectionMaxCells,
            "CurrentPageIndex" when node.Type == "UIPageLayout" => node.CurrentPageIndex,
            "ZIndex" => node.ZIndex,
            "DisplayOrder" when node.Type == "ScreenGui" => node.DisplayOrder,
            "LayoutOrder" => node.LayoutOrder,
            _ => null
        };
        return value?.ToString(CultureInfo.InvariantCulture);
    }
}

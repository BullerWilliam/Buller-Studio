namespace BullerStudio.Models;

public static class ConstrainedValues
{
    private const double MaxExactInteger = 9007199254740991d;

    public static bool IsConstrained(SceneNode node) => node.Type is "IntConstrainedValue" or "DoubleConstrainedValue";

    public static bool IsValid(SceneNode node, double number) =>
        double.IsFinite(number) && (node.Type != "IntConstrainedValue" ||
            number == Math.Truncate(number) && Math.Abs(number) <= MaxExactInteger);

    public static bool TrySetBound(SceneNode node, bool minimum, double number)
    {
        if (!IsValid(node, number) || (minimum ? number > node.MaxValue : number < node.MinValue))
            return false;
        if (minimum) node.MinValue = number;
        else node.MaxValue = number;
        node.NumberValue = Math.Clamp(node.NumberValue, node.MinValue, node.MaxValue);
        return true;
    }

    public static void Normalize(SceneNode node)
    {
        if (!IsValid(node, node.MinValue)) node.MinValue = 0;
        if (!IsValid(node, node.MaxValue)) node.MaxValue = 100;
        if (node.MinValue > node.MaxValue) node.MaxValue = node.MinValue;
        if (!IsValid(node, node.NumberValue)) node.NumberValue = 0;
        node.NumberValue = Math.Clamp(node.NumberValue, node.MinValue, node.MaxValue);
    }
}

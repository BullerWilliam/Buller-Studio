using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static readonly HashSet<string> StyleQueryConditionNames = new(StringComparer.Ordinal)
    {
        "MinSize", "MaxSize", "AspectRatioRange", "PreferredInput", "ViewportDisplaySize", "ReducedMotionEnabled"
    };
    private static readonly HashSet<string> StyleQueryPreferredInputs = new(StringComparer.Ordinal)
    {
        "KeyboardAndMouse", "Gamepad", "Touch", "MicroGamepad"
    };
    private static readonly HashSet<string> StyleQueryViewportSizes = new(StringComparer.Ordinal)
    {
        "Small", "Medium", "Large"
    };

    private void InstallStyleQuery(SceneNode node, Table instance)
    {
        instance.Set("GetCondition", DynValue.NewCallback((_, args) =>
        {
            var index = GetInstanceMethodArgumentIndex(node, args);
            return args.Count == index + 1 && args[index].Type == DataType.String
                ? GetStyleQueryCondition(node, args[index].String) : DynValue.Nil;
        }));
        instance.Set("GetConditions", DynValue.NewCallback((_, args) =>
        {
            var index = GetInstanceMethodArgumentIndex(node, args);
            if (args.Count != index) return DynValue.Nil;
            var result = new Table(script);
            if (node.StyleQuery is { } data)
                foreach (var (name, value) in data.Conditions)
                    result.Set(name, AttributeValueToLua(value));
            return DynValue.NewTable(result);
        }));
        instance.Set("SetCondition", DynValue.NewCallback((_, args) =>
        {
            var index = GetInstanceMethodArgumentIndex(node, args);
            if (args.Count != index + 2 || args[index].Type != DataType.String) return DynValue.Nil;
            SetStyleQueryCondition(node, args[index].String, args[index + 1]);
            return DynValue.Nil;
        }));
        instance.Set("SetConditions", DynValue.NewCallback((_, args) =>
        {
            var index = GetInstanceMethodArgumentIndex(node, args);
            if (args.Count != index + 1 || args[index].Type != DataType.Table) return DynValue.Nil;
            foreach (var pair in args[index].Table.Pairs)
                if (pair.Key.Type == DataType.String) SetStyleQueryCondition(node, pair.Key.String, pair.Value);
            return DynValue.Nil;
        }));
    }

    private static bool IsStyleQueryCondition(string name) => StyleQueryConditionNames.Contains(name);

    private DynValue GetStyleQueryCondition(SceneNode node, string name) =>
        node.StyleQuery?.Conditions.TryGetValue(name, out var value) == true ? AttributeValueToLua(value) : DynValue.Nil;

    private bool TryReadStyleQueryCondition(string name, DynValue value, out SceneAttributeValue? parsed)
    {
        parsed = null;
        if (!StyleQueryConditionNames.Contains(name)) return false;
        if (value.IsNil()) return true;
        switch (name)
        {
            case "MinSize" or "MaxSize":
                if (!TryReadVector2(value, out var vector)) return false;
                parsed = new SceneAttributeValue { Type = "Vector2", Components = vector };
                return true;
            case "AspectRatioRange":
                if (!TryReadNumberRange(value, out var range) || range[0] > range[1]) return false;
                parsed = new SceneAttributeValue { Type = "NumberRange", Components = range };
                return true;
            case "PreferredInput":
                if (value.Type != DataType.String || !StyleQueryPreferredInputs.Contains(value.String)) return false;
                parsed = new SceneAttributeValue { Type = "String", StringValue = value.String };
                return true;
            case "ViewportDisplaySize":
                if (value.Type != DataType.String || !StyleQueryViewportSizes.Contains(value.String)) return false;
                parsed = new SceneAttributeValue { Type = "String", StringValue = value.String };
                return true;
            case "ReducedMotionEnabled":
                if (value.Type != DataType.Boolean) return false;
                parsed = new SceneAttributeValue { Type = "Boolean", BooleanValue = value.Boolean };
                return true;
            default: return false;
        }
    }

    private void SetStyleQueryCondition(SceneNode node, string name, DynValue value)
    {
        if (!TryReadStyleQueryCondition(name, value, out var parsed)) return;
        var data = node.StyleQuery ??= new StyleQueryData();
        if (parsed is null) data.Conditions.Remove(name);
        else data.Conditions[name] = parsed;
        if (data.Conditions.Count == 0) node.StyleQuery = null;
    }

    private bool StyleQueryIsActive(SceneNode node)
    {
        if (node.StyleQuery is not { Conditions.Count: > 0 } data || !IsBelowLocalPlayerGui(node)) return false;
        double width = 0, height = 0;
        bool hasRenderedGeometry = false;
        if (data.Conditions.Keys.Any(name => name is "MinSize" or "MaxSize" or "AspectRatioRange") && localGuiGeometryProvider is not null)
        {
            for (var parent = FindParentNode(node); parent is not null; parent = FindParentNode(parent))
            {
                if (!IsLocalGuiGeometryType(parent) || !IsRenderedLocalGui(parent)) continue;
                var geometry = localGuiGeometryProvider(parent);
                if (geometry.Length is (4 or 5) && geometry.All(double.IsFinite) && geometry[2] >= 0 && geometry[3] >= 0)
                {
                    width = geometry[2]; height = geometry[3]; hasRenderedGeometry = true;
                }
                break;
            }
        }
        foreach (var (name, value) in data.Conditions)
        {
            if (name is "MinSize" or "MaxSize")
            {
                if (!hasRenderedGeometry || value.Components is not { Length: 2 }) return false;
                if (name == "MinSize" && (width < value.Components[0] || height < value.Components[1])) return false;
                if (name == "MaxSize" && (width >= value.Components[0] || height >= value.Components[1])) return false;
            }
            if (name == "AspectRatioRange")
            {
                if (!hasRenderedGeometry || value.Components is not { Length: 2 } || height <= 0) return false;
                var ratio = width / height;
                if (ratio < value.Components[0] || ratio >= value.Components[1]) return false;
            }
            if (name == "PreferredInput" && (value.Type != "String" || value.StringValue != localPreferredInput)) return false;
            if (name == "ViewportDisplaySize" && (value.Type != "String" || value.StringValue != LocalViewportDisplaySize())) return false;
            if (name == "ReducedMotionEnabled" && (value.Type != "Boolean" || value.BooleanValue != localReducedMotion)) return false;
        }
        return true;
    }

    private DynValue GetStyleQueryProperty(SceneNode node, string name) =>
        name == "IsActive" ? DynValue.NewBoolean(StyleQueryIsActive(node)) : DynValue.Nil;

    private bool IsStyleQueryProperty(SceneNode node, string name) => node.Type == "StyleQuery" && name == "IsActive";

    private bool IsBelowLocalPlayerGui(SceneNode node)
    {
        var playerGui = GetLocalPlayerNode()?.Children.FirstOrDefault(child => child.Type == "PlayerGui");
        if (playerGui is null) return false;
        for (var current = FindParentNode(node); current is not null; current = FindParentNode(current))
            if (ReferenceEquals(current, playerGui)) return true;
        return false;
    }
}

using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly Dictionary<CompositeCurveType, Table> compositeCurveItems = new();

    private void InstallCompositeCurveTypes(Table enumTable)
    {
        var items = new Table(script);
        foreach (var type in Enum.GetValues<CompositeCurveType>())
        {
            var item = new Table(script);
            runtimeTypeTags.Add(item, new LuaXTypeTag("EnumItem"));
            item.Set("Name", DynValue.NewString(type.ToString()));
            item.Set("Value", DynValue.NewNumber((int)type));
            item.Set("EnumType", DynValue.NewTable(items));
            item.ReadOnly = true;
            compositeCurveItems[type] = item;
            items.Set(type.ToString(), DynValue.NewTable(item));
        }
        items.ReadOnly = true;
        enumTable.Set("CompositeValueCurveType", DynValue.NewTable(items));
    }

    private DynValue GetCompositeCurveType(SceneNode node) =>
        DynValue.NewTable(compositeCurveItems.GetValueOrDefault(node.CompositeCurveType) ?? compositeCurveItems[CompositeCurveType.ColorRGB]);

    private DynValue SetCompositeCurveType(SceneNode node, DynValue value)
    {
        if (value.Type != DataType.Table) return DynValue.Nil;
        foreach (var (type, item) in compositeCurveItems)
            if (ReferenceEquals(value.Table, item))
            {
                if (node.CompositeCurveType != type)
                {
                    node.CompositeCurveType = type;
                    NotifyPropertyChanged(node, "CurveType", value);
                }
                break;
            }
        return DynValue.Nil;
    }

    private void InstallCompositeCurve(SceneNode node, Table instance)
    {
        SceneNode? Find(string name) => node.Children.FirstOrDefault(child => child.Type == "FloatCurve"
            && ReadPendingAnimationString(child, "Name", child.Name) == name
            && instances.TryGetValue(child.Id, out var item)
            && item.Get("Parent").Type == DataType.Table && ReferenceEquals(item.Get("Parent").Table, instance));
        instance.Set("GetComponentCurves", DynValue.NewCallback((_, _) =>
        {
            var result = new Table(script);
            var index = 1;
            foreach (var name in CompositeCurveData.Names(node.CompositeCurveType))
            {
                var child = Find(name);
                if (child is null)
                {
                    child = new SceneNode { Type = "FloatCurve", Name = name };
                    var table = CreateInstance(child);
                    createdNodes[child.Id] = child;
                    instances[child.Id] = table;
                    var parent = DynValue.NewTable(instance);
                    if (!TrySetParent(child, parent))
                    {
                        createdNodes.Remove(child.Id);
                        instances.Remove(child.Id);
                        return DynValue.Nil;
                    }
                    NotifyPropertyChanged(child, "Parent", parent);
                }
                result.Set(index++, DynValue.NewTable(instances[child.Id]));
            }
            return DynValue.NewTable(result);
        }));
        instance.Set("GetValueAtTime", DynValue.NewCallback((_, args) =>
        {
            var index = GetInstanceMethodArgumentIndex(node, args);
            if (args.Count != index + 1 || args[index].Type != DataType.Number || !double.IsFinite(args[index].Number)) return DynValue.Nil;
            var v = CompositeCurveData.Sample(node.CompositeCurveType, Find, args[index].Number);
            if (v.Any(value => !float.IsFinite(value))) return DynValue.Nil;
            return node.CompositeCurveType switch
            {
                CompositeCurveType.ColorRGB => CreateColor(v[0], v[1], v[2]),
                CompositeCurveType.ColorHSV => CreateColorFromHsv(v[0], v[1], v[2]),
                CompositeCurveType.NumberRange => NumberRangeValue([Math.Min(v[0], v[1]), Math.Max(v[0], v[1])]),
                CompositeCurveType.Rect => RectValue([Math.Min(v[0], v[1]), Math.Min(v[2], v[3]), Math.Max(v[0], v[1]), Math.Max(v[2], v[3])]),
                CompositeCurveType.UDim => CreateUDim(v[0], v[1]),
                CompositeCurveType.UDim2 => CreateUDim2(v[0], v[1], v[2], v[3]),
                CompositeCurveType.Vector2 => Vector2Value(v),
                CompositeCurveType.Vector3 => VectorValue(v),
                _ => DynValue.Nil
            };
        }));
    }
}

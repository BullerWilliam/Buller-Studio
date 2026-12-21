using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static readonly string[] VectorCurveAxes = ["X", "Y", "Z"];

    private void InstallVector3Curve(SceneNode node, Table instance)
    {
        SceneNode? FindAxis(string axis) => node.Children.FirstOrDefault(child => child.Type == "FloatCurve"
            && ReadPendingAnimationString(child, "Name", child.Name) == axis
            && instances.TryGetValue(child.Id, out var item)
            && item.Get("Parent").Type == DataType.Table && ReferenceEquals(item.Get("Parent").Table, instance));
        foreach (var axis in VectorCurveAxes)
        {
            instance.Set(axis, DynValue.NewCallback((_, _) =>
            {
                if (FindAxis(axis) is { } existing) return DynValue.NewTable(instances[existing.Id]);
                var child = new SceneNode { Type = "FloatCurve", Name = axis };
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
                return DynValue.NewTable(table);
            }));
        }
        instance.Set("GetValueAtTime", DynValue.NewCallback((_, args) =>
        {
            var index = GetInstanceMethodArgumentIndex(node, args);
            var result = new Table(script);
            if (args.Count > index && args[index].Type == DataType.Number)
                for (var axis = 0; axis < VectorCurveAxes.Length; axis++)
                    if (FindAxis(VectorCurveAxes[axis])?.FloatCurveKeys is { } keys
                        && FloatCurveEvaluator.Sample(keys, args[index].Number) is double value)
                        result.Set(axis + 1, DynValue.NewNumber(value));
            return DynValue.NewTable(result);
        }));
    }
}

using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static readonly string[] VectorCurveAxes = ["X", "Y", "Z"];

    private void InstallChannelCurve(SceneNode node, Table instance)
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
        double? SampleAxis(int axis, double time) => FindAxis(VectorCurveAxes[axis])?.FloatCurveKeys is { } keys
            ? FloatCurveEvaluator.Sample(keys, time) : null;

        var angles = node.Type == "EulerRotationCurve";
        instance.Set(angles ? "GetAnglesAtTime" : "GetValueAtTime", DynValue.NewCallback((_, args) =>
        {
            var index = GetInstanceMethodArgumentIndex(node, args);
            var result = new Table(script);
            if (args.Count > index && args[index].Type == DataType.Number)
                for (var axis = 0; axis < VectorCurveAxes.Length; axis++)
                    if (SampleAxis(axis, args[index].Number) is double value)
                        result.Set(axis + 1, DynValue.NewNumber(value));
            return DynValue.NewTable(result);
        }));
        if (angles) instance.Set("GetRotationAtTime", DynValue.NewCallback((_, args) =>
        {
            var index = GetInstanceMethodArgumentIndex(node, args);
            if (args.Count != index + 1 || args[index].Type != DataType.Number || !double.IsFinite(args[index].Number))
                return DynValue.Nil;
            var time = args[index].Number;
            return MakeCFrame(EulerCurveRotation.Compose(SampleAxis(0, time) ?? 0, SampleAxis(1, time) ?? 0,
                SampleAxis(2, time) ?? 0, node.EulerCurveOrder));
        }));
    }
}

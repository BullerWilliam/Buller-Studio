using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void AddMarkerCurveMethods(SceneNode node, Table instance)
    {
        DynValue PointValue(MarkerCurvePoint marker)
        {
            var value = new Table(script);
            value.Set("Time", DynValue.NewNumber(marker.Time));
            value.Set("Value", DynValue.NewString(marker.Value));
            return DynValue.NewTable(value);
        }

        static bool TryInt(DynValue value, out int number)
        {
            number = 0;
            if (value.Type != DataType.Number || value.Number is < int.MinValue or > int.MaxValue
                || value.Number != Math.Truncate(value.Number)) return false;
            number = (int)value.Number;
            return true;
        }

        instance.Set("GetMarkerAtIndex", DynValue.NewCallback((_, args) =>
        {
            var offset = GetInstanceMethodArgumentIndex(node, args);
            if (args.Count <= offset || !TryInt(args[offset], out var index)
                || node.MarkerCurvePoints is not { } rows || index < 1 || index > rows.Count)
                throw new ScriptRuntimeException("GetMarkerAtIndex requires an in-range marker index.");
            return PointValue(rows[index - 1]);
        }));
        instance.Set("GetMarkers", DynValue.NewCallback((_, _) =>
        {
            var result = new Table(script);
            if (node.MarkerCurvePoints is { } rows)
                for (var i = 0; i < rows.Count; i++) result.Set(i + 1, PointValue(rows[i]));
            return DynValue.NewTable(result);
        }));
        instance.Set("InsertMarkerAtTime", DynValue.NewCallback((_, args) =>
        {
            var offset = GetInstanceMethodArgumentIndex(node, args);
            if (args.Count <= offset + 1 || args[offset].Type != DataType.Number || args[offset + 1].Type != DataType.String)
                throw new ScriptRuntimeException("InsertMarkerAtTime requires a time and a string.");
            var rows = node.MarkerCurvePoints ??= [];
            var (added, index) = MarkerCurveData.Insert(rows, new((float)args[offset].Number, args[offset + 1].String));
            if (index == 0) throw new ScriptRuntimeException("Invalid marker time, text, or curve length.");
            if (added) NotifyPropertyChanged(node, "Length", DynValue.NewNumber(rows.Count));
            var result = new Table(script);
            result.Set(1, DynValue.NewBoolean(added));
            result.Set(2, DynValue.NewNumber(index));
            return DynValue.NewTable(result);
        }));
        instance.Set("RemoveMarkerAtIndex", DynValue.NewCallback((_, args) =>
        {
            var offset = GetInstanceMethodArgumentIndex(node, args);
            var count = 1;
            if (args.Count <= offset || !TryInt(args[offset], out var index)
                || (args.Count > offset + 1 && !TryInt(args[offset + 1], out count)))
                throw new ScriptRuntimeException("RemoveMarkerAtIndex requires an integer index and optional count.");
            if (node.MarkerCurvePoints is not { } rows) return DynValue.NewNumber(0);
            var removed = MarkerCurveData.Remove(rows, index, count);
            if (removed > 0) NotifyPropertyChanged(node, "Length", DynValue.NewNumber(rows.Count));
            return DynValue.NewNumber(removed);
        }));
    }
}

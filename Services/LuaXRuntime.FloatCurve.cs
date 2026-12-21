using BullerStudio.Models;
using System.Runtime.CompilerServices;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed class FloatCurveKeyBox(FloatCurveKeyData key)
    {
        public FloatCurveKeyData Key { get; set; } = key;
    }

    private readonly ConditionalWeakTable<Table, FloatCurveKeyBox> curveKeyBoxes = new();
    private readonly Dictionary<CurveInterpolation, Table> curveInterpolationItems = new();

    private void InstallFloatCurveTypes(Table enumTable)
    {
        var modes = new Table(script);
        foreach (var mode in Enum.GetValues<CurveInterpolation>())
        {
            var item = new Table(script);
            runtimeTypeTags.Add(item, new LuaXTypeTag("EnumItem"));
            item.Set("Name", DynValue.NewString(mode.ToString()));
            item.Set("Value", DynValue.NewNumber((int)mode));
            item.Set("EnumType", DynValue.NewTable(modes));
            item.ReadOnly = true;
            curveInterpolationItems[mode] = item;
            modes.Set(mode.ToString(), DynValue.NewTable(item));
        }
        modes.ReadOnly = true;
        enumTable.Set("KeyInterpolationMode", DynValue.NewTable(modes));

        var factory = new Table(script);
        factory.Set("new", DynValue.NewCallback((_, args) =>
        {
            if (args.Count is < 2 or > 3 || !TryFiniteCurveNumber(args[0], out var time)
                || !TryFiniteCurveNumber(args[1], out var value)) throw new ScriptRuntimeException("FloatCurveKey.new expects finite time and value numbers.");
            var mode = CurveInterpolation.Cubic;
            if (args.Count == 3 && !TryCurveInterpolation(args[2], out mode))
                throw new ScriptRuntimeException("FloatCurveKey interpolation must be an Enum.KeyInterpolationMode item.");
            return MakeFloatCurveKey(new FloatCurveKeyData(time, value, mode));
        }));
        script.Globals.Set("FloatCurveKey", DynValue.NewTable(factory));
    }

    private static bool TryFiniteCurveNumber(DynValue value, out float number)
    {
        number = value.Type == DataType.Number ? (float)value.Number : float.NaN;
        return float.IsFinite(number);
    }

    private bool TryCurveInterpolation(DynValue value, out CurveInterpolation mode)
    {
        foreach (var (candidate, item) in curveInterpolationItems)
        {
            if (value.Type != DataType.Table || !ReferenceEquals(value.Table, item)) continue;
            mode = candidate;
            return true;
        }
        mode = default;
        return false;
    }

    private DynValue MakeFloatCurveKey(FloatCurveKeyData key)
    {
        var box = new FloatCurveKeyBox(key);
        var table = new Table(script);
        runtimeTypeTags.Add(table, new LuaXTypeTag("FloatCurveKey"));
        curveKeyBoxes.Add(table, box);
        var metaTable = new Table(script);
        metaTable.Set("__index", DynValue.NewCallback((_, args) =>
        {
            if (args.Count != 2 || args[1].Type != DataType.String) return DynValue.Nil;
            return args[1].String switch
            {
                "Time" => DynValue.NewNumber(box.Key.Time),
                "Value" => DynValue.NewNumber(box.Key.Value),
                "Interpolation" => DynValue.NewTable(curveInterpolationItems[box.Key.Interpolation]),
                "LeftTangent" => DynValue.NewNumber(box.Key.LeftTangent ?? 0),
                "RightTangent" => DynValue.NewNumber(box.Key.RightTangent ?? 0),
                _ => DynValue.Nil
            };
        }));
        metaTable.Set("__newindex", DynValue.NewCallback((_, args) =>
        {
            if (args.Count != 3 || args[1].Type != DataType.String) return DynValue.Nil;
            var field = args[1].String;
            if (field == "Interpolation")
            {
                if (!TryCurveInterpolation(args[2], out var mode))
                    throw new ScriptRuntimeException("Expected an Enum.KeyInterpolationMode item.");
                box.Key = box.Key with { Interpolation = mode, RightTangent = mode == CurveInterpolation.Cubic ? box.Key.RightTangent : null };
                return DynValue.Nil;
            }
            if (field == "RightTangent" && box.Key.Interpolation != CurveInterpolation.Cubic)
                throw new ScriptRuntimeException("RightTangent requires a cubic key.");
            if (!TryFiniteCurveNumber(args[2], out var number))
                throw new ScriptRuntimeException("FloatCurveKey properties require finite numbers.");
            box.Key = field switch
            {
                "Time" => box.Key with { Time = number },
                "Value" => box.Key with { Value = number },
                "LeftTangent" => box.Key with { LeftTangent = number },
                "RightTangent" => box.Key with { RightTangent = number },
                _ => throw new ScriptRuntimeException($"Unknown FloatCurveKey property: {field}.")
            };
            return DynValue.Nil;
        }));
        table.MetaTable = metaTable;
        return DynValue.NewTable(table);
    }

    private bool TryCurveKey(DynValue value, out FloatCurveKeyData key)
    {
        if (value.Type == DataType.Table && curveKeyBoxes.TryGetValue(value.Table, out var box))
        {
            key = box.Key;
            return true;
        }
        key = default;
        return false;
    }

    private static int ReadCurveIndex(DynValue value) =>
        value.Type == DataType.Number && double.IsFinite(value.Number) && value.Number == Math.Truncate(value.Number)
            && value.Number is >= 1 and <= int.MaxValue ? (int)value.Number : 0;

    private void InstallFloatCurve(SceneNode node, Table instance)
    {
        DynValue Pair(DynValue first, DynValue second)
        {
            var array = new Table(script);
            array.Set(1, first);
            array.Set(2, second);
            return DynValue.NewTable(array);
        }

        void ChangedLength(int previous)
        {
            var length = node.FloatCurveKeys?.Count ?? 0;
            if (length != previous) NotifyPropertyChanged(node, "Length", DynValue.NewNumber(length));
        }

        instance.Set("GetKeyAtIndex", DynValue.NewCallback((_, args) =>
        {
            var index = GetInstanceMethodArgumentIndex(node, args);
            var position = args.Count == index + 1 ? ReadCurveIndex(args[index]) : 0;
            return node.FloatCurveKeys is { } keys && position >= 1 && position <= keys.Count
                ? MakeFloatCurveKey(keys[position - 1]) : DynValue.Nil;
        }));
        instance.Set("GetKeys", DynValue.NewCallback((_, _) =>
        {
            var table = new Table(script);
            if (node.FloatCurveKeys is { } keys)
                for (var index = 0; index < keys.Count; index++) table.Set(index + 1, MakeFloatCurveKey(keys[index]));
            return DynValue.NewTable(table);
        }));
        instance.Set("GetKeyIndicesAtTime", DynValue.NewCallback((_, args) =>
        {
            var index = GetInstanceMethodArgumentIndex(node, args);
            if (args.Count != index + 1 || args[index].Type != DataType.Number || !double.IsFinite(args[index].Number)) return DynValue.Nil;
            var (before, after) = FloatCurveEvaluator.Bracket(node.FloatCurveKeys ?? [], args[index].Number);
            return Pair(DynValue.NewNumber(before), DynValue.NewNumber(after));
        }));
        instance.Set("GetValueAtTime", DynValue.NewCallback((_, args) =>
        {
            var index = GetInstanceMethodArgumentIndex(node, args);
            return args.Count == index + 1 && args[index].Type == DataType.Number
                && FloatCurveEvaluator.Sample(node.FloatCurveKeys ?? [], args[index].Number) is double value
                ? DynValue.NewNumber(value) : DynValue.Nil;
        }));
        instance.Set("InsertKey", DynValue.NewCallback((_, args) =>
        {
            var index = GetInstanceMethodArgumentIndex(node, args);
            if (args.Count != index + 1 || !TryCurveKey(args[index], out var key))
                throw new ScriptRuntimeException("InsertKey expects a FloatCurveKey.");
            var keys = node.FloatCurveKeys ??= [];
            var oldLength = keys.Count;
            var (added, position) = FloatCurveEvaluator.Insert(keys, key);
            if (position == -1) throw new ScriptRuntimeException("This FloatCurve reached its key limit.");
            ChangedLength(oldLength);
            return Pair(DynValue.NewBoolean(added), DynValue.NewNumber(position));
        }));
        instance.Set("RemoveKeyAtIndex", DynValue.NewCallback((_, args) =>
        {
            var index = GetInstanceMethodArgumentIndex(node, args);
            if (node.FloatCurveKeys is not { } keys || args.Count < index + 1 || args.Count > index + 2)
                return DynValue.NewNumber(0);
            var oldLength = keys.Count;
            var count = args.Count == index + 2 ? ReadCurveIndex(args[index + 1]) : 1;
            var removed = FloatCurveEvaluator.Remove(keys, ReadCurveIndex(args[index]), count);
            ChangedLength(oldLength);
            return DynValue.NewNumber(removed);
        }));
        instance.Set("SetKeys", DynValue.NewCallback((_, args) =>
        {
            var index = GetInstanceMethodArgumentIndex(node, args);
            if (args.Count != index + 1 || args[index].Type != DataType.Table
                || args[index].Table.Length > FloatCurveEvaluator.MaximumKeys)
                throw new ScriptRuntimeException("SetKeys expects a bounded array of FloatCurveKeys.");
            var array = args[index].Table;
            var input = new FloatCurveKeyData[array.Length];
            for (var i = 0; i < input.Length; i++)
                if (!TryCurveKey(array.Get(i + 1), out input[i]))
                    throw new ScriptRuntimeException("SetKeys expects a dense array of FloatCurveKeys.");
            var oldLength = node.FloatCurveKeys?.Count ?? 0;
            node.FloatCurveKeys = FloatCurveEvaluator.Normalize(input);
            ChangedLength(oldLength);
            return DynValue.NewNumber(node.FloatCurveKeys.Count);
        }));
    }
}

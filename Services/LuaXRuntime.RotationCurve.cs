using System.Numerics;
using System.Runtime.CompilerServices;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed class RotationKeyBox(RotationSampleKey key)
    {
        public RotationSampleKey Key { get; set; } = key;
    }
    private readonly ConditionalWeakTable<Table, RotationKeyBox> rotationKeyBoxes = new();

    private void InstallRotationKeyType()
    {
        var factory = new Table(script);
        factory.Set("new", DynValue.NewCallback((_, args) =>
        {
            if (args.Count is < 2 or > 3 || !TryFiniteCurveNumber(args[0], out var time)
                || !IsTypedValue(args[1], "CFrame") || !cframeComponents.TryGetValue(args[1].Table, out var matrix)
                || !TryReadRotationCurveBasis(matrix, out var rotation))
                throw new ScriptRuntimeException("RotationCurveKey.new expects finite time and a rigid CFrame.");
            var mode = CurveInterpolation.Cubic;
            if (args.Count == 3 && !TryCurveInterpolation(args[2], out mode))
                throw new ScriptRuntimeException("RotationCurveKey interpolation must be an Enum.KeyInterpolationMode item.");
            return MakeRotationKey(new RotationSampleKey(time, rotation, mode));
        }));
        script.Globals.Set("RotationCurveKey", DynValue.NewTable(factory));
    }

    private static bool TryReadRotationCurveBasis(float[] m, out Quaternion rotation)
    {
        rotation = Quaternion.Identity;
        var x = new Vector3(m[3], m[6], m[9]);
        var y = new Vector3(m[4], m[7], m[10]);
        var z = new Vector3(m[5], m[8], m[11]);
        const float epsilon = .00001f;
        if (!m.All(float.IsFinite) || MathF.Abs(x.LengthSquared() - 1) > epsilon
            || MathF.Abs(y.LengthSquared() - 1) > epsilon || MathF.Abs(z.LengthSquared() - 1) > epsilon
            || MathF.Abs(Vector3.Dot(x, y)) > epsilon || Vector3.DistanceSquared(Vector3.Cross(x, y), z) > epsilon * epsilon) return false;
        rotation = Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(new Matrix4x4(
            x.X, x.Y, x.Z, 0,
            y.X, y.Y, y.Z, 0,
            z.X, z.Y, z.Z, 0, 0, 0, 0, 1)));
        return true;
    }

    private DynValue MakeRotationCurveFrame(Quaternion rotation)
    {
        var m = Matrix4x4.CreateFromQuaternion(rotation);
        return MakeCFrame([0, 0, 0, m.M11, m.M21, m.M31, m.M12, m.M22, m.M32, m.M13, m.M23, m.M33]);
    }

    private DynValue MakeRotationKey(RotationSampleKey key)
    {
        var item = new Table(script);
        var box = new RotationKeyBox(key);
        runtimeTypeTags.Add(item, new LuaXTypeTag("RotationCurveKey"));
        rotationKeyBoxes.Add(item, box);
        var metaTable = new Table(script);
        metaTable.Set("__index", DynValue.NewCallback((_, args) =>
        {
            if (args.Count != 2 || args[1].Type != DataType.String) return DynValue.Nil;
            return args[1].String switch
            {
                "Time" => DynValue.NewNumber(box.Key.Time),
                "Value" => MakeRotationCurveFrame(box.Key.Rotation),
                "Interpolation" => DynValue.NewTable(curveInterpolationItems[box.Key.Interpolation]),
                "LeftTangent" => box.Key.LeftTangent is float left ? DynValue.NewNumber(left) : DynValue.Nil,
                "RightTangent" => box.Key.RightTangent is float right ? DynValue.NewNumber(right) : DynValue.Nil,
                _ => DynValue.Nil
            };
        }));
        metaTable.Set("__newindex", DynValue.NewCallback((_, args) =>
        {
            if (args.Count != 3 || args[1].Type != DataType.String) return DynValue.Nil;
            var input = args[2];
            switch (args[1].String)
            {
                case "Time":
                    if (!TryFiniteCurveNumber(input, out var time))
                        throw new ScriptRuntimeException("RotationCurveKey.Time requires a finite number.");
                    box.Key = box.Key with { Time = time };
                    break;
                case "Value":
                    if (!IsTypedValue(input, "CFrame") || !cframeComponents.TryGetValue(input.Table, out var matrix)
                        || !TryReadRotationCurveBasis(matrix, out var rotation))
                        throw new ScriptRuntimeException("RotationCurveKey.Value requires a rigid CFrame.");
                    box.Key = box.Key with { Rotation = rotation };
                    break;
                case "Interpolation":
                    if (!TryCurveInterpolation(input, out var mode))
                        throw new ScriptRuntimeException("Expected an Enum.KeyInterpolationMode item.");
                    box.Key = box.Key with { Interpolation = mode, RightTangent = mode == CurveInterpolation.Cubic ? box.Key.RightTangent : null };
                    break;
                case "LeftTangent":
                    if (!TryFiniteCurveNumber(input, out var left))
                        throw new ScriptRuntimeException("RotationCurveKey.LeftTangent requires a finite number.");
                    box.Key = box.Key with { LeftTangent = left };
                    break;
                case "RightTangent":
                    if (box.Key.Interpolation != CurveInterpolation.Cubic)
                        throw new ScriptRuntimeException("RotationCurveKey.RightTangent requires a cubic key.");
                    if (!TryFiniteCurveNumber(input, out var right))
                        throw new ScriptRuntimeException("RotationCurveKey.RightTangent requires a finite number.");
                    box.Key = box.Key with { RightTangent = right };
                    break;
                default:
                    throw new ScriptRuntimeException($"Unsupported RotationCurveKey property: {args[1].String}.");
            }
            return DynValue.Nil;
        }));
        item.MetaTable = metaTable;
        return DynValue.NewTable(item);
    }

    private bool TryRotationKey(DynValue value, out RotationSampleKey key)
    {
        if (value.Type == DataType.Table && rotationKeyBoxes.TryGetValue(value.Table, out var box))
        {
            key = box.Key;
            return true;
        }
        key = default;
        return false;
    }

    private void InstallRotationCurve(SceneNode node, Table instance)
    {
        var sampler = new RotationCurveSampler();
        foreach (var row in node.RotationCurveKeys ?? [])
            sampler.TryInsert(new RotationSampleKey(row.Time, new Quaternion(row.X, row.Y, row.Z, row.W), row.Interpolation, row.LeftTangent, row.RightTangent), out var ignoredInserted, out var ignoredIndex);

        void Save()
        {
            int previous = node.RotationCurveKeys?.Count ?? 0;
            node.RotationCurveKeys = sampler.GetKeys().Select(key => new RotationCurveKeyData(key.Time,
                key.Rotation.X, key.Rotation.Y, key.Rotation.Z, key.Rotation.W, key.Interpolation, key.LeftTangent, key.RightTangent)).ToList();
            int length = node.RotationCurveKeys.Count;
            if (previous != length) NotifyPropertyChanged(node, "Length", DynValue.NewNumber(length));
        }

        DynValue Pair(DynValue first, DynValue second)
        {
            var result = new Table(script);
            result.Set(1, first);
            result.Set(2, second);
            return DynValue.NewTable(result);
        }

        instance.Set("GetKeys", DynValue.NewCallback((_, _) =>
        {
            var result = new Table(script);
            var keys = sampler.GetKeys();
            for (int i = 0; i < keys.Length; i++) result.Set(i + 1, MakeRotationKey(keys[i]));
            return DynValue.NewTable(result);
        }));
        instance.Set("GetKeyAtIndex", DynValue.NewCallback((_, args) =>
        {
            int self = GetInstanceMethodArgumentIndex(node, args);
            int index = args.Count == self + 1 ? ReadCurveIndex(args[self]) : 0;
            var keys = sampler.GetKeys();
            return index >= 1 && index <= keys.Length ? MakeRotationKey(keys[index - 1]) : DynValue.Nil;
        }));
        instance.Set("GetKeyIndicesAtTime", DynValue.NewCallback((_, args) =>
        {
            int self = GetInstanceMethodArgumentIndex(node, args);
            if (args.Count != self + 1 || args[self].Type != DataType.Number || !double.IsFinite(args[self].Number))
                return DynValue.Nil;
            double time = args[self].Number;
            var keys = sampler.GetKeys();
            int index = Array.FindIndex(keys, key => key.Time >= time);
            if (keys.Length == 0) return Pair(DynValue.NewNumber(0), DynValue.NewNumber(0));
            if (index < 0) return Pair(DynValue.NewNumber(keys.Length), DynValue.NewNumber(keys.Length));
            return Pair(DynValue.NewNumber(keys[index].Time == time ? index + 1 : Math.Max(1, index)),
                DynValue.NewNumber(index + 1));
        }));
        instance.Set("InsertKey", DynValue.NewCallback((_, args) =>
        {
            int self = GetInstanceMethodArgumentIndex(node, args);
            if (args.Count != self + 1 || !TryRotationKey(args[self], out var key)
                || !sampler.TryInsert(key, out var added, out var index))
                throw new ScriptRuntimeException("InsertKey requires a RotationCurveKey and available capacity.");
            Save();
            return Pair(DynValue.NewBoolean(added), DynValue.NewNumber(index));
        }));
        instance.Set("SetKeys", DynValue.NewCallback((_, args) =>
        {
            int self = GetInstanceMethodArgumentIndex(node, args);
            if (args.Count != self + 1 || args[self].Type != DataType.Table
                || args[self].Table.Length > RotationCurveSampler.MaximumKeys)
                throw new ScriptRuntimeException("SetKeys requires a bounded dense array of RotationCurveKeys.");
            var array = args[self].Table;
            int length = array.Length;
            int count = 0;
            foreach (var pair in array.Pairs)
            {
                if (pair.Value.Type == DataType.Nil) continue;
                if (pair.Key.Type != DataType.Number || !(pair.Key.Number >= 1 && pair.Key.Number <= length)
                    || pair.Key.Number != Math.Truncate(pair.Key.Number) || ++count > length)
                    throw new ScriptRuntimeException("SetKeys requires a dense array of RotationCurveKeys.");
            }
            if (count != length) throw new ScriptRuntimeException("SetKeys requires a dense array of RotationCurveKeys.");
            var replacement = new RotationCurveSampler();
            var visited = new HashSet<float>();
            for (int index = 1; index <= length; index++)
            {
                if (!TryRotationKey(array.Get(index), out var key))
                    throw new ScriptRuntimeException("SetKeys requires a dense array of RotationCurveKeys.");
                if (visited.Add(key.Time) && !replacement.TryInsert(key, out var ignoredInserted, out var ignoredIndex))
                    throw new ScriptRuntimeException("Invalid RotationCurveKey.");
            }
            sampler = replacement;
            Save();
            return DynValue.NewNumber(node.RotationCurveKeys!.Count);
        }));
        instance.Set("RemoveKeyAtIndex", DynValue.NewCallback((_, args) =>
        {
            int self = GetInstanceMethodArgumentIndex(node, args);
            int index = args.Count > self ? ReadCurveIndex(args[self]) : 0;
            int count = args.Count > self + 1 ? ReadCurveIndex(args[self + 1]) : 1;
            var keys = sampler.GetKeys();
            if (index < 1 || index > keys.Length || count < 1) return DynValue.NewNumber(0);
            int removed = Math.Min(count, keys.Length - index + 1);
            var replacement = new RotationCurveSampler();
            for (int i = 0; i < keys.Length; i++)
                if (i < index - 1 || i >= index - 1 + removed) replacement.TryInsert(keys[i], out var ignoredInserted, out var ignoredIndex);
            sampler = replacement;
            Save();
            return DynValue.NewNumber(removed);
        }));
        instance.Set("GetValueAtTime", DynValue.NewCallback((_, args) =>
        {
            int self = GetInstanceMethodArgumentIndex(node, args);
            if (args.Count != self + 1 || args[self].Type != DataType.Number) return DynValue.Nil;
            var status = sampler.Sample(args[self].Number, out var rotation);
            if (status == RotationSampleStatus.UnsupportedCubic)
                throw new ScriptRuntimeException("Cubic RotationCurve interpolation is not supported.");
            return status == RotationSampleStatus.Success ? MakeRotationCurveFrame(rotation) : DynValue.Nil;
        }));
    }
}

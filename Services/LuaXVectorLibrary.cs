using System.Numerics;
using System.Runtime.CompilerServices;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed record LocalVectorData(Vector3 Value);
    private readonly ConditionalWeakTable<Table, LocalVectorData> localVectorStorage = new();
    private Table localVectorMetatable = null!;

    private bool TryGetLocalVector(DynValue value, out Vector3 vector)
    {
        if (value.Type == DataType.Table && localVectorStorage.TryGetValue(value.Table, out var stored))
        {
            vector = stored.Value;
            return true;
        }
        vector = default;
        return false;
    }

    private Vector3 LocalVectorArgument(CallbackArguments args, int index, string method)
    {
        if (args.Count > index && TryGetLocalVector(args[index], out var vector)) return vector;
        throw new ScriptRuntimeException($"vector.{method} expects a vector at argument {index + 1}.");
    }

    private static float LocalVectorNumber(CallbackArguments args, int index, string method)
    {
        if (args.Count > index && args[index].CastToNumber() is { } number) return (float)number;
        throw new ScriptRuntimeException($"vector.{method} expects a number at argument {index + 1}.");
    }

    private DynValue LocalVectorValue(Vector3 vector)
    {
        var table = new Table(script);
        localVectorStorage.Add(table, new LocalVectorData(vector));
        runtimeTypeTags.Add(table, new LuaXTypeTag("vector"));
        table.MetaTable = localVectorMetatable;
        table.ReadOnly = true;
        return DynValue.NewTable(table);
    }

    private void InstallLuauVector()
    {
        localVectorMetatable = new Table(script);
        localVectorMetatable.Set("__metatable", DynValue.False);
        localVectorMetatable.Set("__index", DynValue.NewCallback((_, args) =>
        {
            var vector = LocalVectorArgument(args, 0, "index");
            if (args.Count > 1 && args[1].Type == DataType.String)
                return args[1].String switch
                {
                    "x" or "X" => DynValue.NewNumber(vector.X),
                    "y" or "Y" => DynValue.NewNumber(vector.Y),
                    "z" or "Z" => DynValue.NewNumber(vector.Z),
                    _ => throw new ScriptRuntimeException("Invalid local vector component.")
                };
            throw new ScriptRuntimeException("Invalid local vector component.");
        }));
        localVectorMetatable.Set("__tostring", DynValue.NewCallback((_, args) =>
        {
            var vector = LocalVectorArgument(args, 0, "tostring");
            static string Format(float value) => float.IsNaN(value) ? "nan"
                : float.IsPositiveInfinity(value) ? "inf" : float.IsNegativeInfinity(value) ? "-inf"
                : ((double)value).ToString("R", System.Globalization.CultureInfo.InvariantCulture).Replace('E', 'e');
            return DynValue.NewString(Format(vector.X) + ", " + Format(vector.Y) + ", " + Format(vector.Z));
        }));
        localVectorMetatable.Set("__eq", DynValue.NewCallback((_, args) =>
            DynValue.NewBoolean(args.Count >= 2 && TryGetLocalVector(args[0], out var a) && TryGetLocalVector(args[1], out var b)
                && a.X == b.X && a.Y == b.Y && a.Z == b.Z)));
        localVectorMetatable.Set("__add", DynValue.NewCallback((_, args) => LocalVectorValue(LocalVectorArgument(args, 0, "add") + LocalVectorArgument(args, 1, "add"))));
        localVectorMetatable.Set("__sub", DynValue.NewCallback((_, args) => LocalVectorValue(LocalVectorArgument(args, 0, "subtract") - LocalVectorArgument(args, 1, "subtract"))));
        localVectorMetatable.Set("__mul", DynValue.NewCallback((_, args) =>
        {
            if (args.Count == 2 && TryGetLocalVector(args[0], out var left) && args[1].Type is DataType.Number or DataType.String && args[1].CastToNumber() is { } scalarRight)
                return LocalVectorValue(left * (float)scalarRight);
            if (args.Count == 2 && args[0].Type is DataType.Number or DataType.String && args[0].CastToNumber() is { } scalarLeft && TryGetLocalVector(args[1], out var right))
                return LocalVectorValue((float)scalarLeft * right);
            return LocalVectorValue(LocalVectorArgument(args, 0, "multiply") * LocalVectorArgument(args, 1, "multiply"));
        }));
        localVectorMetatable.Set("__div", DynValue.NewCallback((_, args) =>
        {
            if (args.Count == 2 && TryGetLocalVector(args[0], out var left) && args[1].Type is DataType.Number or DataType.String && args[1].CastToNumber() is { } scalarRight)
                return LocalVectorValue(left / (float)scalarRight);
            if (args.Count == 2 && args[0].Type is DataType.Number or DataType.String && args[0].CastToNumber() is { } scalarLeft && TryGetLocalVector(args[1], out var right))
                return LocalVectorValue(new Vector3((float)scalarLeft) / right);
            return LocalVectorValue(LocalVectorArgument(args, 0, "divide") / LocalVectorArgument(args, 1, "divide"));
        }));
        localVectorMetatable.Set("__unm", DynValue.NewCallback((_, args) => LocalVectorValue(-LocalVectorArgument(args, 0, "negate"))));
        localVectorMetatable.ReadOnly = true;

        var library = new Table(script);
        library.Set("zero", LocalVectorValue(Vector3.Zero));
        library.Set("one", LocalVectorValue(Vector3.One));
        library.Set("create", DynValue.NewCallback((_, args) =>
        {
            if (args.Count < 2) throw new ScriptRuntimeException("vector.create expects at least two components.");
            return LocalVectorValue(new Vector3(LocalVectorNumber(args, 0, "create"), LocalVectorNumber(args, 1, "create"),
                args.Count > 2 ? LocalVectorNumber(args, 2, "create") : 0));
        }));
        library.Set("magnitude", DynValue.NewCallback((_, args) => DynValue.NewNumber(LocalVectorArgument(args, 0, "magnitude").Length())));
        library.Set("normalize", DynValue.NewCallback((_, args) =>
        {
            var value = LocalVectorArgument(args, 0, "normalize");
            float squareLength = value.X * value.X + value.Y * value.Y + value.Z * value.Z;
            float reciprocal = 1f / MathF.Sqrt(squareLength);
            return LocalVectorValue(value * reciprocal);
        }));
        library.Set("dot", DynValue.NewCallback((_, args) => DynValue.NewNumber(Vector3.Dot(LocalVectorArgument(args, 0, "dot"), LocalVectorArgument(args, 1, "dot")))));
        library.Set("cross", DynValue.NewCallback((_, args) => LocalVectorValue(Vector3.Cross(LocalVectorArgument(args, 0, "cross"), LocalVectorArgument(args, 1, "cross")))));
        library.Set("angle", DynValue.NewCallback((_, args) =>
        {
            var a = LocalVectorArgument(args, 0, "angle");
            var b = LocalVectorArgument(args, 1, "angle");
            var cross = Vector3.Cross(a, b);
            double result = Math.Atan2(cross.Length(), Vector3.Dot(a, b));
            if (args.Count > 2 && !args[2].IsNil() && Vector3.Dot(cross, LocalVectorArgument(args, 2, "angle")) < 0) result = -result;
            return DynValue.NewNumber(result);
        }));
        foreach (var (name, operation) in new (string, Func<float, float>)[]
        {
            ("floor", MathF.Floor), ("ceil", MathF.Ceiling), ("abs", MathF.Abs), ("sign", x => x > 0 ? 1 : x < 0 ? -1 : 0)
        })
        {
            library.Set(name, DynValue.NewCallback((_, args) =>
            {
                var a = LocalVectorArgument(args, 0, name);
                return LocalVectorValue(new Vector3(operation(a.X), operation(a.Y), operation(a.Z)));
            }));
        }
        library.Set("clamp", DynValue.NewCallback((_, args) =>
        {
            var a = LocalVectorArgument(args, 0, "clamp");
            var low = LocalVectorArgument(args, 1, "clamp");
            var high = LocalVectorArgument(args, 2, "clamp");
            if (!(low.X <= high.X && low.Y <= high.Y && low.Z <= high.Z))
                throw new ScriptRuntimeException("vector.clamp has reversed or invalid bounds.");
            return LocalVectorValue(new Vector3(Math.Clamp(a.X, low.X, high.X), Math.Clamp(a.Y, low.Y, high.Y), Math.Clamp(a.Z, low.Z, high.Z)));
        }));
        foreach (var name in new[] { "min", "max" })
        {
            library.Set(name, DynValue.NewCallback((_, args) =>
            {
                var value = LocalVectorArgument(args, 0, name);
                for (int i = 1; i < args.Count; i++)
                {
                    var next = LocalVectorArgument(args, i, name);
                    bool Compare(float a, float b) => name == "min" ? b < a : b > a;
                    value = new Vector3(Compare(value.X, next.X) ? next.X : value.X, Compare(value.Y, next.Y) ? next.Y : value.Y, Compare(value.Z, next.Z) ? next.Z : value.Z);
                }
                return LocalVectorValue(value);
            }));
        }
        library.Set("lerp", DynValue.NewCallback((_, args) =>
        {
            var a = LocalVectorArgument(args, 0, "lerp");
            var b = LocalVectorArgument(args, 1, "lerp");
            var t = LocalVectorNumber(args, 2, "lerp");
            return LocalVectorValue(t == 1 ? b : a + (b - a) * t);
        }));
        library.ReadOnly = true;
        script.Globals.Set("vector", DynValue.NewTable(library));

        var globalFactory = script.DoString("""
            local originalType, originalRawset, originalError, count=type, rawset, error, select
            local originalRawequal, originalRawget, originalRawlen=rawequal, rawget, rawlen
            local originalNext, originalPairs, originalIpairs=next, pairs, ipairs
            return function(primitiveType, vectorRawEqual)
                local function tableOnly(original)
                    return function(...)
                        local primitive=primitiveType(...)
                        if primitive~=nil then originalError("expected a table, got "..primitive) end
                        return original(...)
                    end
                end
                return {
                    type=function(...)
                        if count("#",...)==0 then originalError("type expects an argument") end
                        local primitive=primitiveType(...)
                        if primitive~=nil then return primitive end
                        return originalType(...)
                    end,
                    rawset=tableOnly(originalRawset),
                    rawget=tableOnly(originalRawget),
                    rawlen=tableOnly(originalRawlen),
                    next=tableOnly(originalNext),
                    pairs=tableOnly(originalPairs),
                    ipairs=tableOnly(originalIpairs),
                    rawequal=function(...)
                        local answer=vectorRawEqual(...)
                        if answer~=nil then return answer end
                        return originalRawequal(...)
                    end
                }
            end
            """);
        var primitiveType = DynValue.NewCallback((_, args) => args.Count == 0 ? DynValue.Nil
            : TryGetLocalVector(args[0], out var ignored) ? DynValue.NewString("vector")
            : IsLocalBuffer(args[0]) ? DynValue.NewString("buffer") : DynValue.Nil);
        var rawEqual = DynValue.NewCallback((_, args) =>
        {
            var a = Vector3.Zero;
            var b = Vector3.Zero;
            bool first = args.Count > 0 && TryGetLocalVector(args[0], out a);
            bool second = args.Count > 1 && TryGetLocalVector(args[1], out b);
            if (!first && !second) return DynValue.Nil;
            if (args.Count < 2) throw new ScriptRuntimeException("rawequal expects two arguments.");
            return DynValue.NewBoolean(first && second && a.X == b.X && a.Y == b.Y && a.Z == b.Z);
        });
        var globals = script.Call(globalFactory, primitiveType, rawEqual).Table;
        foreach (var name in new[] { "type", "rawset", "rawget", "rawlen", "next", "pairs", "ipairs", "rawequal" })
            script.Globals.Set(name, globals.Get(name));

    }
}

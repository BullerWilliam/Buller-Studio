using System.Globalization;
using System.Runtime.CompilerServices;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed record Int16VectorData(int Dimensions, short X, short Y, short Z);
    private sealed record Int16RegionData(Int16VectorData Min, Int16VectorData Max);

    private readonly ConditionalWeakTable<Table, Int16VectorData> int16Vectors = new();
    private readonly ConditionalWeakTable<Table, Int16RegionData> int16Regions = new();
    private Table int16Vector2Metatable = null!;
    private Table int16Vector3Metatable = null!;
    private Table int16RegionMetatable = null!;

    private const double Int16ExactLimit = 9007199254740991d;

    private static ScriptRuntimeException Int16VectorError(string message) => new($"integer vector: {message}");

    private static short WrapInt16Component(double number)
    {
        if (!double.IsFinite(number) || Math.Abs(number) > Int16ExactLimit)
            throw Int16VectorError("component exceeds the local exact integer range.");
        if (number != Math.Truncate(number))
            throw Int16VectorError("fractional scalar product rounding is unavailable.");
        return unchecked((short)(long)number);
    }

    private static double Int16Number(DynValue value)
    {
        if (value.Type != DataType.Number || !double.IsFinite(value.Number)) throw Int16VectorError("expected a finite number.");
        return value.Number;
    }

    private static short Int16ConstructorComponent(CallbackArguments args, int index) =>
        args.Count <= index || args[index].IsNil() ? (short)0 : WrapInt16Component(Math.Floor(Int16Number(args[index])));

    private DynValue Int16VectorValue(Int16VectorData data)
    {
        var handle = new Table(script);
        int16Vectors.Add(handle, data);
        runtimeTypeTags.Add(handle, new LuaXTypeTag(data.Dimensions == 2 ? "Vector2int16" : "Vector3int16"));
        handle.MetaTable = data.Dimensions == 2 ? int16Vector2Metatable : int16Vector3Metatable;
        handle.ReadOnly = true;
        return DynValue.NewTable(handle);
    }

    private DynValue Int16VectorResult(int dimensions, double x, double y, double z = 0) =>
        Int16VectorValue(new Int16VectorData(dimensions, WrapInt16Component(x), WrapInt16Component(y), dimensions == 3 ? WrapInt16Component(z) : (short)0));

    private bool TryGetInt16Vector(DynValue value, int dimensions, out Int16VectorData data)
    {
        if (value.Type == DataType.Table && int16Vectors.TryGetValue(value.Table, out var stored) && stored.Dimensions == dimensions)
        {
            data = stored;
            return true;
        }
        data = null!;
        return false;
    }

    private Int16VectorData RequireInt16Vector(DynValue value, int dimensions)
    {
        if (TryGetInt16Vector(value, dimensions, out var data)) return data;
        throw Int16VectorError($"expected a Vector{dimensions}int16.");
    }

    private DynValue Int16VectorArithmetic(CallbackArguments args, int dimensions, char operation)
    {
        if (args.Count != 2) throw Int16VectorError("expected two operands.");
        bool hasLeft = TryGetInt16Vector(args[0], dimensions, out var left);
        bool hasRight = TryGetInt16Vector(args[1], dimensions, out var right);
        if (hasLeft && hasRight)
        {
            double Apply(short a, short b) => operation switch
            {
                '+' => a + b,
                '-' => a - b,
                '*' => a * b,
                '/' when b != 0 => Math.Floor((double)a / b),
                _ => throw Int16VectorError("division by zero.")
            };
            return Int16VectorResult(dimensions, Apply(left.X, right.X), Apply(left.Y, right.Y),
                dimensions == 3 ? Apply(left.Z, right.Z) : 0);
        }

        if (operation == '*' && (hasLeft && args[1].Type == DataType.Number || hasRight && args[0].Type == DataType.Number))
        {
            var vector = hasLeft ? left : right;
            var scalar = Int16Number(hasLeft ? args[1] : args[0]);
            return Int16VectorResult(dimensions, vector.X * scalar, vector.Y * scalar,
                dimensions == 3 ? vector.Z * scalar : 0);
        }
        if (operation == '/' && hasLeft && args[1].Type == DataType.Number)
        {
            double scalar = Int16Number(args[1]);
            if (scalar == 0) throw Int16VectorError("division by zero.");
            return Int16VectorResult(dimensions, Math.Truncate(left.X / scalar), Math.Truncate(left.Y / scalar),
                dimensions == 3 ? Math.Truncate(left.Z / scalar) : 0);
        }
        throw Int16VectorError("unsupported operand types.");
    }

    private Table CreateInt16VectorMetatable(int dimensions)
    {
        var meta = new Table(script);
        meta.Set("__index", DynValue.NewCallback((_, args) =>
        {
            var data = RequireInt16Vector(args[0], dimensions);
            if (args.Count < 2 || args[1].Type != DataType.String) return DynValue.Nil;
            return args[1].String switch
            {
                "X" or "x" => DynValue.NewNumber(data.X),
                "Y" or "y" => DynValue.NewNumber(data.Y),
                "Z" or "z" when dimensions == 3 => DynValue.NewNumber(data.Z),
                _ => DynValue.Nil
            };
        }));
        meta.Set("__eq", DynValue.NewCallback((_, args) =>
            DynValue.NewBoolean(args.Count == 2 && TryGetInt16Vector(args[0], dimensions, out var left)
                && TryGetInt16Vector(args[1], dimensions, out var right) && left == right)));
        meta.Set("__tostring", DynValue.NewCallback((_, args) =>
        {
            var data = RequireInt16Vector(args[0], dimensions);
            return DynValue.NewString(dimensions == 2
                ? $"{data.X.ToString(CultureInfo.InvariantCulture)}, {data.Y.ToString(CultureInfo.InvariantCulture)}"
                : $"{data.X.ToString(CultureInfo.InvariantCulture)}, {data.Y.ToString(CultureInfo.InvariantCulture)}, {data.Z.ToString(CultureInfo.InvariantCulture)}");
        }));
        foreach (var (name, operation) in new[] { ("__add", '+'), ("__sub", '-'), ("__mul", '*'), ("__div", '/') })
            meta.Set(name, DynValue.NewCallback((_, args) => Int16VectorArithmetic(args, dimensions, operation)));
        meta.Set("__metatable", DynValue.False);
        meta.ReadOnly = true;
        return meta;
    }

    private void InstallRobloxIntegerVectors()
    {
        int16Vector2Metatable = CreateInt16VectorMetatable(2);
        int16Vector3Metatable = CreateInt16VectorMetatable(3);
        foreach (int dimensions in new[] { 2, 3 })
        {
            var library = new Table(script);
            library.Set("new", DynValue.NewCallback((_, args) =>
            {
                if (args.Count > dimensions) throw Int16VectorError("too many vector components.");
                return Int16VectorValue(new Int16VectorData(dimensions,
                    Int16ConstructorComponent(args, 0), Int16ConstructorComponent(args, 1),
                    dimensions == 3 ? Int16ConstructorComponent(args, 2) : (short)0));
            }));
            library.ReadOnly = true;
            script.Globals.Set($"Vector{dimensions}int16", DynValue.NewTable(library));
        }

        int16RegionMetatable = new Table(script);
        int16RegionMetatable.Set("__index", DynValue.NewCallback((_, args) =>
        {
            if (args.Count != 2 || args[0].Type != DataType.Table || !int16Regions.TryGetValue(args[0].Table, out var region)
                || args[1].Type != DataType.String) return DynValue.Nil;
            return args[1].String switch
            {
                "Min" => Int16VectorValue(region.Min),
                "Max" => Int16VectorValue(region.Max),
                _ => DynValue.Nil
            };
        }));
        int16RegionMetatable.Set("__metatable", DynValue.False);
        int16RegionMetatable.ReadOnly = true;
        var regionLibrary = new Table(script);
        regionLibrary.Set("new", DynValue.NewCallback((_, args) =>
        {
            if (args.Count > 2) throw Int16VectorError("Region3int16.new expects at most two bounds.");
            var zero = new Int16VectorData(3, 0, 0, 0);
            var min = args.Count < 1 || args[0].IsNil() ? zero : RequireInt16Vector(args[0], 3);
            var max = args.Count < 2 || args[1].IsNil() ? zero : RequireInt16Vector(args[1], 3);
            var handle = new Table(script);
            int16Regions.Add(handle, new Int16RegionData(min, max));
            runtimeTypeTags.Add(handle, new LuaXTypeTag("Region3int16"));
            handle.MetaTable = int16RegionMetatable;
            handle.ReadOnly = true;
            return DynValue.NewTable(handle);
        }));
        regionLibrary.ReadOnly = true;
        script.Globals.Set("Region3int16", DynValue.NewTable(regionLibrary));
    }
}

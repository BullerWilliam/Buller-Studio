using WattleScript.Interpreter;
using WattleScript.Interpreter.Interop;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private const int SharedTableEntryLimit = 16384;
    private const int SharedTableGraphLimit = 1024;
    private const int SharedTableGraphEntryLimit = 65536;
    private const int SharedTableDepthLimit = 64;

    private readonly record struct SharedKey(string? Text, uint Number)
    {
        internal DynValue ToValue() => Text is null ? DynValue.NewNumber(Number) : DynValue.NewString(Text);
    }

    private sealed class LocalSharedTable(Script owner, long id)
    {
        internal readonly Script Owner = owner;
        internal readonly long Id = id;
        internal readonly Dictionary<SharedKey, DynValue> Entries = new();
        internal DynValue Self;
        internal bool Frozen, Updating;
    }

    private static ScriptRuntimeException SharedTableError(string message) => new($"SharedTable: {message}");

    private static SharedKey ReadSharedKey(DynValue value)
    {
        if (value.Type == DataType.String) return new SharedKey(value.String, 0);
        if (value.Type == DataType.Number && double.IsFinite(value.Number) &&
            value.Number >= 0 && value.Number <= uint.MaxValue && value.Number == Math.Truncate(value.Number))
            return new SharedKey(null, (uint)value.Number);
        throw SharedTableError("keys must be strings or nonnegative uint32 integers.");
    }

    private bool TryGetSharedTable(DynValue value, out LocalSharedTable result)
    {
        if (value.Type == DataType.UserData && value.UserData.Object is LocalSharedTable table && table.Owner == script)
        {
            result = table;
            return true;
        }
        result = null!;
        return false;
    }

    private LocalSharedTable RequireSharedTable(CallbackArguments args, int index = 0)
    {
        if (args.Count > index && TryGetSharedTable(args[index], out var table)) return table;
        throw SharedTableError("expected a local SharedTable.");
    }

    private DynValue CopySharedValue(DynValue value)
    {
        if (value.IsNil() || value.Type is DataType.Boolean or DataType.Number or DataType.String ||
            TryGetSharedTable(value, out _) || TryGetLocalVector(value, out _)) return value;

        if (TryReadVector3(value, out var vector3)) return VectorValue(VectorArray(vector3));
        if (TryReadVector2(value, out var vector2)) return Vector2Value(vector2);
        if (IsTypedValue(value, "Color3") && new[] { "R", "G", "B" }.All(name =>
            value.Table.Get(name).Type == DataType.Number && value.Table.Get(name).Number is >= 0 and <= 1) &&
            TryReadContrastColor(value, out var channels))
            return CreateColor(channels[0], channels[1], channels[2]);
        if (IsTypedValue(value, "CFrame") && cframeComponents.TryGetValue(value.Table, out var frame) &&
            frame.All(float.IsFinite))
            return MakeCFrame(frame);
        if (TryReadUDim(value, out var udim)) return CreateUDim(udim[0], udim[1]);
        if (TryReadTypedUDim2Components(value, out var udim2)) return CreateUDim2(udim2[0], udim2[1], udim2[2], udim2[3]);
        if (TryReadNumberRange(value, out var range) && range[0] <= range[1]) return NumberRangeValue(range);
        if (TryReadRectBounds(value, out var bounds)) return RectValue(bounds);
        throw SharedTableError("unsupported local value; expected primitive, supported value datatype, vector, or SharedTable.");
    }

    private static void EnsureSharedWritable(LocalSharedTable table)
    {
        if (table.Frozen) throw SharedTableError("table is frozen.");
        if (table.Updating) throw SharedTableError("reentrant mutation of an updating SharedTable is not supported.");
    }

    private void SetSharedEntry(LocalSharedTable table, SharedKey key, DynValue value)
    {
        value = CopySharedValue(value);
        if (value.IsNil()) table.Entries.Remove(key);
        else
        {
            if (table.Entries.Count >= SharedTableEntryLimit && !table.Entries.ContainsKey(key))
                throw SharedTableError("local entry limit exceeded.");
            table.Entries[key] = value;
        }
    }

    private sealed class LocalSharedTableDescriptor(LuaXRuntime runtime) : IUserDataDescriptor
    {
        public string Name => "SharedTable";
        public Type Type => typeof(LocalSharedTable);
        public string AsString(object obj) => $"SharedTable: 0x{((LocalSharedTable)obj).Id:x}";
        public bool IsTypeCompatible(Type type, object obj) => type == typeof(LocalSharedTable) && obj is LocalSharedTable;
        public DynValue Index(Script owner, object obj, DynValue index, bool direct)
        {
            var table = (LocalSharedTable)obj;
            return runtime.CopySharedValue(table.Entries.GetValueOrDefault(ReadSharedKey(index), DynValue.Nil));
        }

        public bool SetIndex(Script owner, object obj, DynValue index, DynValue value, bool direct)
        {
            var table = (LocalSharedTable)obj;
            EnsureSharedWritable(table);
            runtime.SetSharedEntry(table, ReadSharedKey(index), value);
            return true;
        }

        public DynValue MetaIndex(Script owner, object obj, string metaname)
        {
            if (metaname is not ("__iterator" or "__iter" or "__pairs")) return DynValue.Nil;
            var table = (LocalSharedTable)obj;
            return DynValue.NewCallback((_, args) =>
            {
                var entries = table.Entries.ToArray();
                int index = 0;
                var iterator = DynValue.NewCallback((_, _) =>
                {
                    if (index >= entries.Length) return DynValue.Nil;
                    var pair = entries[index++];
                    return DynValue.NewTuple(pair.Key.ToValue(), runtime.CopySharedValue(pair.Value));
                });
                return DynValue.NewTuple(iterator, DynValue.Nil, DynValue.Nil);
            });
        }
    }

    private void InstallRobloxSharedTable()
    {
        var descriptor = new LocalSharedTableDescriptor(this);
        var protectedUpdate = script.DoString("return function(f, v) local ok, value = pcall(f, v); return ok, value end");
        long nextId = 0;
        LocalSharedTable New()
        {
            var table = new LocalSharedTable(script, ++nextId);
            table.Self = UserData.Create(table, descriptor);
            return table;
        }

        DynValue Import(Table input)
        {
            var seen = new Dictionary<Table, LocalSharedTable>(ReferenceEqualityComparer.Instance);
            int total = 0;
            LocalSharedTable Convert(Table source, int depth)
            {
                if (seen.TryGetValue(source, out var existing)) return existing;
                if (depth > SharedTableDepthLimit || seen.Count >= SharedTableGraphLimit)
                    throw SharedTableError("local import graph limit exceeded.");
                var result = New();
                seen.Add(source, result);
                foreach (var pair in source.Pairs)
                {
                    if (++total > SharedTableGraphEntryLimit) throw SharedTableError("local import entry graph limit exceeded.");
                    var key = ReadSharedKey(pair.Key);
                    var value = pair.Value;
                    if (value.Type == DataType.Table && !TryGetLocalVector(value, out _) &&
                        !runtimeTypeTags.TryGetValue(value.Table, out _))
                        value = Convert(value.Table, depth + 1).Self;
                    SetSharedEntry(result, key, value);
                }
                return result;
            }
            return Convert(input, 0).Self;
        }

        DynValue Clone(LocalSharedTable input, bool deep, bool freeze)
        {
            var seen = new Dictionary<LocalSharedTable, LocalSharedTable>(ReferenceEqualityComparer.Instance);
            int total = 0;
            LocalSharedTable Copy(LocalSharedTable source, int depth)
            {
                if (seen.TryGetValue(source, out var existing)) return existing;
                if (depth > SharedTableDepthLimit || seen.Count >= SharedTableGraphLimit)
                    throw SharedTableError("local clone graph limit exceeded.");
                var result = New();
                seen.Add(source, result);
                foreach (var pair in source.Entries)
                {
                    if (++total > SharedTableGraphEntryLimit) throw SharedTableError("local clone entry graph limit exceeded.");
                    var value = pair.Value;
                    if (deep && TryGetSharedTable(value, out var nested)) value = Copy(nested, depth + 1).Self;
                    result.Entries.Add(pair.Key, value);
                }
                result.Frozen = freeze;
                return result;
            }
            return Copy(input, 0).Self;
        }

        bool Deep(CallbackArguments args)
        {
            if (args.Count < 2 || args[1].IsNil()) return false;
            if (args[1].Type != DataType.Boolean) throw SharedTableError("deep clone flag must be boolean.");
            return args[1].Boolean;
        }

        var library = new Table(script);
        library.Set("new", DynValue.NewCallback((_, args) =>
        {
            if (args.Count == 0 || args[0].IsNil()) return New().Self;
            if (args[0].Type != DataType.Table || runtimeTypeTags.TryGetValue(args[0].Table, out var ignored))
                throw SharedTableError("new expects an ordinary table.");
            return Import(args[0].Table);
        }));
        library.Set("size", DynValue.NewCallback((_, args) => DynValue.NewNumber(RequireSharedTable(args).Entries.Count)));
        library.Set("isFrozen", DynValue.NewCallback((_, args) => DynValue.NewBoolean(RequireSharedTable(args).Frozen)));
        library.Set("clone", DynValue.NewCallback((_, args) => Clone(RequireSharedTable(args), Deep(args), false)));
        library.Set("cloneAndFreeze", DynValue.NewCallback((_, args) => Clone(RequireSharedTable(args), Deep(args), true)));
        library.Set("clear", DynValue.NewCallback((_, args) =>
        {
            var table = RequireSharedTable(args);
            EnsureSharedWritable(table);
            table.Entries.Clear();
            return DynValue.Void;
        }));
        library.Set("increment", DynValue.NewCallback((_, args) =>
        {
            var table = RequireSharedTable(args);
            EnsureSharedWritable(table);
            if (args.Count < 3 || args[2].Type != DataType.Number)
                throw SharedTableError("increment expects a key and numeric delta.");
            var key = ReadSharedKey(args[1]);
            if (!table.Entries.TryGetValue(key, out var old) || old.Type != DataType.Number)
                throw SharedTableError("increment requires an existing numeric value.");
            SetSharedEntry(table, key, DynValue.NewNumber(old.Number + args[2].Number));
            return old;
        }));
        library.Set("update", DynValue.NewCallback((_, args) =>
        {
            var table = RequireSharedTable(args);
            EnsureSharedWritable(table);
            if (args.Count < 3 || args[2].Type is not (DataType.Function or DataType.ClrFunction))
                throw SharedTableError("update expects a key and callback.");
            var key = ReadSharedKey(args[1]);
            DynValue result;
            table.Updating = true;
            try
            {
                var call = script.Call(protectedUpdate, args[2], CopySharedValue(table.Entries.GetValueOrDefault(key, DynValue.Nil)));
                if (call.Type != DataType.Tuple || call.Tuple.Length < 2)
                    throw SharedTableError("update callback did not complete locally.");
                if (!call.Tuple[0].Boolean)
                    throw SharedTableError(call.Tuple[1].CastToString() ?? "update callback failed.");
                result = call.Tuple[1];
            }
            finally { table.Updating = false; }
            SetSharedEntry(table, key, result);
            return DynValue.Void;
        }));
        library.ReadOnly = true;
        script.Globals.Set("SharedTable", DynValue.NewTable(library));
    }
}

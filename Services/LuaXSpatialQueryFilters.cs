using System.Runtime.CompilerServices;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed class LocalSpatialFilterLists
    {
        internal DynValue[] Legacy = [];
        internal DynValue[]? Include;
        internal DynValue[]? Exclude;
        internal double Tolerance;
    }

    private sealed record SpatialQueryFilter(HashSet<string>? Included, HashSet<string> Excluded)
    {
        internal bool Matches(string id) => !Excluded.Contains(id) && (Included is null || Included.Contains(id));
    }

    private readonly ConditionalWeakTable<Table, LocalSpatialFilterLists> spatialFilterLists = new();
    private const int SpatialFilterRootLimit = 4096;

    private DynValue[] ReadSpatialFilterArray(DynValue value)
    {
        if (value.Type != DataType.Table || runtimeTypeTags.TryGetValue(value.Table, out _))
            throw new ScriptRuntimeException("Spatial filter expects an array of local Instances.");
        int count = value.Table.Length;
        if (count > SpatialFilterRootLimit) throw new ScriptRuntimeException("Spatial filter exceeds local root limit.");
        if (value.Table.Pairs.Any(pair => pair.Key.Type != DataType.Number || pair.Key.Number != Math.Truncate(pair.Key.Number)
            || pair.Key.Number < 1 || pair.Key.Number > count))
            throw new ScriptRuntimeException("Spatial filter expects a dense array.");
        var result = new DynValue[count];
        for (int i = 0; i < count; i++)
        {
            var item = value.Table.Get(i + 1);
            if (ReadLiveInstance(item) is null) throw new ScriptRuntimeException("Spatial filter expects live local Instances.");
            result[i] = item;
        }
        return result;
    }

    private DynValue SpatialFilterSnapshot(DynValue[]? values)
    {
        if (values is null) return DynValue.Nil;
        var result = new Table(script);
        for (int i = 0; i < values.Length; i++) result.Set(i + 1, values[i]);
        return DynValue.NewTable(result);
    }

    private void InstallSpatialFilterMembers(Table parameters)
    {
        var lists = new LocalSpatialFilterLists();
        bool overlap = IsTypedValue(DynValue.NewTable(parameters), "OverlapParams");
        spatialFilterLists.Add(parameters, lists);
        var meta = new Table(script);
        meta.Set("__index", DynValue.NewCallback((_, args) =>
        {
            if (args.Count != 2 || args[0].Type != DataType.Table || !ReferenceEquals(args[0].Table, parameters)
                || args[1].Type != DataType.String) return DynValue.Nil;
            return args[1].String switch
            {
                "FilterDescendantsInstances" => SpatialFilterSnapshot(lists.Legacy),
                "IncludeInstances" => SpatialFilterSnapshot(lists.Include),
                "ExcludeInstances" => SpatialFilterSnapshot(lists.Exclude),
                "Tolerance" when overlap => DynValue.NewNumber(lists.Tolerance),
                _ => DynValue.Nil
            };
        }));
        meta.Set("__newindex", DynValue.NewCallback((_, args) =>
        {
            if (args.Count != 3 || args[0].Type != DataType.Table || !ReferenceEquals(args[0].Table, parameters)
                || args[1].Type != DataType.String) throw new ScriptRuntimeException("Invalid spatial parameter receiver or field.");
            switch (args[1].String)
            {
                case "FilterDescendantsInstances": lists.Legacy = ReadSpatialFilterArray(args[2]); break;
                case "IncludeInstances": lists.Include = args[2].IsNil() ? null : ReadSpatialFilterArray(args[2]); break;
                case "ExcludeInstances": lists.Exclude = args[2].IsNil() ? null : ReadSpatialFilterArray(args[2]); break;
                case "Tolerance" when overlap:
                    if (args[2].Type != DataType.Number || !double.IsFinite(args[2].Number))
                        throw new ScriptRuntimeException("OverlapParams.Tolerance expects a finite number.");
                    lists.Tolerance = Math.Clamp(args[2].Number, 0, .05);
                    break;
                default: parameters.Set(args[1].String, args[2]); break;
            }
            return DynValue.Void;
        }));
        meta.Set("__metatable", DynValue.False);
        meta.ReadOnly = true;
        parameters.MetaTable = meta;
        parameters.Set("BruteForceAllSlow", DynValue.False);
        parameters.Set("AddToFilter", DynValue.NewCallback((_, args) =>
        {
            if (args.Count != 2 || args[0].Type != DataType.Table || !ReferenceEquals(args[0].Table, parameters))
                throw new ScriptRuntimeException("AddToFilter expects its spatial parameter and an Instance or array.");
            DynValue[] additions = ReadLiveInstance(args[1]) is not null ? [args[1]] : ReadSpatialFilterArray(args[1]);
            if (lists.Legacy.Length + additions.Length > SpatialFilterRootLimit)
                throw new ScriptRuntimeException("Spatial filter exceeds local root limit.");
            lists.Legacy = [.. lists.Legacy, .. additions];
            return DynValue.Void;
        }));
    }

    private float ReadSpatialTolerance(Table parameters) => spatialFilterLists.TryGetValue(parameters, out var lists) ? (float)lists.Tolerance : 0;

    private bool TryGetSpatialQueryFilter(Table parameters, out SpatialQueryFilter filter)
    {
        filter = new SpatialQueryFilter(null, new HashSet<string>(StringComparer.Ordinal));
        if (!spatialFilterLists.TryGetValue(parameters, out var lists)) return false;
        HashSet<string> Expand(DynValue[] roots)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in roots)
            {
                if (ReadLiveInstance(item) is not { } root) continue;
                ids.Add(root.Id);
                foreach (var descendant in GameProjectStore.Flatten(root.Children)) ids.Add(descendant.Id);
            }
            return ids;
        }
        if (lists.Include is not null || lists.Exclude is not null)
        {
            filter = new SpatialQueryFilter(lists.Include is null ? null : Expand(lists.Include),
                lists.Exclude is null ? new HashSet<string>(StringComparer.Ordinal) : Expand(lists.Exclude));
            return true;
        }
        var legacy = Expand(lists.Legacy);
        switch (parameters.Get("FilterType").CastToString())
        {
            case "Exclude": filter = new SpatialQueryFilter(null, legacy); return true;
            case "Include": filter = new SpatialQueryFilter(legacy, new HashSet<string>(StringComparer.Ordinal)); return true;
            default: return false;
        }
    }
}

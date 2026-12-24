using System.Runtime.CompilerServices;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly ConditionalWeakTable<Table, object> introspectionEnumHandles = new();
    private bool IsIntrospectionEnumHandle(Table table) => introspectionEnumHandles.TryGetValue(table, out _);

    private void InstallLocalEnumIntrospection(string name, Table group, IReadOnlyList<(string Name, int Value, Table Item)> entries)
    {
        if (!runtimeTypeTags.TryGetValue(group, out _)) runtimeTypeTags.Add(group, new LuaXTypeTag("Enum"));
        introspectionEnumHandles.Add(group, new object());
        var nameLookup = new Dictionary<string, DynValue>(StringComparer.Ordinal);
        var valueLookup = new Dictionary<int, DynValue>();
        foreach (var (itemName, itemValue, item) in entries)
        {
            var value = DynValue.NewTable(item);
            nameLookup.Add(itemName, value);
            valueLookup.TryAdd(itemValue, value);
            introspectionEnumHandles.Add(item, new object());
            if (item.MetaTable is null)
            {
                var meta = new Table(script);
                meta.Set("__metatable", DynValue.False);
                meta.Set("__tostring", DynValue.NewCallback((_, args) =>
                {
                    if (args.Count != 1 || args[0].Type != DataType.Table || !ReferenceEquals(args[0].Table, item))
                        throw new ScriptRuntimeException("invalid EnumItem receiver.");
                    return DynValue.NewString($"Enum.{name}.{itemName}");
                }));
                meta.ReadOnly = true;
                item.MetaTable = meta;
            }
            item.ReadOnly = true;
        }
        var groupMeta = new Table(script);
        groupMeta.Set("__metatable", DynValue.False);
        groupMeta.Set("__tostring", DynValue.NewCallback((_, args) =>
        {
            RequireReceiver(args, 1);
            return DynValue.NewString(name);
        }));
        groupMeta.ReadOnly = true;
        group.MetaTable = groupMeta;
        void RequireReceiver(CallbackArguments args, int count)
        {
            if (args.Count != count || args[0].Type != DataType.Table || !ReferenceEquals(args[0].Table, group))
                throw new ScriptRuntimeException($"Enum.{name}: invalid receiver or argument count.");
        }
        group.Set("GetEnumItems", DynValue.NewCallback((_, args) =>
        {
            RequireReceiver(args, 1);
            var result = new Table(script);
            for (int i = 0; i < entries.Count; i++) result.Set(i + 1, DynValue.NewTable(entries[i].Item));
            return DynValue.NewTable(result);
        }));
        group.Set("FromName", DynValue.NewCallback((_, args) =>
        {
            RequireReceiver(args, 2);
            if (args[1].Type != DataType.String) throw new ScriptRuntimeException("Enum:FromName expects a string.");
            return nameLookup.TryGetValue(args[1].String, out var item) ? item : DynValue.Nil;
        }));
        group.Set("FromValue", DynValue.NewCallback((_, args) =>
        {
            RequireReceiver(args, 2);
            if (args[1].Type != DataType.Number) throw new ScriptRuntimeException("Enum:FromValue expects a number.");
            double value = args[1].Number;
            if (!double.IsFinite(value) || value != Math.Truncate(value) || value < int.MinValue || value > int.MaxValue)
                return DynValue.Nil;
            return valueLookup.TryGetValue((int)value, out var item) ? item : DynValue.Nil;
        }));
        group.ReadOnly = true;
    }
}

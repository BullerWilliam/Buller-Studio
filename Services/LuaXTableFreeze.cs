using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallLuauTableFreeze()
    {
        if (script.Globals.Get("table").Type != DataType.Table) return;
        var library = script.Globals.Get("table").Table;
        library.Set("freeze", DynValue.NewCallback((_, args) =>
        {
            if (args.Count == 0) throw new ScriptRuntimeException("table.freeze expects a table.");
            var table = RequireLuauTable(args[0], "freeze");
            if (table.ReadOnly) throw new ScriptRuntimeException("table is already frozen.");
            if (table.MetaTable is { } meta)
            {
                if (!meta.Get("__metatable").IsNil())
                    throw new ScriptRuntimeException("cannot freeze a table with a protected metatable.");
                if (!meta.Get("__newindex").IsNil())
                    throw new ScriptRuntimeException("local table.freeze does not support __newindex forwarding.");
            }
            table.ReadOnly = true;
            return args[0];
        }));
        library.Set("isfrozen", DynValue.NewCallback((_, args) =>
        {
            if (args.Count == 0) throw new ScriptRuntimeException("table.isfrozen expects a table.");
            return DynValue.NewBoolean(RequireLuauTable(args[0], "isfrozen").ReadOnly);
        }));

        var guard = DynValue.NewCallback((_, args) =>
        {
            if (args.Count > 0 && args[0].Type == DataType.Table && args[0].Table.ReadOnly
                && (!runtimeTypeTags.TryGetValue(args[0].Table, out var tag) || tag.Name is "Content" or "InstanceHandle" || IsCatalogEnumHandle(args[0].Table) || IsIntrospectionEnumHandle(args[0].Table)))
                throw new ScriptRuntimeException("cannot modify a frozen table.");
            return DynValue.Void;
        });
        var factory = script.DoString("""
            return function(original, validate)
                return function(...)
                    validate(...)
                    return original(...)
                end
            end
            """);
        foreach (var name in new[] { "rawset", "setmetatable" })
        {
            var original = script.Globals.Get(name);
            if (original.Type is DataType.Function or DataType.ClrFunction)
                script.Globals.Set(name, script.Call(factory, original, guard));
        }
        foreach (var name in new[] { "insert", "remove", "sort" })
        {
            var original = library.Get(name);
            if (original.Type is DataType.Function or DataType.ClrFunction)
                library.Set(name, script.Call(factory, original, guard));
        }
    }
}

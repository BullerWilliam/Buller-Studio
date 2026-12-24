using System.Runtime.CompilerServices;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed record LocalDockWidgetInfo(int DockState, bool Enabled, bool OverrideRestore,
        int FloatingWidth, int FloatingHeight, int MinimumWidth, int MinimumHeight);

    private static ScriptRuntimeException DockWidgetInfoError(string message) => new($"DockWidgetPluginGuiInfo: {message}");

    private void InstallDockWidgetInfo(Table enumTable)
    {
        string[] names = ["Top", "Bottom", "Left", "Right", "Float"];
        var states = new Table(script);
        var stateIdentity = new Dictionary<Table, int>();
        var stateMeta = new Table(script);
        stateMeta.Set("__index", DynValue.NewCallback((_, args) =>
        {
            if (args.Count != 2 || args[0].Type != DataType.Table || args[1].Type != DataType.String ||
                !stateIdentity.TryGetValue(args[0].Table, out int index)) return DynValue.Nil;
            return args[1].String switch
            {
                "Name" => DynValue.NewString(names[index]),
                "Value" => DynValue.NewNumber(index),
                "EnumType" => DynValue.NewTable(states),
                _ => DynValue.Nil
            };
        }));
        stateMeta.Set("__tostring", DynValue.NewCallback((_, args) =>
            DynValue.NewString("Enum.InitialDockState." + names[stateIdentity[args[0].Table]])));
        stateMeta.Set("__metatable", DynValue.False);
        stateMeta.ReadOnly = true;
        runtimeTypeTags.Add(states, new LuaXTypeTag("Enum"));
        var entries = new List<(string Name, int Value, Table Item)>();
        for (int i = 0; i < names.Length; i++)
        {
            var state = new Table(script);
            stateIdentity.Add(state, i);
            runtimeTypeTags.Add(state, new LuaXTypeTag("EnumItem"));
            state.MetaTable = stateMeta;
            states.Set(names[i], DynValue.NewTable(state));
            entries.Add((names[i], i, state));
        }
        InstallLocalEnumIntrospection("InitialDockState", states, entries);
        enumTable.Set("InitialDockState", DynValue.NewTable(states));

        var values = new ConditionalWeakTable<Table, LocalDockWidgetInfo>();
        var meta = new Table(script);
        meta.Set("__index", DynValue.NewCallback((_, args) =>
        {
            if (args.Count != 2 || args[0].Type != DataType.Table || args[1].Type != DataType.String ||
                !values.TryGetValue(args[0].Table, out var value)) return DynValue.Nil;
            return args[1].String switch
            {
                "InitialEnabled" => DynValue.NewBoolean(value.Enabled),
                "InitialEnabledShouldOverrideRestore" => DynValue.NewBoolean(value.OverrideRestore),
                "FloatingXSize" => DynValue.NewNumber(value.FloatingWidth),
                "FloatingYSize" => DynValue.NewNumber(value.FloatingHeight),
                "MinWidth" => DynValue.NewNumber(value.MinimumWidth),
                "MinHeight" => DynValue.NewNumber(value.MinimumHeight),
                _ => DynValue.Nil
            };
        }));
        meta.Set("__eq", DynValue.NewCallback((_, args) => DynValue.NewBoolean(
            args.Count == 2 && args[0].Type == DataType.Table && args[1].Type == DataType.Table &&
            values.TryGetValue(args[0].Table, out var left) && values.TryGetValue(args[1].Table, out var right) && left == right)));
        meta.Set("__metatable", DynValue.False);
        meta.ReadOnly = true;

        var library = new Table(script);
        library.Set("new", DynValue.NewCallback((_, args) =>
        {
            if (args.Count > 7) throw DockWidgetInfoError("expected at most seven arguments.");
            int state = 3;
            if (args.Count > 0 && !args[0].IsNil() &&
                (args[0].Type != DataType.Table || !stateIdentity.TryGetValue(args[0].Table, out state)))
                throw DockWidgetInfoError("expected an InitialDockState enum item.");
            bool Bool(int index)
            {
                if (args.Count <= index || args[index].IsNil()) return false;
                if (args[index].Type != DataType.Boolean) throw DockWidgetInfoError("expected a boolean flag.");
                return args[index].Boolean;
            }
            int Size(int index)
            {
                if (args.Count <= index || args[index].IsNil()) return 0;
                var argument = args[index];
                if (argument.Type != DataType.Number || !double.IsFinite(argument.Number) ||
                    argument.Number < 0 || argument.Number > int.MaxValue || argument.Number != Math.Truncate(argument.Number))
                    throw DockWidgetInfoError("expected a nonnegative integral pixel size in the local Int32 range.");
                return (int)argument.Number;
            }
            var value = new LocalDockWidgetInfo(state, Bool(1), Bool(2), Size(3), Size(4), Size(5), Size(6));
            var handle = new Table(script);
            values.Add(handle, value);
            runtimeTypeTags.Add(handle, new LuaXTypeTag("DockWidgetPluginGuiInfo"));
            handle.MetaTable = meta;
            handle.ReadOnly = true;
            return DynValue.NewTable(handle);
        }));
        library.ReadOnly = true;
        script.Globals.Set("DockWidgetPluginGuiInfo", DynValue.NewTable(library));
    }
}

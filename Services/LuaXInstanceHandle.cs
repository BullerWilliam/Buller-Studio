using System.Runtime.CompilerServices;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed record InstanceHandleIdentity(long Id);
    private sealed record LocalInstanceHandle(Script Owner, long Identity, WeakReference<Table>? Target);
    private readonly ConditionalWeakTable<Table, InstanceHandleIdentity> handleTargetIdentities = new();
    private readonly ConditionalWeakTable<Table, LocalInstanceHandle> instanceHandles = new();
    private long nextHandleIdentity;

    private static ScriptRuntimeException InstanceHandleError(string message) => new($"InstanceHandle: {message}");

    private bool IsHandleTarget(Table table)
    {
        if (ReadLiveInstance(DynValue.NewTable(table)) is not null) return true;
        if (dataModelRootInstances?.Contains(table) == true) return true;
        var game = script.Globals.Get("game");
        return game.Type == DataType.Table && ReferenceEquals(game.Table, table);
    }

    private bool TryGetInstanceHandle(DynValue value, out LocalInstanceHandle handle)
    {
        if (value.Type == DataType.Table && instanceHandles.TryGetValue(value.Table, out var stored) &&
            ReferenceEquals(stored.Owner, script))
        {
            handle = stored;
            return true;
        }
        handle = null!;
        return false;
    }

    private LocalInstanceHandle HandleReceiver(CallbackArguments args)
    {
        if (args.Count > 0 && TryGetInstanceHandle(args[0], out var handle)) return handle;
        throw InstanceHandleError("expected an InstanceHandle receiver.");
    }

    private DynValue ResolveInstanceHandle(LocalInstanceHandle handle)
    {
        if (handle.Target is not null && handle.Target.TryGetTarget(out var table) && IsHandleTarget(table))
            return DynValue.NewTable(table);
        return DynValue.Nil;
    }

    private void InstallRobloxInstanceHandle()
    {
        var methods = new Table(script);
        methods.Set("Get", DynValue.NewCallback((_, args) =>
        {
            if (args.Count != 1) throw InstanceHandleError("Get expects no arguments.");
            return ResolveInstanceHandle(HandleReceiver(args));
        }));
        var validate = DynValue.NewCallback((_, args) =>
        {
            HandleReceiver(args);
            if (args.Count > 2) throw InstanceHandleError("Wait expects an optional timeout.");
            if (args.Count < 2 || args[1].IsNil()) return DynValue.Nil;
            if (args[1].Type != DataType.Number || !double.IsFinite(args[1].Number) || args[1].Number <= 0)
                throw InstanceHandleError("timeout must be a positive finite number.");
            return args[1];
        });
        var lookup = DynValue.NewCallback((_, args) =>
        {
            var handle = HandleReceiver(args);
            return DynValue.NewTuple(ResolveInstanceHandle(handle), DynValue.NewBoolean(handle.Target is null));
        });
        var factory = script.DoString("""
            return function(validate, lookup)
                return function(...)
                    local timeout = validate(...)
                    local handle = ...
                    local elapsed = 0
                    while true do
                        local target, empty = lookup(handle)
                        if target ~= nil or empty then return target end
                        if timeout ~= nil and elapsed >= timeout then return nil end
                        local step = coroutine.yield()
                        elapsed = elapsed + (type(step) == "number" and step or 0.05)
                    end
                end
            end
            """);
        methods.Set("Wait", script.Call(factory, validate, lookup));
        methods.ReadOnly = true;

        var meta = new Table(script);
        meta.Set("__index", DynValue.NewTable(methods));
        meta.Set("__eq", DynValue.NewCallback((_, args) =>
            DynValue.NewBoolean(args.Count == 2 && TryGetInstanceHandle(args[0], out var left) &&
                TryGetInstanceHandle(args[1], out var right) && left.Identity == right.Identity)));
        meta.Set("__metatable", DynValue.False);
        meta.ReadOnly = true;
        var library = new Table(script);
        library.Set("new", DynValue.NewCallback((_, args) =>
        {
            if (args.Count > 1) throw InstanceHandleError("new expects an optional Instance.");
            LocalInstanceHandle handle;
            if (args.Count == 0 || args[0].IsNil()) handle = new LocalInstanceHandle(script, 0, null);
            else
            {
                if (args[0].Type != DataType.Table || !IsHandleTarget(args[0].Table))
                    throw InstanceHandleError("expected a live local Instance or nil.");
                var target = args[0].Table;
                var identity = handleTargetIdentities.GetValue(target, _ => new InstanceHandleIdentity(++nextHandleIdentity));
                handle = new LocalInstanceHandle(script, identity.Id, new WeakReference<Table>(target));
            }
            var value = new Table(script) { MetaTable = meta, ReadOnly = true };
            instanceHandles.Add(value, handle);
            runtimeTypeTags.Add(value, new LuaXTypeTag("InstanceHandle"));
            return DynValue.NewTable(value);
        }));
        library.ReadOnly = true;
        script.Globals.Set("InstanceHandle", DynValue.NewTable(library));
    }
}

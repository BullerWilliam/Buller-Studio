using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private Table CreateLocalSharedTableRegistry()
    {
        const int registrationLimit = 1024;
        var entries = new Dictionary<string, DynValue>(StringComparer.Ordinal);
        var constructor = script.Globals.Get("SharedTable").Table.Get("new");
        var service = new Table(script);
        runtimeTypeTags.Add(service, new LuaXTypeTag("SharedTableRegistry"));
        service.Set("Name", DynValue.NewString("SharedTableRegistry"));
        service.Set("ClassName", DynValue.NewString("SharedTableRegistry"));

        string Name(CallbackArguments args, int index)
        {
            if (args.Count <= index || args[index].Type != DataType.String || args[index].String.Length > 1024)
                throw new ScriptRuntimeException("SharedTableRegistry expects a string name of at most 1024 local characters.");
            return args[index].String;
        }
        void EnsureCapacity(string name)
        {
            if (!entries.ContainsKey(name) && entries.Count >= registrationLimit)
                throw new ScriptRuntimeException("SharedTableRegistry local registration limit reached.");
        }

        service.Set("IsA", DynValue.NewCallback((_, args) =>
        {
            int index = GetServiceMethodArgumentIndex(service, args);
            return DynValue.NewBoolean(args.Count == index + 1 && args[index].Type == DataType.String &&
                args[index].String is "Object" or "Instance" or "SharedTableRegistry");
        }));
        service.Set("GetSharedTable", DynValue.NewCallback((context, args) =>
        {
            int index = GetServiceMethodArgumentIndex(service, args);
            if (args.Count != index + 1) throw new ScriptRuntimeException("GetSharedTable expects a name.");
            string name = Name(args, index);
            if (entries.TryGetValue(name, out var existing)) return existing;
            EnsureCapacity(name);
            var value = context.Call(constructor);
            if (!TryGetSharedTable(value, out var ignored)) throw new ScriptRuntimeException("SharedTableRegistry could not create a local SharedTable.");
            entries.Add(name, value);
            return value;
        }));
        service.Set("SetSharedTable", DynValue.NewCallback((_, args) =>
        {
            int index = GetServiceMethodArgumentIndex(service, args);
            if (args.Count != index + 2) throw new ScriptRuntimeException("SetSharedTable expects a name and a SharedTable or nil.");
            string name = Name(args, index);
            var value = args[index + 1];
            if (value.IsNil()) entries.Remove(name);
            else
            {
                if (!TryGetSharedTable(value, out var ignored)) throw new ScriptRuntimeException("SetSharedTable expects a local SharedTable or nil.");
                EnsureCapacity(name);
                entries[name] = value;
            }
            return DynValue.Void;
        }));
        service.ReadOnly = true;
        return service;
    }
}

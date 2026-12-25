using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private Table CreateLocalMatchmakingService()
    {
        var service = new Table(script);
        runtimeTypeTags.Add(service, new LuaXTypeTag("MatchmakingService"));
        service.Set("Name", DynValue.NewString("MatchmakingService"));
        service.Set("ClassName", DynValue.NewString("MatchmakingService"));
        var attributes = new Dictionary<string, DynValue>(StringComparer.Ordinal);
        var schema = new Dictionary<string, DataType>(StringComparer.Ordinal);
        bool IsServerStudio()
        {
            var scriptNode = currentGameScript is { } current ? FindScriptNode(current.Id) : null;
            return isStudio && (scriptNode is null || IsServerScriptContext(scriptNode));
        }
        DynValue Failure(string message, bool getter = false) => DynValue.NewTuple(getter ? DynValue.Nil : DynValue.False, DynValue.NewString(message));
        bool ReadAttributeDictionary(DynValue value, out Dictionary<string, DynValue> result, out string error)
        {
            result = new Dictionary<string, DynValue>(StringComparer.Ordinal);
            error = string.Empty;
            if (value.Type != DataType.Table) { error = "serverAttributes must be a dictionary."; return false; }
            var pairCount = 0;
            foreach (var pair in value.Table.Pairs)
            {
                pairCount++;
                if (pair.Key.Type != DataType.String || string.IsNullOrWhiteSpace(pair.Key.String) || pair.Key.String.Length > 64)
                { error = "serverAttributes keys must be non-empty strings of at most 64 characters."; return false; }
                if (!result.TryAdd(pair.Key.String, pair.Value))
                { error = $"server attribute '{pair.Key.String}' is declared more than once."; return false; }
                if (pair.Value.Type is not (DataType.String or DataType.Number or DataType.Boolean)
                    || pair.Value.Type == DataType.Number && !double.IsFinite(pair.Value.Number))
                { error = $"server attribute '{pair.Key.String}' must be a finite number, string, or boolean."; return false; }
            }
            if (pairCount > 5) { error = "Studio matchmaking supports at most five server attributes."; return false; }
            return true;
        }
        service.Set("InitializeServerAttributesForStudio", DynValue.NewCallback((_, args) =>
        {
            var index = GetServiceMethodArgumentIndex(service, args);
            if (args.Count != index + 1) return Failure("InitializeServerAttributesForStudio expects exactly one dictionary.");
            if (!IsServerStudio()) return Failure("InitializeServerAttributesForStudio is available only in a Studio server script.");
            if (!ReadAttributeDictionary(args[index], out var next, out var error)) return Failure(error);
            attributes.Clear(); schema.Clear();
            foreach (var pair in next) { attributes[pair.Key] = pair.Value; schema[pair.Key] = pair.Value.Type; }
            return DynValue.NewTuple(DynValue.NewBoolean(true), DynValue.Nil);
        }));
        service.Set("GetServerAttribute", DynValue.NewCallback((_, args) =>
        {
            var index = GetServiceMethodArgumentIndex(service, args);
            if (args.Count != index + 1 || args[index].Type != DataType.String || args[index].String.Length == 0) return Failure("GetServerAttribute expects exactly one non-empty name.",true);
            if (!IsServerStudio()) return Failure("GetServerAttribute is available only in a Studio server script.",true);
            return attributes.TryGetValue(args[index].String, out var value)
                ? DynValue.NewTuple(value, DynValue.Nil)
                : DynValue.NewTuple(DynValue.Nil, DynValue.NewString("server attribute was not initialized."));
        }));
        service.Set("SetServerAttribute", DynValue.NewCallback((_, args) =>
        {
            var index = GetServiceMethodArgumentIndex(service, args);
            if (args.Count != index + 2 || args[index].Type != DataType.String || args[index].String.Length == 0)
                return Failure("SetServerAttribute expects exactly a name and value.");
            if (!IsServerStudio()) return Failure("SetServerAttribute is available only in a Studio server script.");
            var name = args[index].String; var value = args[index + 1];
            if (name.Length > 64 || value.Type is not (DataType.String or DataType.Number or DataType.Boolean)
                || value.Type == DataType.Number && !double.IsFinite(value.Number))
                return Failure("server attribute must have a valid name and finite number, string, or boolean value.");
            if (!schema.TryGetValue(name, out var declaredType)) return Failure("server attribute was not declared by InitializeServerAttributesForStudio.");
            if (declaredType != value.Type) return Failure("server attribute value type does not match its declared schema type.");
            attributes[name] = value;
            return DynValue.NewTuple(DynValue.NewBoolean(true), DynValue.Nil);
        }));
        return service;
    }
}

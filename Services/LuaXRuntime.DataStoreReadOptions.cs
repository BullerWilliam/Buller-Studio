using BullerStudio.Models;
using System.Text.Json.Nodes;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static string? DataStoreReadOptionProperty(SceneNode node, string name)
    {
        if (node.Type == "DataStoreGetOptions" && name.Equals("UseCache", StringComparison.OrdinalIgnoreCase)) return "UseCache";
        if (node.Type == "DataStoreOptions" && name.Equals("AllScopes", StringComparison.OrdinalIgnoreCase)) return "AllScopes";
        return null;
    }

    private static DynValue GetDataStoreReadOption(SceneNode node, string property) =>
        DynValue.NewBoolean(property == "UseCache" ? node.DataStoreUseCache ?? true : node.DataStoreAllScopes);

    private DynValue SetDataStoreReadOption(SceneNode node, string property, DynValue value)
    {
        if (!instances.ContainsKey(node.Id)) return DynValue.Nil;
        if (value.Type != DataType.Boolean) throw new ScriptRuntimeException("DataStore option must be a boolean.");
        if (GetDataStoreReadOption(node, property).Boolean == value.Boolean) return DynValue.Nil;
        if (property == "UseCache") node.DataStoreUseCache = value.Boolean;
        else node.DataStoreAllScopes = value.Boolean;
        NotifyPropertyChanged(node, property, value);
        return DynValue.Nil;
    }

    private void InstallDataStoreReadOptions(SceneNode node, Table instance)
    {
        instance.Set("SetExperimentalFeatures", DynValue.NewCallback((_, args) =>
        {
            var index = SearchArgumentIndex(instance, args);
            if (!IsLiveInstance(node, instance)) return DynValue.Nil;
            if (args.Count != index + 1 || args[index].Type != DataType.Table
                || args[index].Table.Pairs.Any(pair => pair.Key.Type != DataType.String))
                throw new ScriptRuntimeException("SetExperimentalFeatures expects a dictionary with string keys.");
            var value = args[index];
            var budget = 4096;
            try
            {
                ValidateTeleportData(value, new HashSet<Table>(ReferenceEqualityComparer.Instance), 0, ref budget);
            }
            catch (ScriptRuntimeException)
            {
                throw new ScriptRuntimeException("Experimental features must contain plain, acyclic, JSON-compatible values.");
            }
            var json = ToJsonNode(value, new HashSet<Table>(ReferenceEqualityComparer.Instance), 0) as JsonObject;
            if (json is null) throw new ScriptRuntimeException("Experimental features must be a dictionary.");
            var serialized = json.ToJsonString();
            if (System.Text.Encoding.UTF8.GetByteCount(serialized) > 65536)
                throw new ScriptRuntimeException("Local experimental features exceed the allowed size.");
            node.DataStoreExperimentalFeaturesJson = serialized;
            return DynValue.Nil;
        }));
    }
}

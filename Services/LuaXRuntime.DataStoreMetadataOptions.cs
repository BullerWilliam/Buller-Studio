using BullerStudio.Models;
using System.Text.Json;
using System.Text.Json.Nodes;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallDataStoreMetadataOptions(SceneNode node, Table instance)
    {
        instance.Set("GetMetadata", DynValue.NewCallback((_, args) =>
        {
            var index = SearchArgumentIndex(instance, args);
            if (!IsLiveInstance(node, instance)) return DynValue.Nil;
            if (args.Count != index) throw new ScriptRuntimeException("GetMetadata expects no arguments.");
            if (node.DataStoreMetadataJson is { } json)
            {
                try
                {
                    using var document = JsonDocument.Parse(json);
                    if (document.RootElement.ValueKind == JsonValueKind.Object)
                        return JsonElementToDynValue(document.RootElement);
                }
                catch (JsonException) { }
            }
            return DynValue.NewTable(new Table(script));
        }));
        instance.Set("SetMetadata", DynValue.NewCallback((_, args) =>
        {
            var index = SearchArgumentIndex(instance, args);
            if (!IsLiveInstance(node, instance)) return DynValue.Nil;
            if (args.Count != index + 1 || args[index].Type != DataType.Table
                || args[index].Table.Pairs.Any(pair => pair.Key.Type != DataType.String))
                throw new ScriptRuntimeException("SetMetadata expects a dictionary with string keys.");
            var value = args[index];
            var budget = 4096;
            try
            {
                ValidateTeleportData(value, new HashSet<Table>(ReferenceEqualityComparer.Instance), 0, ref budget);
            }
            catch (ScriptRuntimeException)
            {
                throw new ScriptRuntimeException("Metadata must contain plain, acyclic, JSON-compatible values.");
            }
            var json = ToJsonNode(value, new HashSet<Table>(ReferenceEqualityComparer.Instance), 0) as JsonObject;
            if (json is null) throw new ScriptRuntimeException("Metadata must be a dictionary.");
            var serialized = json.ToJsonString();
            if (System.Text.Encoding.UTF8.GetByteCount(serialized) > 65536)
                throw new ScriptRuntimeException("Local metadata exceeds the allowed size.");
            node.DataStoreMetadataJson = serialized;
            return DynValue.Nil;
        }));
    }
}

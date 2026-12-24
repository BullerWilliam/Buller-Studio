using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static string? LocalControllerProperty(SceneNode node, string name) =>
        LocalControllerData.IsControllerNode(node) ? LocalControllerData.Properties(node).FirstOrDefault(candidate => candidate.Equals(name, StringComparison.OrdinalIgnoreCase)) : null;

    private DynValue GetLocalControllerProperty(SceneNode node, string name)
    {
        var data = node.LocalController ?? new LocalControllerData();
        if (name == "Active") return DynValue.NewBoolean(false);
        if (node.Type == "ControllerManager")
        {
            if (LocalControllerData.ManagerReferences.Contains(name))
            {
                var id = data.ReferenceIds.GetValueOrDefault(name, string.Empty);
                return FindNode(id) is { } value && LocalControllerData.ValidReference(name, value) ? GetObjectValueReference(id) : DynValue.Nil;
            }
            if (LocalControllerData.ManagerVectors.Contains(name)) return VectorValue([.. data.GetVector(name)]);
        }
        if (LocalControllerData.BooleanProperties(node).Contains(name)) return DynValue.NewBoolean(data.GetBoolean(name));
        return DynValue.NewNumber(data.GetNumber(name));
    }

    private DynValue SetLocalControllerProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.ContainsKey(node.Id)) return DynValue.Nil;
        if (name == "Active") throw new ScriptRuntimeException("ControllerBase.Active is read-only; local physical activation is not implemented.");
        var data = node.LocalController ?? new LocalControllerData();
        if (node.Type == "ControllerManager" && LocalControllerData.ManagerReferences.Contains(name))
        {
            var reference = value.IsNil() ? null : ReadLiveInstance(value);
            if (!value.IsNil() && (reference is null || !LocalControllerData.ValidReference(name, reference))) throw new ScriptRuntimeException("Invalid controller manager reference.");
            var id = reference?.Id ?? string.Empty;
            if (data.ReferenceIds.GetValueOrDefault(name, string.Empty) == id) return DynValue.Nil;
            data.ReferenceIds[name] = id;
        }
        else if (node.Type == "ControllerManager" && LocalControllerData.ManagerVectors.Contains(name))
        {
            if (!IsTypedValue(value, "Vector3")) throw new ScriptRuntimeException("Expected Vector3.");
            if (!TryReadVector3(value, out var vector)) return DynValue.Nil;
            var old = data.GetVector(name);
            if (!data.TrySetVector(name, [vector.X, vector.Y, vector.Z])) return DynValue.Nil;
            if (old.SequenceEqual(data.GetVector(name))) return DynValue.Nil;
        }
        else if (LocalControllerData.BooleanProperties(node).Contains(name))
        {
            if (value.Type != DataType.Boolean) throw new ScriptRuntimeException("Expected boolean controller property.");
            if (data.GetBoolean(name) == value.Boolean) return DynValue.Nil;
            data.Booleans[name] = value.Boolean;
        }
        else
        {
            var old = data.GetNumber(name);
            if (value.Type != DataType.Number || !data.TrySetNumber(name, value.Number)) throw new ScriptRuntimeException("Expected a finite controller parameter.");
            if (old == data.GetNumber(name)) return DynValue.Nil;
        }
        node.LocalController = data;
        NotifyPropertyChanged(node, name, GetLocalControllerProperty(node, name));
        return DynValue.Nil;
    }
}

using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsFollowRotationBoneBehaviorProperty(SceneNode node, string name) =>
        node.Type == "FollowRotationBoneBehavior" && name.ToLowerInvariant() is "counterrotate" or "driver" or "weight";

    private static FollowRotationBoneBehaviorData GetFollowRotationData(SceneNode node) =>
        node.FollowRotationBoneBehavior ?? new FollowRotationBoneBehaviorData();

    private DynValue GetFollowRotationBoneBehaviorProperty(SceneNode node, string name)
    {
        var data = GetFollowRotationData(node);
        return name.ToLowerInvariant() switch
        {
            "counterrotate" => DynValue.NewBoolean(data.CounterRotate),
            "driver" => GetObjectValueReference(data.DriverId),
            "weight" => DynValue.NewNumber(data.Weight),
            _ => DynValue.Nil
        };
    }

    private DynValue SetFollowRotationBoneBehaviorProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.TryGetValue(node.Id, out var instance) || !IsLiveInstance(node, instance))
            throw new ScriptRuntimeException("FollowRotationBoneBehavior is not live.");
        var data = node.FollowRotationBoneBehavior ?? new FollowRotationBoneBehaviorData();
        var canonical = name.ToLowerInvariant() switch { "counterrotate" => "CounterRotate", "driver" => "Driver", "weight" => "Weight", _ => name };
        switch (name.ToLowerInvariant())
        {
            case "counterrotate":
                if (value.Type != DataType.Boolean) throw new ScriptRuntimeException("CounterRotate requires a boolean.");
                if (data.CounterRotate == value.Boolean) return DynValue.Nil;
                data.CounterRotate = value.Boolean;
                break;
            case "weight":
                if (value.Type != DataType.Number || !double.IsFinite(value.Number) || value.Number < 0 || value.Number > 1 || value.Number > float.MaxValue)
                    throw new ScriptRuntimeException("Weight requires a finite float in [0, 1].");
                var weight = (float)value.Number;
                if (data.Weight == weight) return DynValue.Nil;
                data.Weight = weight;
                break;
            case "driver":
                if (value.Type == DataType.Nil)
                {
                    if (data.DriverId.Length == 0) return DynValue.Nil;
                    data.DriverId = string.Empty;
                    break;
                }
                var driver = ReadLiveInstance(value);
                if (driver is null) throw new ScriptRuntimeException("Driver must reference a live Instance.");
                if (data.DriverId == driver.Id) return DynValue.Nil;
                data.DriverId = driver.Id;
                break;
            default: return DynValue.Nil;
        }
        node.FollowRotationBoneBehavior ??= data;
        NotifyPropertyChanged(node, canonical, GetFollowRotationBoneBehaviorProperty(node, canonical));
        return DynValue.Nil;
    }

    private void ClearFollowRotationBoneBehaviorDrivers(IReadOnlySet<string> removedIds)
    {
        foreach (var node in KnownNodes().Where(item => item.Type == "FollowRotationBoneBehavior" && item.FollowRotationBoneBehavior is not null && removedIds.Contains(item.FollowRotationBoneBehavior.DriverId)).ToArray())
        {
            if (!instances.TryGetValue(node.Id, out var instance) || !IsLiveInstance(node, instance)) continue;
            node.FollowRotationBoneBehavior!.DriverId = string.Empty;
            NotifyPropertyChanged(node, "Driver", DynValue.Nil);
        }
    }
}

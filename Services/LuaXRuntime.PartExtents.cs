using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalPartExtentsProperty(SceneNode node,string property) =>
        SceneNodeTypes.IsBasePart(node) && property.ToLowerInvariant() is "extentssize" or "extentscframe";

    private DynValue GetLocalPartExtentsProperty(SceneNode node,string property)
    {
        if(!instances.TryGetValue(node.Id,out var instance)||!IsLiveInstance(node,instance))return DynValue.Nil;
        SynchronizeInstances();
        if(!IsLiveInstance(node,instance))return DynValue.Nil;
        if(property.Equals("ExtentsSize",StringComparison.OrdinalIgnoreCase))
        {
            var size=CollisionGeometry.PhysicalExtentsSize(node);
            return IsFinite(size)?VectorValue(VectorArray(size)):DynValue.Nil;
        }
        return CollisionGeometry.TryPhysicalExtentsFrame(node,out var frame)?MakeCFrame(frame):DynValue.Nil;
    }
}

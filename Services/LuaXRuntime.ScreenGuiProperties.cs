using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalScreenGuiProperty(SceneNode node,string name) =>
        node.Type=="ScreenGui" && name.ToLowerInvariant() is "displayorder" or "resetonspawn";

    private static DynValue GetLocalScreenGuiProperty(SceneNode node,string name) =>
        name.Equals("DisplayOrder",StringComparison.OrdinalIgnoreCase)?DynValue.NewNumber(node.DisplayOrder):DynValue.NewBoolean(node.ResetOnSpawn);

    private DynValue SetLocalScreenGuiProperty(SceneNode node,string name,DynValue value)
    {
        if(!instances.TryGetValue(node.Id,out var instance)||!IsLiveInstance(node,instance))
            throw new ScriptRuntimeException("ScreenGui is not live.");
        string canonical;
        if(name.Equals("DisplayOrder",StringComparison.OrdinalIgnoreCase))
        {
            if(value.Type!=DataType.Number||!double.IsFinite(value.Number)||value.Number!=Math.Truncate(value.Number)||value.Number<int.MinValue||value.Number>int.MaxValue)
                throw new ScriptRuntimeException("DisplayOrder requires a signed integer.");
            var order=(int)value.Number;
            if(node.DisplayOrder==order)return DynValue.Nil;
            node.DisplayOrder=order;canonical="DisplayOrder";
        }
        else
        {
            if(value.Type!=DataType.Boolean)throw new ScriptRuntimeException("ResetOnSpawn requires boolean.");
            if(node.ResetOnSpawn==value.Boolean)return DynValue.Nil;
            node.ResetOnSpawn=value.Boolean;canonical="ResetOnSpawn";
        }
        NotifyPropertyChanged(node,canonical,GetLocalScreenGuiProperty(node,canonical));
        return DynValue.Nil;
    }
}

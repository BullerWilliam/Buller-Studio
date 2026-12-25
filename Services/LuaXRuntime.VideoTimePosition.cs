using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalVideoTimePosition(SceneNode node,string name) =>
        node.Type=="VideoFrame" && name.Equals("TimePosition",StringComparison.OrdinalIgnoreCase);

    private DynValue SetLocalVideoTimePosition(SceneNode node,DynValue value)
    {
        if(!instances.TryGetValue(node.Id,out var instance)||!IsLiveInstance(node,instance))
            throw new ScriptRuntimeException("VideoFrame is not live.");
        if(value.Type!=DataType.Number||!double.IsFinite(value.Number))throw new ScriptRuntimeException("VideoFrame TimePosition requires finite seconds.");
        var time=(float)Math.Clamp(value.Number,0,86400);
        if(node.VideoTimePosition==time)return DynValue.Nil;
        node.VideoTimePosition=time;
        NotifyPropertyChanged(node,"TimePosition",DynValue.NewNumber(time));
        return DynValue.Nil;
    }
}

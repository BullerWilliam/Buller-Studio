using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalUiScaleMember(SceneNode node,string name) =>
        node.Type=="UIScale" && name.Equals("Scale",StringComparison.OrdinalIgnoreCase);

    private DynValue SetLocalUiScale(SceneNode node,DynValue value)
    {
        if(!instances.TryGetValue(node.Id,out var instance)||!IsLiveInstance(node,instance))
            throw new ScriptRuntimeException("UIScale is not live.");
        if(value.Type!=DataType.Number) throw new ScriptRuntimeException("UIScale Scale requires a number.");
        if(!double.IsFinite(value.Number)) return DynValue.Nil;
        var scale=(float)Math.Clamp(value.Number,.01,100);
        if(node.Scale==scale)return DynValue.Nil;
        node.Scale=scale;
        NotifyPropertyChanged(node,"Scale",DynValue.NewNumber(scale));
        return DynValue.Nil;
    }
}

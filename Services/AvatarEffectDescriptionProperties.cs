using WattleScript.Interpreter;
using BullerStudio.Models;
namespace BullerStudio.Services;
public sealed partial class LuaXRuntime
{
    private static bool IsAvatarEffectProperty(SceneNode n,string name)=>n.Type=="AvatarEffectDescription"&&name.ToLowerInvariant() is "assetid" or "effecttype";
    private DynValue GetAvatarEffectProperty(SceneNode n,string name)=>name.ToLowerInvariant() switch { "assetid"=>DynValue.NewNumber(n.AvatarEffectAssetId), "effecttype"=>DynValue.NewString(n.AvatarEffectType ?? "None"), _=>DynValue.Nil };
    private DynValue SetAvatarEffectProperty(SceneNode n,string name,DynValue value)
    {
        if(!instances.TryGetValue(n.Id,out var instance)||!IsLiveInstance(n,instance))throw new ScriptRuntimeException("AvatarEffectDescription is not live.");
        name=name.Equals("AssetId",StringComparison.OrdinalIgnoreCase)?"AssetId":"EffectType";
        if(name.Equals("AssetId",StringComparison.OrdinalIgnoreCase)) { if(value.Type!=DataType.Number||!double.IsFinite(value.Number)||value.Number!=Math.Truncate(value.Number)||value.Number<-9007199254740991d||value.Number>9007199254740991d) throw new ScriptRuntimeException("AssetId requires a safe integer."); var next=(long)value.Number;if(n.AvatarEffectAssetId==next)return DynValue.Nil;n.AvatarEffectAssetId=next; }
        else { if(value.Type!=DataType.String||value.String is not ("None" or "Spawn")) throw new ScriptRuntimeException("EffectType must be AvatarEffectType.None or Spawn."); if((n.AvatarEffectType ?? "None")==value.String)return DynValue.Nil;n.AvatarEffectType=value.String; }
        NotifyPropertyChanged(n,name,GetAvatarEffectProperty(n,name));return DynValue.Nil;
    }
}

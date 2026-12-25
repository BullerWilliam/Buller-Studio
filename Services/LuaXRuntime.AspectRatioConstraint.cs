using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalAspectConstraintMember(SceneNode node,string name) =>
        node.Type=="UIAspectRatioConstraint" && name.ToLowerInvariant() is "aspectratio" or "aspecttype" or "dominantaxis";

    private static DynValue GetLocalAspectConstraintProperty(SceneNode node,string name) => name.ToLowerInvariant() switch
    {
        "aspectratio" => DynValue.NewNumber(node.AspectRatio),
        "aspecttype" => DynValue.NewString(node.AspectType),
        "dominantaxis" => DynValue.NewString(node.DominantAxis),
        _ => DynValue.Nil
    };

    private DynValue SetLocalAspectConstraintProperty(SceneNode node,string name,DynValue value)
    {
        if(!instances.TryGetValue(node.Id,out var instance)||!IsLiveInstance(node,instance))
            throw new ScriptRuntimeException("UIAspectRatioConstraint is not live.");
        string canonical;
        switch(name.ToLowerInvariant())
        {
            case "aspectratio":
                if(value.Type!=DataType.Number||!double.IsFinite(value.Number)||value.Number<=0)
                    throw new ScriptRuntimeException("AspectRatio must be a positive finite number.");
                var ratio=(float)Math.Clamp(value.Number,.001,1000);
                if(node.AspectRatio==ratio)return DynValue.Nil;
                node.AspectRatio=ratio;
                canonical="AspectRatio";
                break;
            case "aspecttype":
                if(value.Type!=DataType.String||value.String is not ("FitWithinMaxSize" or "ScaleWithParentSize"))
                    throw new ScriptRuntimeException("AspectType requires a valid AspectType.");
                if(node.AspectType==value.String)return DynValue.Nil;
                node.AspectType=value.String;
                canonical="AspectType";
                break;
            case "dominantaxis":
                if(value.Type!=DataType.String||value.String is not ("Width" or "Height"))
                    throw new ScriptRuntimeException("DominantAxis requires a valid DominantAxis.");
                if(node.DominantAxis==value.String)return DynValue.Nil;
                node.DominantAxis=value.String;
                canonical="DominantAxis";
                break;
            default: throw new ScriptRuntimeException("Invalid aspect constraint property.");
        }
        NotifyPropertyChanged(node,canonical,GetLocalAspectConstraintProperty(node,canonical));
        return DynValue.Nil;
    }
}

using BullerStudio.Models;
using WattleScript.Interpreter;
namespace BullerStudio.Services;
public sealed partial class LuaXRuntime
{
    private static bool IsLocalGradientProperty(SceneNode node,string name)=>node.Type=="UIGradient"&&name.ToLowerInvariant() is ("color" or "transparency" or "rotation" or "offset" or "startcolor" or "endcolor");
    private static string CanonicalGradientProperty(string name)=>name.ToLowerInvariant() switch {"color"=>"Color","transparency"=>"Transparency","rotation"=>"Rotation","offset"=>"Offset","startcolor"=>"StartColor",_=>"EndColor"};
    private static IReadOnlyList<ParticleColorKeypoint> EffectiveGradientColors(SceneNode node)=>node.ColorSequence.Count>=2?node.ColorSequence:[new(0,node.StartColor),new(1,node.EndColor)];
    private static IReadOnlyList<ParticleNumberKeypoint> EffectiveGradientTransparency(SceneNode node)=>node.TransparencySequence.Count>=2?node.TransparencySequence:[new(0,node.Transparency),new(1,node.Transparency)];
    private DynValue GetLocalGradientProperty(SceneNode node,string name)=>CanonicalGradientProperty(name) switch
    {
        "Color"=>ColorSequenceValue(EffectiveGradientColors(node)),"Transparency"=>NumberSequenceValue(EffectiveGradientTransparency(node)),"Rotation"=>DynValue.NewNumber(node.GradientRotation),"Offset"=>Vector2Value(node.GradientOffset),"StartColor"=>ColorValue(GradientColorEditor.GetEndpoint(node,true)),_=>ColorValue(GradientColorEditor.GetEndpoint(node,false))
    };
    private DynValue SetLocalGradientProperty(SceneNode node,string name,DynValue value)
    {
        if(!instances.TryGetValue(node.Id,out var instance)||!IsLiveInstance(node,instance))throw new ScriptRuntimeException("UIGradient is not live.");
        var canonical=CanonicalGradientProperty(name);
        switch(canonical)
        {
            case "Rotation":
                if(value.Type!=DataType.Number||!double.IsFinite(value.Number))throw new ScriptRuntimeException("Rotation requires a finite number.");
                var rotation=(float)Math.Clamp(value.Number,-360000,360000);if(node.GradientRotation==rotation)return DynValue.Nil;
                node.GradientRotation=rotation;break;
            case "Offset":
                if(!IsTypedValue(value,"Vector2")||!TryReadVector2(value,out var offset))throw new ScriptRuntimeException("Offset requires Vector2.");
                offset=offset.Select(component=>Math.Clamp(component,-1,1)).ToArray();if(node.GradientOffset.SequenceEqual(offset))return DynValue.Nil;node.GradientOffset=offset;break;
            case "Color":
                if(!IsTypedValue(value,"ColorSequence")||!TryReadColorSequence(value,out var colors))throw new ScriptRuntimeException("Color requires ColorSequence.");
                var normalized=ParticleSequenceService.NormalizeColor(colors);if(normalized.Count<2)throw new ScriptRuntimeException("Invalid ColorSequence.");
                if(EffectiveGradientColors(node).SequenceEqual(normalized))return DynValue.Nil;
                var priorStart=GradientColorEditor.GetEndpoint(node,true);var priorEnd=GradientColorEditor.GetEndpoint(node,false);
                node.ColorSequence=normalized;node.StartColor=normalized[0].Value;node.EndColor=normalized[^1].Value;
                if(priorStart!=node.StartColor)NotifyPropertyChanged(node,"StartColor",ColorValue(node.StartColor));
                if(priorEnd!=node.EndColor)NotifyPropertyChanged(node,"EndColor",ColorValue(node.EndColor));break;
            case "Transparency":
                if(!IsTypedValue(value,"NumberSequence")||!TryReadNumberSequence(value,out var transparency))throw new ScriptRuntimeException("Transparency requires NumberSequence.");
                var numbers=ParticleSequenceService.NormalizeNumber(transparency,0,1);if(numbers.Count<2)throw new ScriptRuntimeException("Invalid NumberSequence.");
                if(EffectiveGradientTransparency(node).SequenceEqual(numbers))return DynValue.Nil;
                node.TransparencySequence=numbers;node.Transparency=numbers[0].Value;break;
            case "StartColor":case "EndColor":
                if(!TryReadContrastColor(value,out _))throw new ScriptRuntimeException("Gradient endpoint requires Color3.");
                var start=canonical=="StartColor";if(!GradientColorEditor.TryApplyEndpoint(node,start,ReadColor(value,GradientColorEditor.GetEndpoint(node,start)),out var changed))throw new ScriptRuntimeException("Invalid gradient endpoint.");
                if(!changed)return DynValue.Nil;NotifyPropertyChanged(node,"Color",GetLocalGradientProperty(node,"Color"));break;
        }
        NotifyPropertyChanged(node,canonical,GetLocalGradientProperty(node,canonical));return DynValue.Nil;
    }
}

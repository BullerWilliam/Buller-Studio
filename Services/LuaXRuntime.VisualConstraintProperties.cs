using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalTextSizeConstraintProperty(SceneNode node,string name) =>
        node.Type=="UITextSizeConstraint" && name.ToLowerInvariant() is "mintextsize" or "maxtextsize";

    private static DynValue GetLocalTextSizeConstraintProperty(SceneNode node,string name) =>
        DynValue.NewNumber(name.Equals("MinTextSize",StringComparison.OrdinalIgnoreCase)?node.MinTextSize:node.MaxTextSize);

    private DynValue SetLocalTextSizeConstraintProperty(SceneNode node,string name,DynValue value)
    {
        if(!instances.TryGetValue(node.Id,out var instance)||!IsLiveInstance(node,instance))
            throw new ScriptRuntimeException("UITextSizeConstraint is not live.");
        if(value.Type!=DataType.Number||!double.IsFinite(value.Number))
            throw new ScriptRuntimeException("Text size bounds require a finite number.");
        var requested=(float)Math.Clamp(Math.Truncate(value.Number),1,1000);
        var priorMin=node.MinTextSize;var priorMax=node.MaxTextSize;
        if(name.Equals("MinTextSize",StringComparison.OrdinalIgnoreCase))
        {
            node.MinTextSize=requested;node.MaxTextSize=Math.Max(node.MaxTextSize,node.MinTextSize);
        }
        else node.MaxTextSize=Math.Max(requested,node.MinTextSize);
        if(priorMin!=node.MinTextSize)NotifyPropertyChanged(node,"MinTextSize",DynValue.NewNumber(node.MinTextSize));
        if(priorMax!=node.MaxTextSize&&IsLiveInstance(node,instance))NotifyPropertyChanged(node,"MaxTextSize",DynValue.NewNumber(node.MaxTextSize));
        return DynValue.Nil;
    }

    private static bool IsLocalVisualAdornmentProperty(SceneNode node,string name) =>
        node.Type=="Highlight" && name.ToLowerInvariant() is "fillcolor" or "outlinecolor" or "filltransparency" or "outlinetransparency" or "adornee"
        || node.Type is ("BillboardGui" or "SurfaceGui") && name.Equals("Adornee",StringComparison.OrdinalIgnoreCase);

    private DynValue GetLocalVisualAdornmentProperty(SceneNode node,string name) => name.ToLowerInvariant() switch
    {
        "fillcolor"=>ColorValue(node.FillColor), "outlinecolor"=>ColorValue(node.OutlineColor),
        "filltransparency"=>DynValue.NewNumber(node.FillTransparency), "outlinetransparency"=>DynValue.NewNumber(node.OutlineTransparency),
        "adornee"=>GetObjectValueReference(node.Adornee), _=>DynValue.Nil
    };

    private DynValue SetLocalVisualAdornmentProperty(SceneNode node,string name,DynValue value)
    {
        if(!instances.TryGetValue(node.Id,out var instance)||!IsLiveInstance(node,instance))
            throw new ScriptRuntimeException("Adornment is not live.");
        string canonical;
        switch(name.ToLowerInvariant())
        {
            case "fillcolor": case "outlinecolor":
                if(!TryReadContrastColor(value,out _))throw new ScriptRuntimeException("Highlight color requires finite Color3.");
                canonical=name.Equals("FillColor",StringComparison.OrdinalIgnoreCase)?"FillColor":"OutlineColor";
                var color=ReadColor(value,canonical=="FillColor"?node.FillColor:node.OutlineColor);
                if(canonical=="FillColor"){if(node.FillColor==color)return DynValue.Nil;node.FillColor=color;}
                else {if(node.OutlineColor==color)return DynValue.Nil;node.OutlineColor=color;}
                break;
            case "filltransparency": case "outlinetransparency":
                if(value.Type!=DataType.Number||!double.IsFinite(value.Number))throw new ScriptRuntimeException("Highlight transparency requires finite number.");
                canonical=name.Equals("FillTransparency",StringComparison.OrdinalIgnoreCase)?"FillTransparency":"OutlineTransparency";
                var fraction=(float)Math.Clamp(value.Number,0,1);
                if(canonical=="FillTransparency"){if(node.FillTransparency==fraction)return DynValue.Nil;node.FillTransparency=fraction;}
                else {if(node.OutlineTransparency==fraction)return DynValue.Nil;node.OutlineTransparency=fraction;}
                break;
            case "adornee":
                canonical="Adornee";
                var target=value.IsNil()?null:ReadLiveInstance(value);
                var attachmentTarget=node.Type=="BillboardGui" && target is { Type:"Attachment" } attachment && FindParentNode(attachment) is { } attachmentParent && IsBasePart(attachmentParent);
                if(!value.IsNil()&&(target is null||!IsBasePart(target)&&!attachmentTarget&&!(node.Type=="Highlight"&&SceneNodeTypes.IsModel(target))))
                    throw new ScriptRuntimeException("Adornee requires a supported live target or nil.");
                var id=target?.Id??string.Empty;
                if(node.Adornee==id)return DynValue.Nil;
                node.Adornee=id;break;
            default: throw new ScriptRuntimeException("Invalid Highlight property.");
        }
        NotifyPropertyChanged(node,canonical,GetLocalVisualAdornmentProperty(node,canonical));
        return DynValue.Nil;
    }
}

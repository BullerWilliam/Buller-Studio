using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalViewportAppearanceMember(SceneNode node,string name)=>node.Type=="ViewportFrame"&&
        name.ToLowerInvariant() is ("ambient" or "lightcolor" or "lightdirection" or "imagetransparency" or "imagecolor3");

    private DynValue GetLocalViewportAppearance(SceneNode node,string name)=>name.ToLowerInvariant() switch
    {
        "ambient"=>TextColorValue(node.ViewportAmbientColor),
        "lightcolor"=>TextColorValue(node.ViewportLightColor),
        "lightdirection"=>VectorValue(node.ViewportLightDirection),
        "imagetransparency"=>DynValue.NewNumber(node.ImageTransparency),
        "imagecolor3"=>TextColorValue(node.ImageColor3),
        _=>DynValue.Nil
    };

    private DynValue SetLocalViewportAppearance(SceneNode node,string name,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("ViewportFrame is no longer live.");
        switch(name.ToLowerInvariant())
        {
            case "ambient":
            case "lightcolor":
                if(!TryReadContrastColor(value,out _))throw new ScriptRuntimeException("Viewport lighting requires a finite Color3.");
                var ambient=name.Equals("Ambient",StringComparison.OrdinalIgnoreCase);
                var previous=ambient?node.ViewportAmbientColor:node.ViewportLightColor;
                var color=ReadColor(value,previous);
                if(string.Equals(previous,color,StringComparison.OrdinalIgnoreCase))return DynValue.Nil;
                if(ambient)node.ViewportAmbientColor=color;else node.ViewportLightColor=color;
                NotifyPropertyChanged(node,ambient?"Ambient":"LightColor",TextColorValue(color));
                break;
            case "imagecolor3":
                if(!TryReadContrastColor(value,out _))throw new ScriptRuntimeException("Viewport ImageColor3 requires a finite Color3.");
                var tint=ReadColor(value,node.ImageColor3);
                if(string.Equals(node.ImageColor3,tint,StringComparison.OrdinalIgnoreCase))return DynValue.Nil;
                node.ImageColor3=tint;
                NotifyPropertyChanged(node,"ImageColor3",TextColorValue(tint));
                break;
            case "lightdirection":
                if(!TryReadVector3(value,out var vector))throw new ScriptRuntimeException("LightDirection requires a finite Vector3.");
                float[] direction=[vector.X,vector.Y,vector.Z];
                if(node.ViewportLightDirection.SequenceEqual(direction))return DynValue.Nil;
                node.ViewportLightDirection=direction;
                NotifyPropertyChanged(node,"LightDirection",VectorValue(direction));
                break;
            case "imagetransparency":
                if(value.Type!=DataType.Number||!double.IsFinite(value.Number))throw new ScriptRuntimeException("ImageTransparency requires a finite number.");
                var transparency=(float)Math.Clamp(value.Number,0,1);
                if(node.ImageTransparency==transparency)return DynValue.Nil;
                node.ImageTransparency=transparency;
                NotifyPropertyChanged(node,"ImageTransparency",DynValue.NewNumber(transparency));
                break;
        }
        return DynValue.Nil;
    }
}

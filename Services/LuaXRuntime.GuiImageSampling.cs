using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalImageSamplingMember(SceneNode node,string name)=>node.Type is ("ImageLabel" or "ImageButton")
        && (name.Equals("ResampleMode",StringComparison.OrdinalIgnoreCase)||name.Equals("TileSize",StringComparison.OrdinalIgnoreCase));

    private DynValue GetLocalImageSampling(SceneNode node,string name)=>name.Equals("ResampleMode",StringComparison.OrdinalIgnoreCase)
        ?DynValue.NewString(node.ImageResampleMode):CreateUDim2Value(node.ImageTileSizeScale,node.ImageTileSizeOffset);

    private DynValue SetLocalImageSampling(SceneNode node,string name,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("Image GUI object is no longer live.");
        if(name.Equals("ResampleMode",StringComparison.OrdinalIgnoreCase))
        {
            if(value.Type!=DataType.String||value.String is not ("Default" or "Pixelated"))throw new ScriptRuntimeException("Invalid ResampleMode.");
            if(node.ImageResampleMode==value.String)return DynValue.Nil;
            node.ImageResampleMode=value.String;
            NotifyPropertyChanged(node,"ResampleMode",value);
        }
        else
        {
            if(!TryReadUDim2(value,out var scale,out var offset))throw new ScriptRuntimeException("TileSize requires a finite UDim2.");
            if(node.ImageTileSizeScale.SequenceEqual(scale)&&node.ImageTileSizeOffset.SequenceEqual(offset))return DynValue.Nil;
            node.ImageTileSizeScale=scale;
            node.ImageTileSizeOffset=offset;
            NotifyPropertyChanged(node,"TileSize",CreateUDim2Value(scale,offset));
        }
        return DynValue.Nil;
    }

    private void InstallLocalImageSamplingEnum(Table enums)
    {
        var mode=new Table(script);
        foreach(var name in new[]{"Default","Pixelated"})mode.Set(name,DynValue.NewString(name));
        mode.ReadOnly=true;
        enums.Set("ResamplerMode",DynValue.NewTable(mode));
    }
}

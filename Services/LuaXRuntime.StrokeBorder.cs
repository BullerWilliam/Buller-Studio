using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalStrokeBorderMember(SceneNode node,string name)=>node.Type=="UIStroke"&&name.ToLowerInvariant() is ("borderstrokeposition" or "borderoffset" or "zindex");
    private DynValue GetLocalStrokeBorder(SceneNode node,string name)=>name.ToLowerInvariant() switch
    {
        "borderstrokeposition"=>DynValue.NewString(node.StrokeBorderPosition),
        "borderoffset"=>CreateUDim(node.StrokeBorderOffset[0],node.StrokeBorderOffset[1]),
        _=>DynValue.NewNumber(node.ZIndex)
    };
    private DynValue SetLocalStrokeBorder(SceneNode node,string name,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("UIStroke is no longer live.");
        switch(name.ToLowerInvariant())
        {
            case "borderstrokeposition":
                if(value.Type!=DataType.String||!LocalStrokeBorderGeometry.ValidPosition(value.String))throw new ScriptRuntimeException("Invalid UIStroke BorderStrokePosition.");
                if(node.StrokeBorderPosition==value.String)return DynValue.Nil;
                node.StrokeBorderPosition=value.String;name="BorderStrokePosition";break;
            case "borderoffset":
                if(!TryReadUDim(value,out var offset))throw new ScriptRuntimeException("BorderOffset requires a finite UDim.");
                offset=LocalStrokeBorderGeometry.NormalizeOffset(offset);
                if(node.StrokeBorderOffset.SequenceEqual(offset))return DynValue.Nil;
                node.StrokeBorderOffset=offset;name="BorderOffset";break;
            default:
                if(value.Type!=DataType.Number||!double.IsFinite(value.Number)||value.Number!=Math.Truncate(value.Number)||value.Number<int.MinValue||value.Number>int.MaxValue)throw new ScriptRuntimeException("UIStroke ZIndex requires an integer.");
                if(node.ZIndex==(int)value.Number)return DynValue.Nil;
                node.ZIndex=(int)value.Number;name="ZIndex";break;
        }
        NotifyPropertyChanged(node,name,GetLocalStrokeBorder(node,name));
        return DynValue.Nil;
    }
    private void InstallLocalStrokeBorderEnum(Table enums)
    {
        var values=new Table(script);
        foreach(var value in new[]{"Outer","Center","Inner"})values.Set(value,DynValue.NewString(value));
        values.ReadOnly=true;
        enums.Set("BorderStrokePosition",DynValue.NewTable(values));
    }
}

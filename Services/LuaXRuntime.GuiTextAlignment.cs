using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalTextAlignmentMember(SceneNode node,string name)=>node.Type is ("TextLabel" or "TextButton" or "TextBox")
        && (name.Equals("TextXAlignment",StringComparison.OrdinalIgnoreCase)||name.Equals("TextYAlignment",StringComparison.OrdinalIgnoreCase));

    private DynValue GetLocalTextAlignment(SceneNode node,string name)=>DynValue.NewString(
        name.Equals("TextXAlignment",StringComparison.OrdinalIgnoreCase)?node.TextXAlignment:node.TextYAlignment);

    private DynValue SetLocalTextAlignment(SceneNode node,string name,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("Text GUI object is no longer live.");
        var horizontal=name.Equals("TextXAlignment",StringComparison.OrdinalIgnoreCase);
        var property=horizontal?"TextXAlignment":"TextYAlignment";
        if(value.Type!=DataType.String || !(horizontal?value.String is "Left" or "Center" or "Right":value.String is "Top" or "Center" or "Bottom"))
            throw new ScriptRuntimeException($"Invalid {property}.");
        if(GetLocalTextAlignment(node,property).String==value.String)return DynValue.Nil;
        if(horizontal)node.TextXAlignment=value.String;
        else node.TextYAlignment=value.String;
        NotifyPropertyChanged(node,property,value);
        return DynValue.Nil;
    }

    private void InstallLocalTextAlignmentEnums(Table enums)
    {
        var horizontal=new Table(script);
        foreach(var item in new[]{"Left","Center","Right"})horizontal.Set(item,DynValue.NewString(item));
        horizontal.ReadOnly=true;
        enums.Set("TextXAlignment",DynValue.NewTable(horizontal));
        var vertical=new Table(script);
        foreach(var item in new[]{"Top","Center","Bottom"})vertical.Set(item,DynValue.NewString(item));
        vertical.ReadOnly=true;
        enums.Set("TextYAlignment",DynValue.NewTable(vertical));
    }
}

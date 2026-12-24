using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalStrokeSizingMember(SceneNode node,string name)=>node.Type=="UIStroke"&&name.Equals("StrokeSizingMode",StringComparison.OrdinalIgnoreCase);

    private DynValue SetLocalStrokeSizing(SceneNode node,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("UIStroke is no longer live.");
        if(value.Type!=DataType.String||value.String is not ("FixedSize" or "ScaledSize"))throw new ScriptRuntimeException("Invalid UIStroke StrokeSizingMode.");
        if(node.StrokeSizingMode==value.String)return DynValue.Nil;
        node.StrokeSizingMode=value.String;
        NotifyPropertyChanged(node,"StrokeSizingMode",value);
        return DynValue.Nil;
    }

    private void InstallLocalStrokeSizingEnum(Table enums)
    {
        var modes=new Table(script);
        foreach(var mode in new[]{"FixedSize","ScaledSize"})modes.Set(mode,DynValue.NewString(mode));
        modes.ReadOnly=true;
        enums.Set("StrokeSizingMode",DynValue.NewTable(modes));
    }
}

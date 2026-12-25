using BullerStudio.Models;
using WattleScript.Interpreter;
namespace BullerStudio.Services;
public sealed partial class LuaXRuntime
{
    private static bool IsLocalPaddingProperty(SceneNode node,string name)=>node.Type=="UIPadding" && name.ToLowerInvariant() is ("paddingleft" or "paddingtop" or "paddingright" or "paddingbottom");
    private static string CanonicalPaddingProperty(string name)=>name.ToLowerInvariant() switch {"paddingleft"=>"PaddingLeft","paddingtop"=>"PaddingTop","paddingright"=>"PaddingRight",_=>"PaddingBottom"};
    private static float[] LocalPaddingValue(SceneNode node,string name)=>CanonicalPaddingProperty(name) switch {"PaddingLeft"=>node.PaddingLeft,"PaddingTop"=>node.PaddingTop,"PaddingRight"=>node.PaddingRight,_=>node.PaddingBottom};
    private DynValue GetLocalPaddingProperty(SceneNode node,string name){var value=LocalPaddingValue(node,name);return CreateUDim(value[0],value[1]);}
    private DynValue SetLocalPaddingProperty(SceneNode node,string name,DynValue value)
    {
        if(!instances.TryGetValue(node.Id,out var instance)||!IsLiveInstance(node,instance))throw new ScriptRuntimeException("UIPadding is not live.");
        if(!TryReadUDim(value,out var dimensions))throw new ScriptRuntimeException("UIPadding expects a valid UDim.");
        var canonical=CanonicalPaddingProperty(name);
        if(LocalPaddingValue(node,name).SequenceEqual(dimensions))return DynValue.Nil;
        switch(canonical){case "PaddingLeft":node.PaddingLeft=dimensions;break;case "PaddingTop":node.PaddingTop=dimensions;break;case "PaddingRight":node.PaddingRight=dimensions;break;default:node.PaddingBottom=dimensions;break;}
        NotifyPropertyChanged(node,canonical,GetLocalPaddingProperty(node,canonical));return DynValue.Nil;
    }
}

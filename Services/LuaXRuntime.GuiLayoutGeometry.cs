using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private Func<SceneNode,double[]>? localGuiLayoutGeometryProvider;
    private readonly Dictionary<(string Owner,string Property),(float X,float Y)> localGuiLayoutGeometryReads=new();
    private readonly Dictionary<(string Owner,string Property),(float X,float Y)> localGuiLayoutGeometryPending=new();

    public void SetLocalGuiLayoutGeometryProvider(Func<SceneNode,double[]>? provider)=>localGuiLayoutGeometryProvider=provider;

    private static bool IsLocalGuiLayoutGeometryType(SceneNode node)=>node.Type is "UIListLayout" or "UIGridLayout";
    private static bool IsLocalGuiLayoutGeometryMember(SceneNode node,string name)=>IsLocalGuiLayoutGeometryType(node)
        && (name.Equals("AbsoluteContentSize",StringComparison.OrdinalIgnoreCase)
            || node.Type=="UIGridLayout" && (name.Equals("AbsoluteCellSize",StringComparison.OrdinalIgnoreCase)
            || name.Equals("AbsoluteCellCount",StringComparison.OrdinalIgnoreCase)));

    private DynValue GetLocalGuiLayoutGeometry(SceneNode node,string name)
    {
        if(!instances.ContainsKey(node.Id)||localGuiLayoutGeometryProvider is null)return Vector2Value([0,0]);
        SynchronizeInstances();
        var property=name.Equals("AbsoluteCellSize",StringComparison.OrdinalIgnoreCase)?"AbsoluteCellSize":
            name.Equals("AbsoluteCellCount",StringComparison.OrdinalIgnoreCase)?"AbsoluteCellCount":"AbsoluteContentSize";
        var offset=property=="AbsoluteCellSize"?2:property=="AbsoluteCellCount"?4:0;
        var geometry=FindParentNode(node) is { } parent && IsRenderedLocalGui(parent)?localGuiLayoutGeometryProvider(node):[];
        var pair=geometry.Length==6 && geometry.All(value=>double.IsFinite(value)&&value>=0&&value<=float.MaxValue)
            ?((float)geometry[offset],(float)geometry[offset+1]):(0f,0f);
        var key=(node.Id,property);
        if(localGuiLayoutGeometryReads.TryGetValue(key,out var previous))
        {
            if(previous==pair)localGuiLayoutGeometryPending.Remove(key);
            else localGuiLayoutGeometryPending[key]=pair;
        }
        else localGuiLayoutGeometryReads[key]=pair;
        return Vector2Value([pair.Item1,pair.Item2]);
    }

    private void FlushLocalGuiLayoutGeometryChanges()
    {
        var pending=localGuiLayoutGeometryPending.ToArray();
        localGuiLayoutGeometryPending.Clear();
        foreach(var entry in pending)
        {
            if(!instances.ContainsKey(entry.Key.Owner)||FindNode(entry.Key.Owner) is not { } node)continue;
            localGuiLayoutGeometryReads[entry.Key]=entry.Value;
            FirePropertyChangedSignal(node,entry.Key.Property);
            if(instances.ContainsKey(node.Id))FireValueChanged(node,DynValue.NewString(entry.Key.Property));
        }
    }

    private void RemoveLocalGuiLayoutGeometryReads(string id)
    {
        foreach(var key in localGuiLayoutGeometryReads.Keys.Where(key=>key.Owner==id).ToArray())localGuiLayoutGeometryReads.Remove(key);
        foreach(var key in localGuiLayoutGeometryPending.Keys.Where(key=>key.Owner==id).ToArray())localGuiLayoutGeometryPending.Remove(key);
    }
}

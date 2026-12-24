using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private Func<SceneNode,double[]>? localGuiScrollGeometryProvider;

    public void SetLocalGuiScrollGeometryProvider(Func<SceneNode,double[]>? provider)=>localGuiScrollGeometryProvider=provider;

    private static bool IsLocalGuiScrollMember(SceneNode node,string name)=>node.Type=="ScrollingFrame"
        && (name.Equals("AbsoluteCanvasSize",StringComparison.OrdinalIgnoreCase) || name.Equals("AbsoluteWindowSize",StringComparison.OrdinalIgnoreCase));

    private DynValue GetLocalGuiScrollGeometry(SceneNode node,string name)
    {
        if(!instances.ContainsKey(node.Id) || localGuiScrollGeometryProvider is null) return Vector2Value([0,0]);
        SynchronizeInstances();
        if(!IsRenderedLocalGui(node)) return Vector2Value([0,0]);
        var geometry=localGuiScrollGeometryProvider(node);
        if(geometry.Length!=4 || geometry.Any(value=>!double.IsFinite(value) || value<0 || value>float.MaxValue))
            return Vector2Value([0,0]);
        return name.Equals("AbsoluteCanvasSize",StringComparison.OrdinalIgnoreCase)
            ? Vector2Value([(float)geometry[0],(float)geometry[1]])
            : Vector2Value([(float)geometry[2],(float)geometry[3]]);
    }
}

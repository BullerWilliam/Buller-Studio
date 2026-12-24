using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private Func<SceneNode,double[]>? localGuiGeometryProvider;

    public void SetLocalGuiGeometryProvider(Func<SceneNode,double[]>? provider)=>localGuiGeometryProvider=provider;

    private static bool IsLocalGuiGeometryType(SceneNode node)=>node.Type is "ScreenGui" or "Frame" or "CanvasGroup" or "UICanvasGroup"
        or "ScrollingFrame" or "ViewportFrame" or "VideoFrame" or "ImageLabel" or "ImageButton" or "TextLabel"
        or "TextButton" or "TextBox" or "InputActionLabel";

    private static bool IsLocalGuiGeometryMember(SceneNode node,string name)=>IsLocalGuiGeometryType(node)
        && (name.Equals("AbsolutePosition",StringComparison.OrdinalIgnoreCase) || name.Equals("AbsoluteSize",StringComparison.OrdinalIgnoreCase));

    private DynValue GetLocalGuiGeometryProperty(SceneNode node,string name)
    {
        if(!instances.ContainsKey(node.Id) || localGuiGeometryProvider is null) return Vector2Value([0,0]);
        SynchronizeInstances();
        if(!IsRenderedLocalGui(node)) return Vector2Value([0,0]);
        var geometry=localGuiGeometryProvider(node);
        if(geometry.Length!=4 || geometry.Any(value=>!double.IsFinite(value) || Math.Abs(value)>float.MaxValue)
            || geometry[2]<0 || geometry[3]<0) return Vector2Value([0,0]);
        return name.Equals("AbsolutePosition",StringComparison.OrdinalIgnoreCase)
            ? Vector2Value([(float)geometry[0],(float)geometry[1]])
            : Vector2Value([(float)geometry[2],(float)geometry[3]]);
    }

    private bool IsRenderedLocalGui(SceneNode node)
    {
        if(!instances.ContainsKey(node.Id) || GetLocalPlayerNode() is not { } player) return false;
        for(SceneNode? current=node;current is not null;current=FindParentNode(current))
        {
            if(!current.Visible) return false;
            if(current.Type=="ScreenGui")
                return current.Enabled && FindParentNode(current) is {Type:"PlayerGui"} root && player.Children.Contains(root);
            if(!IsGuiObject(current)) return false;
        }
        return false;
    }
}

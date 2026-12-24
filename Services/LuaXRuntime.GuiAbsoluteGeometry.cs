using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private Func<SceneNode,double[]>? localGuiGeometryProvider;

    public void SetLocalGuiGeometryProvider(Func<SceneNode,double[]>? provider)=>localGuiGeometryProvider=provider;

    private static bool IsLocalGuiGeometryType(SceneNode node)=>node.Type is "ScreenGui" or "Frame" or "CanvasGroup" or "UICanvasGroup"
        or "ScrollingFrame" or "ViewportFrame" or "VideoFrame" or "ImageLabel" or "ImageButton" or "TextLabel"
        or "TextButton" or "TextBox" or "TextChannelWindow" or "InputActionLabel";

    private static bool IsLocalGuiGeometryMember(SceneNode node,string name)=>IsLocalGuiGeometryType(node)
        && (name.Equals("AbsolutePosition",StringComparison.OrdinalIgnoreCase) || name.Equals("AbsoluteSize",StringComparison.OrdinalIgnoreCase) || name.Equals("AbsoluteRotation",StringComparison.OrdinalIgnoreCase));

    private DynValue GetLocalGuiGeometryProperty(SceneNode node,string name)
    {
        var wantRotation=name.Equals("AbsoluteRotation",StringComparison.OrdinalIgnoreCase);
        var unavailable=wantRotation?DynValue.NewNumber(0):Vector2Value([0,0]);
        if(!instances.ContainsKey(node.Id) || localGuiGeometryProvider is null) return unavailable;
        SynchronizeInstances();
        if(!IsRenderedLocalGui(node)) return unavailable;
        var geometry=localGuiGeometryProvider(node);
        if(geometry.Length is not (4 or 5) || geometry.Any(value=>!double.IsFinite(value) || Math.Abs(value)>float.MaxValue)
            || geometry[2]<0 || geometry[3]<0) return unavailable;
        if(wantRotation) return DynValue.NewNumber(geometry.Length==5?geometry[4]:0);
        return name.Equals("AbsolutePosition",StringComparison.OrdinalIgnoreCase)
            ? Vector2Value([(float)geometry[0],(float)geometry[1]])
            : Vector2Value([(float)geometry[2],(float)geometry[3]]);
    }

    private static bool IsGuiRotationReservedMember(SceneNode node,string name)=>IsLocalGuiGeometryType(node) && node.Type!="ScreenGui"
        && name.Equals("Rotation",StringComparison.OrdinalIgnoreCase);

    private bool IsLocalGuiRotationMember(SceneNode node,string name)=>IsGuiObject(node) && name.Equals("Rotation",StringComparison.OrdinalIgnoreCase);

    private static bool IsLocalGuiSizeConstraintReservedMember(SceneNode node,string name)=>IsLocalGuiGeometryType(node) && node.Type!="ScreenGui" && name.Equals("SizeConstraint",StringComparison.OrdinalIgnoreCase);

    private bool IsLocalGuiSizeConstraintMember(SceneNode node,string name)=>IsGuiObject(node) && name.Equals("SizeConstraint",StringComparison.OrdinalIgnoreCase);

    private DynValue SetLocalGuiSizeConstraint(SceneNode node,DynValue value)
    {
        if(!instances.ContainsKey(node.Id)) throw new ScriptRuntimeException("GUI object is no longer live.");
        if(value.Type!=DataType.String || value.String is not ("RelativeXY" or "RelativeXX" or "RelativeYY")) throw new ScriptRuntimeException("Invalid SizeConstraint.");
        if(node.SizeConstraint==value.String) return DynValue.Nil;
        node.SizeConstraint=value.String;
        NotifyPropertyChanged(node,"SizeConstraint",value);
        return DynValue.Nil;
    }

    private DynValue GetLocalGuiRotation(SceneNode node)=>DynValue.NewNumber(node.Rotation[2]);

    private DynValue SetLocalGuiRotation(SceneNode node,DynValue value,bool allowLegacyVector)
    {
        if(!instances.ContainsKey(node.Id)) throw new ScriptRuntimeException("GUI object is no longer live.");
        double requested;
        if(value.Type==DataType.Number && double.IsFinite(value.Number)) requested=value.Number;
        else if(allowLegacyVector && IsTypedValue(value,"Vector3") && TryReadVector3(value,out var vector)) requested=vector.Z;
        else throw new ScriptRuntimeException("GuiObject.Rotation requires a finite number.");
        var rotation=(float)Math.Clamp(requested,-360000,360000);
        if(node.Rotation[2]==rotation) return DynValue.Nil;
        node.Rotation=[node.Rotation[0],node.Rotation[1],rotation];
        NotifyPropertyChanged(node,"Rotation",DynValue.NewNumber(rotation));
        return DynValue.Nil;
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

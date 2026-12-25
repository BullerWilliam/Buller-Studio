using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private string? localGuiSecondaryPressedId;

    private static bool IsLocalGuiSecondaryMember(SceneNode node,string name)=>node.Type is ("TextButton" or "ImageButton")
        && name is ("MouseButton2Down" or "MouseButton2Up" or "MouseButton2Click" or "SecondaryActivated");

    private void InstallLocalGuiSecondarySignals(SceneNode node,Table instance)
    {
        foreach(var name in new[]{"MouseButton2Down","MouseButton2Up","MouseButton2Click","SecondaryActivated"})
            instance.Set(name,DynValue.NewTable(CreateGuiMouseButtonSignal(node.Id,name)));
    }

    private bool IsLiveGuiSecondaryButton(string id)
    {
        if(!instances.ContainsKey(id)||FindNode(id) is not {Type:"TextButton" or "ImageButton",GuiInteractable:true} node)return false;
        for(SceneNode? current=node;current is not null;current=FindParentNode(current))
            if(!current.Visible||current.Type is ("ScreenGui" or "BillboardGui" or "SurfaceGui") && !current.Enabled)return false;
        return true;
    }

    private void DispatchGuiSecondary(string id,string name,params DynValue[] parameters)
    {
        if(!IsLiveGuiSecondaryButton(id)||!guiMouseButtonCallbacks.TryGetValue(id,out var callbacks))return;
        foreach(var callback in callbacks.Where(callback=>callback.Name==name).ToArray())
        {
            if(!IsLiveGuiSecondaryButton(id))break;
            if(name=="SecondaryActivated" && FindNode(id) is { } target && !LocalGuiActive(target)) continue;
            StartConnectedInteractionCallback(callback,parameters);
        }
    }

    public void BeginLocalGuiSecondaryPress(string id,double x,double y)
    {
        if(!ValidGuiInputCoordinates(x,y)||!IsLiveGuiSecondaryButton(id)||localGuiSecondaryPressedId==id)return;
        localGuiSecondaryPressedId=id;
        DispatchGuiSecondary(id,"MouseButton2Down",DynValue.NewNumber(x),DynValue.NewNumber(y));
    }

    public void EndLocalGuiSecondaryPress(string? id,double x,double y)
    {
        var pressed=localGuiSecondaryPressedId;
        localGuiSecondaryPressedId=null;
        if(id is null||!ValidGuiInputCoordinates(x,y)||!IsLiveGuiSecondaryButton(id))return;
        DispatchGuiSecondary(id,"MouseButton2Up",DynValue.NewNumber(x),DynValue.NewNumber(y));
        if(pressed!=id||!IsLiveGuiSecondaryButton(id))return;
        DispatchGuiSecondary(id,"MouseButton2Click");
        if(!IsLiveGuiSecondaryButton(id))return;
        var input=CreateInputObject("Unknown","End","MouseButton2",[(float)x,(float)y,0]);
        DispatchGuiSecondary(id,"SecondaryActivated",DynValue.NewTable(input));
    }

    private void CancelLocalGuiSecondaryPress()=>localGuiSecondaryPressedId=null;
}

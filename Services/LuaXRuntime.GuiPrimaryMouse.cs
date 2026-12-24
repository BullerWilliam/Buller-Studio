using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private string? localGuiPrimaryPressedId;

    private bool IsLiveGuiPrimaryButton(string id)
    {
        if(simulationPaused||!instances.TryGetValue(id,out var instance)||FindNode(id) is not {Type:"TextButton" or "ImageButton",GuiInteractable:true} node
            ||!IsAttached(node)||!IsLiveInstance(node,instance))return false;
        for(SceneNode? current=node;current is not null;current=FindParentNode(current))
            if(!current.Visible||current.Type is ("ScreenGui" or "BillboardGui" or "SurfaceGui")&&!current.Enabled)return false;
        return true;
    }

    private void DispatchLocalGuiPrimaryMouse(string id,string name,double x,double y)
    {
        if(!IsLiveGuiPrimaryButton(id)||!guiMouseButtonCallbacks.TryGetValue(id,out var callbacks))return;
        foreach(var callback in callbacks.Where(callback=>callback.Name==name).ToArray())
        {
            if(!IsLiveGuiPrimaryButton(id))break;
            StartConnectedInteractionCallback(callback,DynValue.NewNumber(x),DynValue.NewNumber(y));
        }
    }

    public void BeginLocalGuiPrimaryPress(string id,double x,double y)
    {
        if(!ValidGuiInputCoordinates(x,y)||!IsLiveGuiPrimaryButton(id)||localGuiPrimaryPressedId is not null)return;
        localGuiPrimaryPressedId=id;
        DispatchLocalGuiPrimaryMouse(id,"MouseButton1Down",x,y);
    }

    public void EndLocalGuiPrimaryPress(string? id,double x,double y)
    {
        var pressed=localGuiPrimaryPressedId;
        localGuiPrimaryPressedId=null;
        if(!ValidGuiInputCoordinates(x,y))return;
        var target=pressed??id;
        if(target is not null)DispatchLocalGuiPrimaryMouse(target,"MouseButton1Up",x,y);
    }

    private void CancelLocalGuiPrimaryPress()
    {
        localGuiPrimaryPressedId=null;
        CancelLocalPrimaryActivation();
    }
}

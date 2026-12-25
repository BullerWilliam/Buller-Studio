using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed record LocalPrimaryActivation(string Id,double X,double Y,int ClickCount);
    private LocalPrimaryActivation? localPendingPrimaryActivation;
    private string? localLastPrimaryActivatedId;
    private int localLastPrimaryClickCount;
    private int localPrimaryPressClickCount;
    private bool localNativePrimaryPress;
    private bool localPrimaryReleaseActive;
    private bool localPrimaryReleaseCanceled;
    private long localPrimaryReleaseToken;

    private static bool IsLocalGuiPrimaryActivationMember(SceneNode node,string name)=>node.Type is ("TextButton" or "ImageButton")
        && name is ("Activated" or "MouseButton1Click" or "MouseButton1Down" or "MouseButton1Up")
        ||node.Type=="Tool"&&name=="Activated";

    private void ResetLocalPrimaryClickChain()
    {
        localLastPrimaryActivatedId=null;
        localLastPrimaryClickCount=0;
    }

    private void CancelLocalPrimaryActivation()
    {
        localNativePrimaryPress=false;
        localPendingPrimaryActivation=null;
        if(localPrimaryReleaseActive)localPrimaryReleaseCanceled=true;
        ResetLocalPrimaryClickChain();
    }

    private void ResetLocalGuiPrimaryActivation()
    {
        CancelLocalGuiPrimaryPress();
        localPrimaryReleaseActive=false;
        localPrimaryReleaseCanceled=false;
        localPrimaryReleaseToken++;
    }

    public void BeginLocalGuiPrimaryActivationPress(string id,double x,double y,int nativeRepeatCount)
    {
        if(localGuiPrimaryPressedId is not null||!ValidGuiInputCoordinates(x,y)||!IsLiveGuiPrimaryButton(id))return;
        localNativePrimaryPress=true;
        localPrimaryPressClickCount=nativeRepeatCount>0&&localLastPrimaryActivatedId==id
            ?(int)Math.Min(int.MaxValue,(long)localLastPrimaryClickCount+1):0;
        BeginLocalGuiPrimaryPress(id,x,y);
        if(localGuiPrimaryPressedId!=id)CancelLocalPrimaryActivation();
    }

    public long EndLocalGuiPrimaryActivationPress(string? id,double x,double y)
    {
        var pressed=localGuiPrimaryPressedId;
        var native=localNativePrimaryPress;
        var count=localPrimaryPressClickCount;
        localNativePrimaryPress=false;
        localPendingPrimaryActivation=null;
        localPrimaryReleaseActive=true;
        localPrimaryReleaseCanceled=false;
        var token=++localPrimaryReleaseToken;
        EndLocalGuiPrimaryPress(id,x,y);
        if(token==localPrimaryReleaseToken&&!localPrimaryReleaseCanceled&&native&&id is not null&&pressed==id
            &&ValidGuiInputCoordinates(x,y)&&IsLiveGuiPrimaryButton(id))
            localPendingPrimaryActivation=new(id,x,y,count);
        else ResetLocalPrimaryClickChain();
        return token;
    }

    public void CompleteLocalGuiPrimaryRelease(long token)
    {
        if(token!=localPrimaryReleaseToken)return;
        if(localPendingPrimaryActivation is not null)ResetLocalPrimaryClickChain();
        localPendingPrimaryActivation=null;
        localPrimaryReleaseActive=false;
        localPrimaryReleaseCanceled=false;
    }

    public void InvokeLocalGuiNativeActivated(string id)
    {
        if(!IsLiveGuiPrimaryButton(id))return;
        if(!localPrimaryReleaseActive)
        {
            ResetLocalPrimaryClickChain();
            DispatchLocalGuiNativeActivation(id);
            return;
        }
        var pending=localPendingPrimaryActivation;
        localPendingPrimaryActivation=null;
        if(localPrimaryReleaseCanceled||pending is null||pending.Id!=id)
        {
            if(pending is not null)ResetLocalPrimaryClickChain();
            return;
        }
        if(IsActiveGuiPrimaryButton(id))
        {
            localLastPrimaryActivatedId=id;
            localLastPrimaryClickCount=pending.ClickCount;
        }
        else ResetLocalPrimaryClickChain();
        var input=CreateInputObject("Unknown","End","MouseButton1",[(float)pending.X,(float)pending.Y,0]);
        DispatchLocalGuiNativeActivation(id,DynValue.NewTable(input),DynValue.NewNumber(pending.ClickCount));
        if(!IsLiveGuiPrimaryButton(id)||!guiMouseButtonCallbacks.TryGetValue(id,out var callbacks))return;
        foreach(var callback in callbacks.Where(callback=>callback.Name=="MouseButton1Click").ToArray())
        {
            if(!IsLiveGuiPrimaryButton(id))break;
            StartConnectedInteractionCallback(callback);
        }
    }

    private bool IsActiveGuiPrimaryButton(string id)=>IsLiveGuiPrimaryButton(id) && FindNode(id) is { } node && LocalGuiActive(node);

    private void DispatchLocalGuiNativeActivation(string id,params DynValue[] parameters)
    {
        if(!IsActiveGuiPrimaryButton(id)||!guiActivatedCallbacks.TryGetValue(id,out var callbacks))return;
        foreach(var callback in callbacks.ToArray())
        {
            if(!IsLiveGuiPrimaryButton(id))break;
            StartConnectedInteractionCallback(callback,parameters);
        }
    }
}

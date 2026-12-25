using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed record SelectedActivationPress(SceneNode Node,bool Secondary);
    private readonly Dictionary<(string Device,string Key),SelectedActivationPress> localSelectedActivationPresses=new();
    private (string Id,string Device,string Key,double Time,int Count)? localSelectedActivationLast;

    private static bool IsSelectedActivationKey(string key,string device)=>device=="Gamepad1"&&key is ("ButtonA" or "ButtonR3")||device=="Keyboard"&&key=="Return";
    private bool IsSelectedActivationTarget(SceneNode? node)=>node is {GuiInteractable:true}&&windowFocused&&!simulationPaused&&IsRenderedLocalGui(node)&&
        (node.Type=="TextBox" || LocalGuiActive(node)&&IsLiveGuiPrimaryButton(node.Id));
    public bool CanHandleLocalSelectedActivation(string key,string device)=>IsSelectedActivationKey(key,device)&&
        (localSelectedActivationPresses.ContainsKey((device,key))||device!="Gamepad1"||gamepadAvailable&&localNavigationGamepadEnabled)
        &&(localSelectedActivationPresses.ContainsKey((device,key))||localGuiNavigationEnabled&&IsSelectedActivationTarget(localSelectedGui)&&!(key=="ButtonR3"&&localSelectedGui?.Type=="TextBox"));
    private void CancelLocalSelectedActivations()
    {
        localSelectedActivationPresses.Clear();localSelectedActivationLast=null;
    }
    private void CancelLocalSelectedActivationsForDevice(string device)
    {
        foreach(var identity in localSelectedActivationPresses.Keys.Where(identity=>identity.Device==device).ToArray())
            localSelectedActivationPresses.Remove(identity);
        if(localSelectedActivationLast is { } last&&last.Device==device)localSelectedActivationLast=null;
    }
    private void CancelLocalSelectedActivationFor(string id)
    {
        foreach(var key in localSelectedActivationPresses.Where(pair=>pair.Value.Node.Id==id).Select(pair=>pair.Key).ToArray())localSelectedActivationPresses.Remove(key);
        if(localSelectedActivationLast is { } last&&last.Id==id)localSelectedActivationLast=null;
    }
    public bool HandleLocalSelectedActivation(string key,string device,bool down,bool repeat,bool alt,bool canceled,double timestamp)
    {
        if(!IsSelectedActivationKey(key,device))return false;
        if(device=="Gamepad1"&&!gamepadAvailable&&!localSelectedActivationPresses.ContainsKey((device,key)))return false;
        if(device=="Gamepad1"&&!localNavigationGamepadEnabled&&!localSelectedActivationPresses.ContainsKey((device,key)))return false;
        var identity=(device,key);
        if(canceled||!double.IsFinite(timestamp))
        {
            var hadPress=localSelectedActivationPresses.Remove(identity);localSelectedActivationLast=null;return hadPress;
        }
        if(down)
        {
            if(localSelectedActivationPresses.ContainsKey(identity))return true;
            if(repeat||!localGuiNavigationEnabled||GetLocalSelectedGuiCandidate() is not {} candidate||!IsSelectedActivationTarget(candidate.Node))return false;
            var secondary=key=="ButtonR3"||device=="Keyboard"&&alt;
            if(secondary&&candidate.Node.Type=="TextBox")return false;
            localSelectedActivationPresses[identity]=new(candidate.Node,secondary);
            return true;
        }
        if(!localSelectedActivationPresses.Remove(identity,out var press))return false;
        if(!localGuiNavigationEnabled||GetLocalSelectedGuiCandidate() is not {} selected||!ReferenceEquals(press.Node,selected.Node)||!IsSelectedActivationTarget(press.Node))
        {
            localSelectedActivationLast=null;return true;
        }
        if(press.Node.Type=="TextBox")
        {
            localSelectedActivationLast=null;focusTextBox?.Invoke(press.Node.Id,true);return true;
        }
        var input=DynValue.NewTable(CreateInputObject(key,"End",device,[0,0,0]));
        if(press.Secondary)
        {
            localSelectedActivationLast=null;DispatchGuiSecondary(press.Node.Id,"SecondaryActivated",input);return true;
        }
        var count=localSelectedActivationLast is {} previous&&previous.Id==press.Node.Id&&previous.Device==device&&previous.Key==key&&timestamp>=previous.Time&&timestamp-previous.Time<=.5
            ?(int)Math.Min(int.MaxValue,(long)previous.Count+1):0;
        localSelectedActivationLast=(press.Node.Id,device,key,timestamp,count);
        DispatchLocalGuiNativeActivation(press.Node.Id,input,DynValue.NewNumber(count));
        return true;
    }
}

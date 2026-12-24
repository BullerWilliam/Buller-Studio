using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly Dictionary<string,List<ScriptCallback>> guiInputCallbacks=new(StringComparer.Ordinal);
    private readonly Dictionary<(string Owner,string Type),Table> localGuiHeldMouseInputs=new();

    private void InstallLocalGuiInputSignals(SceneNode node,Table instance)
    {
        foreach(var name in new[]{"InputBegan","InputChanged","InputEnded"})
            instance.Set(name,DynValue.NewTable(CreateGuiHoverSignal(node.Id,name,guiInputCallbacks)));
    }

    private static bool ValidGuiInputCoordinates(params double[] values)=>values.All(value=>double.IsFinite(value)&&float.IsFinite((float)value));

    private bool HasLiveGuiInputTarget(string id)=>instances.ContainsKey(id) && FindNode(id) is { } node && node.Visible && IsGuiObject(node);

    private void DispatchLocalGuiInput(string id,string name,Table input)
    {
        if(!instances.ContainsKey(id)||!guiInputCallbacks.TryGetValue(id,out var callbacks))return;
        foreach(var callback in callbacks.Where(callback=>callback.Name==name).ToArray())
        {
            if(!instances.ContainsKey(id))break;
            StartConnectedInteractionCallback(callback,DynValue.NewTable(input));
        }
    }

    public void BeginLocalGuiMouseButton(string id,string inputType,double x,double y)
    {
        if(!IsMouseButtonType(inputType)||!ValidGuiInputCoordinates(x,y)||!HasLiveGuiInputTarget(id)
            ||!guiInputCallbacks.ContainsKey(id)||localGuiHeldMouseInputs.ContainsKey((id,inputType)))return;
        var input=CreateInputObject("Unknown","Begin",inputType,[(float)x,(float)y,0]);
        localGuiHeldMouseInputs.Add((id,inputType),input);
        DispatchLocalGuiInput(id,"InputBegan",input);
    }

    public void EndLocalGuiMouseButton(string inputType,double x,double y)
    {
        if(!IsMouseButtonType(inputType)||!ValidGuiInputCoordinates(x,y))return;
        foreach(var pair in localGuiHeldMouseInputs.Where(pair=>pair.Key.Type==inputType).ToArray())
        {
            if(!localGuiHeldMouseInputs.Remove(pair.Key))continue;
            pair.Value.Set("UserInputState",DynValue.NewString("End"));
            pair.Value.Set("Position",VectorValue([(float)x,(float)y,0]));
            DispatchLocalGuiInput(pair.Key.Owner,"InputEnded",pair.Value);
        }
    }

    public void CancelLocalGuiMouseButtons()
    {
        foreach(var pair in localGuiHeldMouseInputs.ToArray())
        {
            if(!localGuiHeldMouseInputs.Remove(pair.Key))continue;
            pair.Value.Set("UserInputState",DynValue.NewString("Cancel"));
            DispatchLocalGuiInput(pair.Key.Owner,"InputEnded",pair.Value);
        }
    }

    public void MoveLocalGuiMouse(string id,double x,double y,double deltaX,double deltaY)
    {
        if(!ValidGuiInputCoordinates(x,y,deltaX,deltaY)||!HasLiveGuiInputTarget(id)||!guiInputCallbacks.ContainsKey(id))return;
        if(deltaX==0&&deltaY==0)return;
        var input=CreateInputObject("Unknown","Change","MouseMovement",[(float)x,(float)y,0],[(float)deltaX,(float)deltaY,0]);
        DispatchLocalGuiInput(id,"InputChanged",input);
    }

    public void WheelLocalGuiMouse(string id,int delta,double x,double y)
    {
        if(delta==0||!ValidGuiInputCoordinates(x,y)||!HasLiveGuiInputTarget(id)||!guiInputCallbacks.ContainsKey(id))return;
        var input=CreateInputObject("Unknown","Change","MouseWheel",[(float)x,(float)y,delta/120f]);
        DispatchLocalGuiInput(id,"InputChanged",input);
    }

    private void RemoveLocalGuiInputOwner(string id)
    {
        DisconnectCallbacksForNode(guiInputCallbacks,id);
        foreach(var key in localGuiHeldMouseInputs.Keys.Where(key=>key.Owner==id).ToArray())localGuiHeldMouseInputs.Remove(key);
    }
}

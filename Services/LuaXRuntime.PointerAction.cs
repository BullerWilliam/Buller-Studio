using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly Dictionary<string,List<ScriptCallback>> localPointerActionCallbacks=new(StringComparer.Ordinal);

    private Table CreateLocalPointerActionSignal()
    {
        var signal=new Table(script);
        runtimeTypeTags.Add(signal,new LuaXTypeTag("RBXScriptSignal"));
        signal.Set("Connect",DynValue.NewCallback((_,args)=>
        {
            var index=GetServiceMethodArgumentIndex(signal,args);
            if(args.Count!=index+1||args[index].Type!=DataType.Function)return DynValue.Nil;
            return ConnectScriptCallback(localPointerActionCallbacks,"PointerAction",args[index],"UserInputService.PointerAction");
        }));
        signal.ReadOnly=true;
        return signal;
    }

    public void NotifyLocalPointerWheel(int nativeDelta,bool gameProcessed)
    {
        if(nativeDelta==0||!localPointerActionCallbacks.TryGetValue("PointerAction",out var callbacks))return;
        foreach(var callback in callbacks.ToArray())
            if(IsClientScriptContext(FindScriptNode(callback.GameScript.Id)))
                StartConnectedInteractionCallback(callback,DynValue.NewNumber(nativeDelta/120d),
                    Vector2Value([0,0]),DynValue.NewNumber(0),DynValue.NewBoolean(gameProcessed));
    }

    private void ResetLocalPointerActionListeners()
    {
        DisconnectCallbacksInRegistry(localPointerActionCallbacks);
        localPointerActionCallbacks.Clear();
    }
}

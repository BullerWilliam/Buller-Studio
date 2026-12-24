using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly Dictionary<(string Type,string Key),GameScript> localBoundToolActivations=new();
    private readonly Dictionary<(string Type,string Key),string> heldLocalBoundToolActivations=new();
    private (string Type,string Key)? pendingLocalBoundToolActivation;

    private static bool IsLocalActivationInputType(string type)=>type is "Keyboard" or "Gamepad1";

    private static bool IsLocalActivationKey(string type,string key)
    {
        if(!SupportedKeyCodes.Contains(key,StringComparer.Ordinal)||key=="Unknown")return false;
        bool gamepad=key.StartsWith("Button",StringComparison.Ordinal)||key.StartsWith("DPad",StringComparison.Ordinal);
        return type=="Gamepad1"?gamepad:!gamepad&&key is not ("Thumbstick1" or "Thumbstick2");
    }

    private void InstallLocalBoundToolActivation(Table service)
    {
        int Validate(CallbackArguments args)
        {
            var i=GetServiceMethodArgumentIndex(service,args);
            if(currentGameScript is not {} owner||!IsClientScriptContext(FindScriptNode(owner.Id))||!IsTaskOwnerActive(owner)||
               args.Count<i+1||args[i].Type!=DataType.String||!IsLocalActivationInputType(args[i].String))
                throw new ScriptRuntimeException("Local BindActivate requires a client script and Keyboard or Gamepad1.");
            return i;
        }
        service.Set("BindActivate",DynValue.NewCallback((_,args)=>
        {
            var i=Validate(args);
            var type=args[i].String;
            if(args.Count<=i+1||args.Count>i+65)throw new ScriptRuntimeException("BindActivate expects 1 to 64 local keys.");
            var keys=new HashSet<string>(StringComparer.Ordinal);
            for(var k=i+1;k<args.Count;k++)
            {
                if(args[k].Type!=DataType.String||!IsLocalActivationKey(type,args[k].String))
                    throw new ScriptRuntimeException("Unsupported local activation key.");
                keys.Add(args[k].String);
            }
            if(localBoundToolActivations.Count+keys.Count(key=>!localBoundToolActivations.ContainsKey((type,key)))>128)
                throw new ScriptRuntimeException("Local activation binding limit reached.");
            var owner=currentGameScript!;
            foreach(var key in keys)
            {
                var input=(type,key);
                if(localBoundToolActivations.TryGetValue(input,out var existing)&&existing.Id!=owner.Id)
                    ReleaseLocalBoundToolActivation(input);
                localBoundToolActivations[input]=owner;
            }
            return DynValue.Nil;
        }));
        service.Set("UnbindActivate",DynValue.NewCallback((_,args)=>
        {
            var i=Validate(args);var type=args[i].String;
            if(args.Count>i+2||args.Count==i+2&&!args[i+1].IsNil()&&
               (args[i+1].Type!=DataType.String||args[i+1].String!="None"&&!IsLocalActivationKey(type,args[i+1].String)))
                throw new ScriptRuntimeException("Invalid local activation key.");
            var key=args.Count==i+1||args[i+1].IsNil()||args[i+1].String=="None"?null:args[i+1].String;
            foreach(var input in localBoundToolActivations.Keys.Where(k=>k.Type==type&&(key is null||k.Key==key)).ToArray())
            {
                localBoundToolActivations.Remove(input);
                ReleaseLocalBoundToolActivation(input);
            }
            return DynValue.Nil;
        }));
    }

    public bool NotifyAcceptedBoundToolActivation(string keyCode,string inputType)
    {
        var input=(inputType,keyCode);
        if(pendingLocalBoundToolActivation!=input)return false;
        pendingLocalBoundToolActivation=null;
        if(simulationPaused||pressedInputTypes.GetValueOrDefault(keyCode)!=inputType||
           !localBoundToolActivations.TryGetValue(input,out var owner)||!IsTaskOwnerActive(owner)||
           GetLocalPlayerNode() is not {} player||ReadLiveInstance(GetCharacterValue(player)) is not {} character||
           GetEquippedHumanoidTool(character) is not {Enabled:true,ManualActivationOnly:false} tool)
            return false;
        if(activatedToolIds.Contains(tool.Id))
        {
            if(!heldLocalBoundToolActivations.Values.Contains(tool.Id,StringComparer.Ordinal))return false;
            heldLocalBoundToolActivations[input]=tool.Id;
            return true;
        }
        heldLocalBoundToolActivations[input]=tool.Id;
        ActivateTool(tool.Id);
        if(!activatedToolIds.Contains(tool.Id)||!heldLocalBoundToolActivations.ContainsKey(input))
        {
            heldLocalBoundToolActivations.Remove(input);
            return false;
        }
        return true;
    }

    private void ReleaseLocalBoundToolActivation((string Type,string Key) input)
    {
        if(pendingLocalBoundToolActivation==input)pendingLocalBoundToolActivation=null;
        if(!heldLocalBoundToolActivations.Remove(input,out var toolId)||
           heldLocalBoundToolActivations.Values.Contains(toolId,StringComparer.Ordinal))return;
        DeactivateTool(toolId);
    }

    private void ReleaseAllLocalBoundToolActivations()
    {
        pendingLocalBoundToolActivation=null;
        foreach(var input in heldLocalBoundToolActivations.Keys.ToArray())ReleaseLocalBoundToolActivation(input);
    }

    private void ForgetLocalBoundToolActivations(string toolId)
    {
        foreach(var input in heldLocalBoundToolActivations.Where(pair=>pair.Value==toolId).Select(pair=>pair.Key).ToArray())
            heldLocalBoundToolActivations.Remove(input);
    }

    private void RemoveLocalBoundToolActivationOwners(HashSet<string> ids)
    {
        foreach(var input in localBoundToolActivations.Where(pair=>ids.Contains(pair.Value.Id)).Select(pair=>pair.Key).ToArray())
        {
            localBoundToolActivations.Remove(input);
            ReleaseLocalBoundToolActivation(input);
        }
    }

    private void ResetLocalBoundToolActivation()
    {
        pendingLocalBoundToolActivation=null;
        localBoundToolActivations.Clear();heldLocalBoundToolActivations.Clear();
    }
}

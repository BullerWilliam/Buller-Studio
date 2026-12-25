using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly HashSet<string> localOnboardings = new(StringComparer.Ordinal);
    private Table CreateLocalUserGameSettings()
    {
        var service=new Table(script);runtimeTypeTags.Add(service,new LuaXTypeTag("UserGameSettings"));service.Set("Name",DynValue.NewString("UserGameSettings"));service.Set("ClassName",DynValue.NewString("UserGameSettings"));
        bool Client()=>currentGameScript is { } owner && IsTaskOwnerActive(owner) && IsClientScriptContext(FindScriptNode(owner.Id));
        void Require(){if(!Client())throw new ScriptRuntimeException("UserGameSettings is client-only.");}
        int I(CallbackArguments a)=>GetServiceMethodArgumentIndex(service,a);
        service.Set("GetOnboardingCompleted",DynValue.NewCallback((_,a)=>{Require();if(a.Count!=I(a)+1||a[I(a)].Type!=DataType.String||a[I(a)].String!="DynamicThumbstick")throw new ScriptRuntimeException("GetOnboardingCompleted accepts DynamicThumbstick.");return DynValue.NewBoolean(localOnboardings.Contains(a[I(a)].String));}));
        service.Set("SetOnboardingCompleted",DynValue.NewCallback((_,a)=>{Require();if(a.Count!=I(a)+1||a[I(a)].Type!=DataType.String||a[I(a)].String!="DynamicThumbstick")throw new ScriptRuntimeException("SetOnboardingCompleted accepts DynamicThumbstick.");localOnboardings.Add(a[I(a)].String);return DynValue.Nil;}));
        service.Set("InStudioMode",DynValue.NewCallback((_,a)=>{Require();if(a.Count!=I(a))throw new ScriptRuntimeException("InStudioMode expects no arguments.");return DynValue.NewBoolean(isStudio);}));
        return service;
    }
}

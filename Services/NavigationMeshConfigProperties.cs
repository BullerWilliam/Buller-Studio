using WattleScript.Interpreter;
using BullerStudio.Models;
namespace BullerStudio.Services;
public sealed partial class LuaXRuntime
{
    private static bool IsNavConfigProperty(SceneNode n,string name) => n.Type=="NavigationMeshConfiguration" && name.ToLowerInvariant() is ("agentheight" or "agentradius" or "agentmaxslopeangle" or "agentmaxstepheight" or "supportedmaterials");
    private static string CanonicalNavConfigProperty(string name) => name.ToLowerInvariant() switch { "agentheight"=>"AgentHeight", "agentradius"=>"AgentRadius", "agentmaxslopeangle"=>"AgentMaxSlopeAngle", "agentmaxstepheight"=>"AgentMaxStepHeight", _=>"SupportedMaterials" };
    private DynValue GetNavConfigProperty(SceneNode n,string name) => CanonicalNavConfigProperty(name) switch
    {
        "AgentHeight"=>DynValue.NewNumber(n.NavigationAgentHeight??5), "AgentRadius"=>DynValue.NewNumber(n.NavigationAgentRadius??2),
        "AgentMaxSlopeAngle"=>DynValue.NewNumber(n.NavigationAgentMaxSlopeAngle??45), "AgentMaxStepHeight"=>DynValue.NewNumber(n.NavigationAgentMaxStepHeight??1),
        _=>DynValue.NewString(n.NavigationSupportedMaterials??string.Empty)
    };
    private DynValue SetNavConfigProperty(SceneNode n,string name,DynValue value)
    {
        if(!instances.TryGetValue(n.Id,out var instance)||!IsLiveInstance(n,instance))throw new ScriptRuntimeException("NavigationMeshConfiguration is not live.");
        var canonical=CanonicalNavConfigProperty(name);
        if(canonical=="SupportedMaterials")
        {
            if(value.Type!=DataType.String||value.String.Length>4096)throw new ScriptRuntimeException("SupportedMaterials expects a bounded string.");
            if(GetNavConfigProperty(n,canonical).String==value.String)return DynValue.Nil;
            n.NavigationSupportedMaterials=value.String;
        }
        else
        {
            if(value.Type!=DataType.Number||!double.IsFinite(value.Number)||value.Number<0||value.Number>1000000||canonical=="AgentMaxSlopeAngle"&&value.Number>90)throw new ScriptRuntimeException($"Invalid local {canonical} number.");
            var next=(float)value.Number;
            if(GetNavConfigProperty(n,canonical).Number==next)return DynValue.Nil;
            switch(canonical){case "AgentHeight":n.NavigationAgentHeight=next;break;case "AgentRadius":n.NavigationAgentRadius=next;break;case "AgentMaxSlopeAngle":n.NavigationAgentMaxSlopeAngle=next;break;case "AgentMaxStepHeight":n.NavigationAgentMaxStepHeight=next;break;}
        }
        NotifyPropertyChanged(n,canonical,GetNavConfigProperty(n,canonical));return DynValue.Nil;
    }
}

using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalAssemblyProperty(SceneNode node,string property)=>SceneNodeTypes.IsBasePart(node)&&property.ToLowerInvariant() is ("assemblymass" or "assemblycenterofmass" or "assemblyrootpart");
    private DynValue GetLocalAssemblyProperty(SceneNode node,string property)
    {
        if(!instances.TryGetValue(node.Id,out var instance)||!IsLiveInstance(node,instance))return DynValue.Nil;
        SynchronizeInstances();
        if(!IsLiveInstance(node,instance))return DynValue.Nil;
        return property.ToLowerInvariant() switch
        {
            "assemblymass"=>DynValue.NewNumber(PhysicsSimulationService.AssemblyMass(project,node)),
            "assemblycenterofmass"=>VectorValue(VectorArray(PhysicsSimulationService.AssemblyCenterOfMass(project,node))),
            _=>GetAssemblyRootPartValue(node)
        };
    }
    private void InstallLocalAssemblyRootAlias(SceneNode node,Table instance)
    {
        instance.Set("GetRootPart",DynValue.NewCallback((_,args)=>
        {
            if(!IsLiveInstance(node,instance)||args.Count!=GetInstanceMethodArgumentIndex(node,args))throw new ScriptRuntimeException("GetRootPart takes no arguments on a live BasePart.");
            return GetLocalAssemblyProperty(node,"AssemblyRootPart");
        }));
    }
}

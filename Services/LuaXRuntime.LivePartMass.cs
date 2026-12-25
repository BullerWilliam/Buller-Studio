using BullerStudio.Models;
using System.Runtime.CompilerServices;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed class LocalDerivedPartState(float mass,DynValue properties)
    {
        internal float Mass=mass;
        internal DynValue Properties=properties;
    }

    private readonly ConditionalWeakTable<Table,LocalDerivedPartState> localDerivedPartStates=new();

    private static bool IsLocalDerivedPartProperty(SceneNode node,string property) =>
        SceneNodeTypes.IsBasePart(node)&&property.ToLowerInvariant() is "mass" or "currentphysicalproperties";

    private void InitializeLocalDerivedPartProperties(SceneNode node,Table instance)
    {
        localDerivedPartStates.GetValue(instance,_=>new LocalDerivedPartState(
            PhysicsSimulationService.PartMass(node),PhysicalPropertiesValue(PhysicalPropertiesService.Get(node))));
    }

    private void UpdateLocalDerivedPartProperties(SceneNode node,Table instance,Action<SceneNode,string> changed)
    {
        var state=localDerivedPartStates.GetValue(instance,_=>new LocalDerivedPartState(
            PhysicsSimulationService.PartMass(node),PhysicalPropertiesValue(PhysicalPropertiesService.Get(node))));
        var properties=PhysicalPropertiesService.Get(node);
        if(!TryReadPhysicalProperties(state.Properties,out var previous)||!PhysicalPropertiesEqual(previous,properties))
        {
            state.Properties=PhysicalPropertiesValue(properties);
            changed(node,"CurrentPhysicalProperties");
        }
        float mass=PhysicsSimulationService.PartMass(node);
        if(state.Mass!=mass)
        {
            state.Mass=mass;
            changed(node,"Mass");
        }
    }

    private DynValue GetLiveScriptProperty(SceneNode node,string property) =>
        IsLocalDerivedPartProperty(node,property)?GetLiveDerivedPartProperty(node,property):GetLiveAuthoringProperty(node,property);

    private DynValue GetLiveAuthoringProperty(SceneNode node,string property)
    {
        if (node.Type == "UISizeConstraint" && property.ToLowerInvariant() is "minsize" or "maxsize") SynchronizeInstances();
        return GetPropertyValue(node,property);
    }

    private DynValue GetLiveDerivedPartProperty(SceneNode node,string property)
    {
        if(!instances.TryGetValue(node.Id,out var instance)||!IsLiveInstance(node,instance))return DynValue.Nil;
        SynchronizeInstances();
        if(!IsLiveInstance(node,instance))return DynValue.Nil;
        return GetPropertyValue(node,property);
    }

    private void InstallLocalPartMassMethods(SceneNode node,Table instance)
    {
        var callback=DynValue.NewCallback((_,args)=>
        {
            if(!IsLiveInstance(node,instance)||args.Count!=GetInstanceMethodArgumentIndex(node,args))
                throw new ScriptRuntimeException("GetMass takes no arguments on a live BasePart.");
            return GetLiveDerivedPartProperty(node,"Mass");
        });
        instance.Set("GetMass",callback);
        instance.Set("getMass",callback);
    }
}

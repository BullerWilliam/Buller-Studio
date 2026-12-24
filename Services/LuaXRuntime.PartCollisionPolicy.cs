using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool NoCollisionReferences(SceneNode constraint,string partId)=>constraint.Part0==partId||constraint.Part1==partId;

    private void InstallLocalPartCollisionPolicy(SceneNode part,Table instance)
    {
        instance.Set("GetNoCollisionConstraints",DynValue.NewCallback((_,args)=>
        {
            int i=GetInstanceMethodArgumentIndex(part,args);
            if(!IsLiveInstance(part,instance)||args.Count!=i)throw new ScriptRuntimeException("GetNoCollisionConstraints takes no arguments on a live BasePart.");
            SynchronizeInstances();
            if(!IsLiveInstance(part,instance))throw new ScriptRuntimeException("The BasePart is no longer live.");
            var ids=Parts.Select(p=>p.Id).ToHashSet(StringComparer.Ordinal);
            var result=new Table(script);
            if(!ids.Contains(part.Id))return DynValue.NewTable(result);
            int count=1;
            foreach(var constraint in PhysicsSimulationService.RegisteredNoCollisionConstraints(project,ids))
                if(NoCollisionReferences(constraint,part.Id)&&instances.TryGetValue(constraint.Id,out var table)&&IsLiveInstance(constraint,table))
                    result.Set(count++,DynValue.NewTable(table));
            return DynValue.NewTable(result);
        }));
        instance.Set("CanCollideWith",DynValue.NewCallback((_,args)=>
        {
            int i=GetInstanceMethodArgumentIndex(part,args);
            if(!IsLiveInstance(part,instance)||args.Count!=i+1||ReadLiveInstance(args[i]) is not {} other||!IsBasePart(other))
                throw new ScriptRuntimeException("CanCollideWith expects a live BasePart.");
            SynchronizeInstances();
            if(!IsLiveInstance(part,instance)||!IsLiveInstance(other,args[i].Table))throw new ScriptRuntimeException("The BasePart is no longer live.");
            if(ReferenceEquals(part,other)||!part.CanCollide||!other.CanCollide||
                !GameProjectStore.CanCollisionGroupsCollide(project,part.CollisionGroup,other.CollisionGroup))return DynValue.False;
            var ids=Parts.Select(p=>p.Id).ToHashSet(StringComparer.Ordinal);
            if(!ids.Contains(part.Id)||!ids.Contains(other.Id))return DynValue.False;
            if(PhysicsSimulationService.RegisteredNoCollisionConstraints(project,ids).Any(c=>NoCollisionReferences(c,part.Id)&&NoCollisionReferences(c,other.Id)))return DynValue.False;
            return DynValue.NewBoolean(!GetConnectedParts(part,true).Any(p=>ReferenceEquals(p,other)));
        }));
    }
}

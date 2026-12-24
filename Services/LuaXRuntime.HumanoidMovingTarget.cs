using System.Numerics;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed record LocalWalkGoal(Vector3 Point,SceneNode? Part);
    private readonly Dictionary<string,LocalWalkGoal> localWalkGoals=new(StringComparer.Ordinal);
    private static bool IsLocalWalkGoalProperty(SceneNode node,string name)=>node.Type=="Humanoid"&&name.ToLowerInvariant() is ("walktopoint" or "walktopart");
    private LocalWalkGoal ReadLocalWalkGoal(SceneNode node)=>localWalkGoals.GetValueOrDefault(node.Id)??new(Vector3.Zero,null);
    private static bool ValidLocalWalkPoint(Vector3 point)=>IsFinite(point)&&Math.Abs(point.X)<=1000000&&Math.Abs(point.Y)<=1000000&&Math.Abs(point.Z)<=1000000;

    private bool IsLocalWalkTargetPart(SceneNode part)
    {
        if(!IsBasePart(part))return false;
        var visited=new HashSet<string>(StringComparer.Ordinal);
        for(SceneNode? current=part;current is not null&&visited.Add(current.Id);)
        {
            if(ReferenceEquals(current,project.Workspace))return true;
            if(!instances.TryGetValue(current.Id,out var value)||!IsLiveInstance(current,value))return false;
            current=ReadLiveInstance(value.Get("Parent"));
        }
        return false;
    }

    private bool TryResolveLocalWalkTarget(HumanoidMoveTarget target,out Vector3 destination)
    {
        destination=target.Position;
        if(target.Part is not {} part)return ValidLocalWalkPoint(destination);
        return IsLocalWalkTargetPart(part)&&TryReadLiveAttachmentFrame(part,out var frame)&&
            CFrameDirection.TryPointToWorld(frame,target.Position,out destination)&&ValidLocalWalkPoint(destination);
    }

    private DynValue GetLocalWalkGoalProperty(SceneNode node,string name)
    {
        var goal=ReadLocalWalkGoal(node);
        if(name.Equals("WalkToPoint",StringComparison.OrdinalIgnoreCase))return VectorValue(VectorArray(goal.Point));
        return goal.Part is {} part&&IsLocalWalkTargetPart(part)&&instances.TryGetValue(part.Id,out var value)?DynValue.NewTable(value):DynValue.Nil;
    }

    private void PublishLocalWalkGoal(SceneNode node,LocalWalkGoal previous,LocalWalkGoal next)
    {
        if(previous.Point!=next.Point&&ReadLocalWalkGoal(node)==next&&instances.ContainsKey(node.Id))
            NotifyPropertyChanged(node,"WalkToPoint",VectorValue(VectorArray(next.Point)));
        if(!ReferenceEquals(previous.Part,next.Part)&&ReadLocalWalkGoal(node)==next&&instances.ContainsKey(node.Id))
            NotifyPropertyChanged(node,"WalkToPart",GetLocalWalkGoalProperty(node,"WalkToPart"));
    }

    private SceneNode? ReadLocalWalkPart(DynValue value)
    {
        if(value.Type==DataType.Nil)return null;
        if(ReadLiveInstance(value) is not {} part||!IsLocalWalkTargetPart(part))throw new ScriptRuntimeException("WalkToPart must be a live local Workspace BasePart or nil.");
        return part;
    }

    private DynValue SetLocalWalkGoalProperty(SceneNode node,string name,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("The Humanoid is no longer live.");
        var previous=ReadLocalWalkGoal(node);LocalWalkGoal next;
        if(name.Equals("WalkToPoint",StringComparison.OrdinalIgnoreCase))
        {
            if(!TryReadVector3(value,out var point)||!ValidLocalWalkPoint(point))throw new ScriptRuntimeException("WalkToPoint expects a finite bounded Vector3.");
            next=previous with{Point=point};
        }
        else next=previous with{Part=ReadLocalWalkPart(value)};
        if(previous==next)return DynValue.Nil;
        localWalkGoals[node.Id]=next;
        FinishHumanoidMoveTo(node.Id,false);
        PublishLocalWalkGoal(node,previous,next);
        return DynValue.Nil;
    }

    private DynValue StartLocalHumanoidMoveTo(SceneNode node,Table instance,CallbackArguments args)
    {
        int i=GetInstanceMethodArgumentIndex(node,args);
        if(!IsLiveInstance(node,instance)||args.Count<i+1||args.Count>i+2||!TryReadVector3(args[i],out var point)||!ValidLocalWalkPoint(point))
            throw new ScriptRuntimeException("Humanoid:MoveTo expects a finite bounded world Vector3 and optional BasePart.");
        var part=args.Count==i+2?ReadLocalWalkPart(args[i+1]):null;
        var local=point;
        if(part is not null&&(!TryReadLiveAttachmentFrame(part,out var frame)||!CFrameDirection.TryToObjectRigid(frame,point,true,out local)))
            throw new ScriptRuntimeException("The moving target has no valid local transform.");
        if(node.PlatformStand)return DynValue.Nil;
        var previous=ReadLocalWalkGoal(node);var next=new LocalWalkGoal(point,part);
        localWalkGoals[node.Id]=next;
        humanoidScriptMoveIntent.Remove(node);
        humanoidMoveTargets[node.Id]=new HumanoidMoveTarget(local,part);
        if(TryGetHumanoidRoot(node,out var root))SetHumanoidHorizontalVelocity(root,Vector3.Zero);
        PublishLocalWalkGoal(node,previous,next);
        return DynValue.Nil;
    }

    private void CancelInvalidLocalWalkPart(SceneNode humanoid,SceneNode? part)
    {
        var previous=ReadLocalWalkGoal(humanoid);
        var next=ReferenceEquals(previous.Part,part)?previous with{Part=null}:previous;
        if(previous!=next)localWalkGoals[humanoid.Id]=next;
        FinishHumanoidMoveTo(humanoid.Id,false);
        PublishLocalWalkGoal(humanoid,previous,next);
    }

    private void ClearDestroyedLocalWalkParts(HashSet<string> ids)
    {
        foreach(var (id,goal) in localWalkGoals.ToArray())
        {
            if(goal.Part is not {} part||!ids.Contains(part.Id)||FindNode(id) is not {Type:"Humanoid"} humanoid)continue;
            if(ReadLocalWalkGoal(humanoid)!=goal)continue;
            CancelInvalidLocalWalkPart(humanoid,part);
        }
    }
}

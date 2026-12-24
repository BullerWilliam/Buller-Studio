using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalPairedMechanicalConstraint(SceneNode node)=>node.Type is
        "LineForce" or "SpringConstraint" or "TorsionSpringConstraint" or "RopeConstraint" or "RodConstraint" or
        "BallSocketConstraint" or "HingeConstraint" or "PrismaticConstraint" or "CylindricalConstraint" or "PlaneConstraint" or "UniversalConstraint" or "RigidConstraint" ||
        node.Type is ("AlignPosition" or "AlignOrientation")&&node.AlignmentMode=="TwoAttachment";

    private IEnumerable<SceneNode> RegisteredLocalPartJoints(SceneNode part,SceneNode[] parts)
    {
        var ids=parts.Select(p=>p.Id).ToHashSet(StringComparer.Ordinal);
        if(!ids.Contains(part.Id))yield break;
        foreach(var joint in PhysicsSimulationService.RegisteredRigidJoints(project,ids))
            if(joint.Part0==part.Id||joint.Part1==part.Id)yield return joint;
        var owners=parts.SelectMany(p=>p.Children.Where(child=>child.Type=="Attachment").Select(child=>(child.Id,PartId:p.Id)))
            .ToDictionary(pair=>pair.Id,pair=>pair.PartId,StringComparer.Ordinal);
        foreach(var constraint in GameProjectStore.Flatten(project.Workspace.Children))
            if(constraint.Enabled&&IsLocalPairedMechanicalConstraint(constraint)&&owners.TryGetValue(constraint.Attachment0,out var first)&&
                owners.TryGetValue(constraint.Attachment1,out var second)&&first!=second&&(first==part.Id||second==part.Id))yield return constraint;
    }

    private void InstallLocalPartJoints(SceneNode part,Table instance)
    {
        instance.Set("GetJoints",DynValue.NewCallback((_,args)=>
        {
            int i=GetInstanceMethodArgumentIndex(part,args);
            if(!IsLiveInstance(part,instance)||args.Count!=i)throw new ScriptRuntimeException("GetJoints takes no arguments on a live BasePart.");
            SynchronizeInstances();
            if(!IsLiveInstance(part,instance))throw new ScriptRuntimeException("The BasePart is no longer live.");
            var result=new Table(script);int index=1;
            foreach(var joint in RegisteredLocalPartJoints(part,Parts.ToArray()))
                if(instances.TryGetValue(joint.Id,out var value)&&IsLiveInstance(joint,value))result.Set(index++,DynValue.NewTable(value));
            return DynValue.NewTable(result);
        }));
        instance.Set("IsGrounded",DynValue.NewCallback((_,args)=>
        {
            int i=GetInstanceMethodArgumentIndex(part,args);
            if(!IsLiveInstance(part,instance)||args.Count!=i)throw new ScriptRuntimeException("IsGrounded takes no arguments on a live BasePart.");
            SynchronizeInstances();
            if(!IsLiveInstance(part,instance))throw new ScriptRuntimeException("The BasePart is no longer live.");
            if(!Parts.Any(p=>ReferenceEquals(p,part)))return DynValue.False;
            return DynValue.NewBoolean(part.Anchored||GetConnectedParts(part,true).Any(p=>p.Anchored));
        }));
    }
}

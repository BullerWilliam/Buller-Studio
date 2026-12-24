using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private SceneNode RequireLocalPrimaryPart(SceneNode model,Table instance)
    {
        if(!IsLiveInstance(model,instance))throw new ScriptRuntimeException("The Model is no longer live.");
        SynchronizeInstances();
        if(!IsLiveInstance(model,instance))throw new ScriptRuntimeException("The Model is no longer live.");
        var primary=GameProjectStore.Flatten(model.Children).FirstOrDefault(part=>part.Id==model.PrimaryPart&&SceneNodeTypes.IsBasePart(part));
        if(primary is null||!instances.TryGetValue(primary.Id,out var primaryInstance)||!IsLiveInstance(primary,primaryInstance))
            throw new ScriptRuntimeException("Model requires a live descendant PrimaryPart.");
        return primary;
    }

    private void InstallLocalPrimaryPartCFrame(SceneNode model,Table instance)
    {
        instance.Set("GetPrimaryPartCFrame",DynValue.NewCallback((_,args)=>
        {
            if(args.Count!=GetInstanceMethodArgumentIndex(model,args))
                throw new ScriptRuntimeException("GetPrimaryPartCFrame takes no arguments.");
            var primary=RequireLocalPrimaryPart(model,instance);
            return GetBasePartCFrame(primary);
        }));
        instance.Set("SetPrimaryPartCFrame",DynValue.NewCallback((_,args)=>
        {
            int index=GetInstanceMethodArgumentIndex(model,args);
            if(args.Count!=index+1||!IsTypedValue(args[index],"CFrame")||!cframeComponents.TryGetValue(args[index].Table,out var frame)||
                !CFrameOrthonormalization.TryNormalize(frame,out var body)||body.Take(3).Any(v=>Math.Abs(v)>1000000))
                throw new ScriptRuntimeException("SetPrimaryPartCFrame requires a finite bounded CFrame.");
            var primary=RequireLocalPrimaryPart(model,instance);
            if(InstancePivotMath.TryFrame(primary.Position,primary.Rotation,out var current)&&current.SequenceEqual(frame))return DynValue.Nil;
            var target=body;
            if(primary.BasePartPivotOffset is {} offset&&!CFrameDirection.TryCompose(body,offset,false,out target))
                throw new ScriptRuntimeException("Invalid PrimaryPart pivot offset.");
            if(!MoveLocalPivotTo(model,target))throw new ScriptRuntimeException("The requested primary frame cannot be applied to this local Model.");
            return DynValue.Nil;
        }));
    }

    private bool MoveLocalPivotTo(SceneNode node,float[] target)
    {
        var moved = PivotToMath.Walk(node).Where(PivotToMath.IsPhysical).ToArray();
        var pendingParts = moved.Where(SceneNodeTypes.IsBasePart).Where(part => instances.ContainsKey(part.Id))
            .Select(part => (Part: part, Position: part.Position, Rotation: part.Rotation)).ToArray();
        var translated = false;
        try
        {
            foreach (var (part, position, rotation) in pendingParts)
            {
                if (TryReadVector3(instances[part.Id].Get("Position"), out var pendingPosition))
                    part.Position = [pendingPosition.X, pendingPosition.Y, pendingPosition.Z];
                if (TryReadVector3(instances[part.Id].Get("Rotation"), out var pendingRotation))
                    part.Rotation = [pendingRotation.X, pendingRotation.Y, pendingRotation.Z];
            }
            translated = PivotToMath.TryMove(node, target, SceneModelService.TryGetPivotFrame);
        }
        finally
        {
            if (!translated)
                foreach (var (part, position, rotation) in pendingParts)
                {
                    part.Position = position;
                    part.Rotation = rotation;
                }
        }
        if (!translated) return false;
        foreach (var child in moved)
        {
            if (instances.TryGetValue(child.Id, out var childInstance))
            {
                PublishPosition(child, childInstance, VectorValue(SceneNodeTypes.IsModel(child) ? SceneModelService.GetPivot(child) : child.Position));
                childInstance.Set("Rotation", VectorValue(child.Rotation));
            }
            if (SceneNodeTypes.IsBasePart(child)) scriptDrivenTransformChanges.Add(child.Id);
        }
        foreach(var part in moved.Where(SceneNodeTypes.IsBasePart))RefreshBasePartModelAncestors(part);
        foreach (var child in moved)
            if (instances.ContainsKey(child.Id))
            {
                propertyChanged?.Invoke(child, "Position", GetPropertyValue(child, "Position"));
                propertyChanged?.Invoke(child, "Rotation", GetPropertyValue(child, "Rotation"));
                if(SceneNodeTypes.IsBasePart(child))NotifyPropertyChanged(child,"CFrame",GetBasePartCFrame(child));
                else if(SceneModelService.TryGetPivotFrame(child,out var frame))NotifyPropertyChanged(child,"WorldPivot",MakeCFrame(frame));
            }
        return true;
    }
}

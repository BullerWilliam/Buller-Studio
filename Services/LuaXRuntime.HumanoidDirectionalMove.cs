using System.Numerics;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly Dictionary<SceneNode,(SceneNode Root,Vector3 Input,SceneNode? Player)> humanoidScriptMoveIntent=new(ReferenceEqualityComparer.Instance);

    private bool TryGetLocalScriptMove(SceneNode humanoid,SceneNode root,out Vector3 input)
    {
        input=Vector3.Zero;
        if(!humanoidScriptMoveIntent.TryGetValue(humanoid,out var sample))return false;
        if(!ReferenceEquals(root,sample.Root)||humanoid.Health<=0||humanoid.PlatformStand||IsHumanoidSeated(humanoid)||!IsHumanoidInWorkspace(humanoid)||
            !IsHumanoidInWorkspace(root)||!TryGetHumanoidRoot(humanoid,out var current)||!ReferenceEquals(root,current))
        {
            humanoidScriptMoveIntent.Remove(humanoid);return false;
        }
        if(sample.Player is {} player&&(!instances.ContainsKey(player.Id)||!project.Players.Children.Contains(player)||FindParentNode(humanoid)?.Id!=player.Character))
        {
            StopLocalPlayerOwnedMove(humanoid,sample.Root);return false;
        }
        input=sample.Input;return true;
    }

    private Vector3 LocalHorizontalMove(Vector3 input,bool cameraRelative)
    {
        double length=Math.Sqrt((double)input.X*input.X+(double)input.Z*input.Z);
        var horizontal=length>1?new Vector3((float)(input.X/length),0,(float)(input.Z/length)):new Vector3(input.X,0,input.Z);
        if(!cameraRelative||horizontal==Vector3.Zero)return horizontal;
        var camera=project.Workspace.Children.FirstOrDefault(n=>n.Type=="Camera");
        if(camera is null)throw new ScriptRuntimeException("Camera-relative movement requires a local CurrentCamera.");
        Vector3 look,right;
        if(localRenderedCameraPose?.Invoke(camera) is {} pose&&IsFinite(pose.LookDirection)&&IsFinite(pose.UpDirection))
        {
            look=pose.LookDirection;right=Vector3.Cross(look,pose.UpDirection);
        }
        else if(TryReadLiveAttachmentFrame(camera,out var frame))
        {
            look=new(-frame[5],-frame[8],-frame[11]);right=new(frame[3],frame[6],frame[9]);
        }
        else throw new ScriptRuntimeException("The local camera has no valid orientation.");
        look.Y=0;right.Y=0;
        if(IsFinite(look)&&look.LengthSquared()>1e-8f)
        {
            look=Vector3.Normalize(look);right=Vector3.Cross(look,Vector3.UnitY);
        }
        else if(IsFinite(right)&&right.LengthSquared()>1e-8f)
        {
            right=Vector3.Normalize(right);look=Vector3.Cross(Vector3.UnitY,right);
        }
        else throw new ScriptRuntimeException("The local camera has no horizontal heading.");
        return right*horizontal.X-look*horizontal.Z;
    }

    private void InstallLocalHumanoidDirectionalMove(SceneNode humanoid,Table instance)
    {
        instance.Set("Move",DynValue.NewCallback((_,args)=>
        {
            int i=GetInstanceMethodArgumentIndex(humanoid,args);
            if(!IsLiveInstance(humanoid,instance)||args.Count<i+1||args.Count>i+2||!TryReadVector3(args[i],out var input)||
                args.Count==i+2&&args[i+1].Type!=DataType.Boolean)
                throw new ScriptRuntimeException("Humanoid:Move expects Vector3 and optional relativeToCamera boolean.");
            SynchronizeInstances();
            if(!IsLiveInstance(humanoid,instance))throw new ScriptRuntimeException("The Humanoid is no longer live.");
            var direction=LocalHorizontalMove(input,args.Count==i+2&&args[i+1].Boolean);
            return ApplyLocalHumanoidDirection(humanoid,instance,direction,null);
        }));
    }

    private DynValue ApplyLocalHumanoidDirection(SceneNode humanoid,Table instance,Vector3 direction,SceneNode? player)
    {
        if(!TryGetHumanoidRoot(humanoid,out var root)||!IsHumanoidInWorkspace(humanoid)||!IsHumanoidInWorkspace(root)||humanoid.Health<=0||humanoid.PlatformStand||IsHumanoidSeated(humanoid))
        {humanoidScriptMoveIntent.Remove(humanoid);return DynValue.Nil;}
        bool cancelled=humanoidMoveTargets.Remove(humanoid.Id);
        humanoidScriptMoveIntent[humanoid]=(root,direction,player);
        if(!root.Anchored)SetHumanoidHorizontalVelocity(root,direction*Math.Clamp(humanoid.WalkSpeed,0,1000));
        instance.Set("MoveDirection",VectorValue(VectorArray(direction.LengthSquared()>1e-8f?Vector3.Normalize(direction):Vector3.Zero)));
        if(cancelled&&humanoidMoveToFinishedCallbacks.TryGetValue(humanoid.Id,out var callbacks))
            foreach(var callback in callbacks.ToArray())StartConnectedInteractionCallback(callback,DynValue.False);
        return DynValue.Nil;
    }

    private void UpdateLocalHumanoidDirectionalMoves()
    {
        foreach(var (humanoid,sample) in humanoidScriptMoveIntent.ToArray())
            if(TryGetLocalScriptMove(humanoid,sample.Root,out var direction)&&!humanoidMoveTargets.ContainsKey(humanoid.Id)&&!sample.Root.Anchored)
                SetHumanoidHorizontalVelocity(sample.Root,direction*Math.Clamp(humanoid.WalkSpeed,0,1000));
    }
}

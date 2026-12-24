using System.Numerics;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void StopLocalPlayerOwnedMove(SceneNode humanoid,SceneNode root)
    {
        humanoidScriptMoveIntent.Remove(humanoid);
        if(instances.ContainsKey(root.Id)&&IsHumanoidInWorkspace(root)&&!root.Anchored)SetHumanoidHorizontalVelocity(root,Vector3.Zero);
        if(instances.TryGetValue(humanoid.Id,out var instance))instance.Set("MoveDirection",VectorValue([0,0,0]));
    }

    private void CancelLocalPlayerOwnedMove(SceneNode player)
    {
        foreach(var (humanoid,sample) in humanoidScriptMoveIntent.ToArray())
            if(ReferenceEquals(sample.Player,player))StopLocalPlayerOwnedMove(humanoid,sample.Root);
    }

    private void InstallLocalPlayerMove(SceneNode player,Table instance)
    {
        instance.Set("Move",DynValue.NewCallback((_,args)=>
        {
            int i=GetInstanceMethodArgumentIndex(player,args);
            if(!IsLiveInstance(player,instance)||args.Count<i+1||args.Count>i+2||!TryReadVector3(args[i],out var input)||
                args.Count==i+2&&args[i+1].Type!=DataType.Boolean)
                throw new ScriptRuntimeException("Player:Move expects Vector3 and optional relativeToCamera boolean.");
            bool relative=args.Count==i+2&&args[i+1].Boolean;
            if(relative&&player.Id!=localPlayerId)throw new ScriptRuntimeException("Only the local player has a camera in local simulation.");
            SynchronizeInstances();
            if(!IsLiveInstance(player,instance))throw new ScriptRuntimeException("The Player is no longer live.");
            var direction=LocalHorizontalMove(input,relative);
            if(!project.Players.Children.Contains(player)||ReadLiveInstance(GetCharacterValue(player)) is not {} character||
                !IsHumanoidInWorkspace(character)||character.Children.FirstOrDefault(c=>c.Type=="Humanoid"&&instances.ContainsKey(c.Id)) is not {} humanoid||
                !instances.TryGetValue(humanoid.Id,out var humanoidInstance))
            {CancelLocalPlayerOwnedMove(player);return DynValue.Nil;}
            foreach(var (old,sample) in humanoidScriptMoveIntent.ToArray())
                if(!ReferenceEquals(old,humanoid)&&ReferenceEquals(sample.Player,player))StopLocalPlayerOwnedMove(old,sample.Root);
            return ApplyLocalHumanoidDirection(humanoid,humanoidInstance,direction,player);
        }));
    }
}

using System.Numerics;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalPlatformStandProperty(SceneNode node,string property) =>
        node.Type=="Humanoid"&&property.Equals("PlatformStand",StringComparison.OrdinalIgnoreCase);

    private DynValue SetLocalPlatformStand(SceneNode node,DynValue value)
    {
        if(value.Type!=DataType.Boolean||!instances.TryGetValue(node.Id,out var instance)||!IsLiveInstance(node,instance))
            throw new ScriptRuntimeException("PlatformStand expects a boolean on a live Humanoid.");
        if(node.PlatformStand==value.Boolean)return DynValue.Nil;
        node.PlatformStand=value.Boolean;
        bool hadJump=node.Jump;
        node.Jump=false;instance.Set("Jump",DynValue.False);
        bool cancelled=false;
        if(node.PlatformStand)
        {
            cancelled=humanoidMoveTargets.Remove(node.Id);
            bool moving=cancelled;
            if(humanoidScriptMoveIntent.Remove(node,out var scriptMove)&&scriptMove.Input!=Vector3.Zero)moving=true;
            if(humanoidInputIntent.Remove(node,out var hostMove)&&hostMove.Input!=Vector3.Zero)moving=true;
            if(moving&&TryGetHumanoidRoot(node,out var root))SetHumanoidHorizontalVelocity(root,Vector3.Zero);
            instance.Set("MoveDirection",VectorValue([0,0,0]));
            if(IsHumanoidSeated(node))SetHumanoidSitState(node,false);
        }
        if(hadJump)NotifyPropertyChanged(node,"Jump",DynValue.False);
        NotifyPropertyChanged(node,"PlatformStand",DynValue.NewBoolean(node.PlatformStand));
        if(cancelled&&humanoidMoveToFinishedCallbacks.TryGetValue(node.Id,out var callbacks))
            foreach(var callback in callbacks.ToArray())StartConnectedInteractionCallback(callback,DynValue.False);
        return DynValue.Nil;
    }
}

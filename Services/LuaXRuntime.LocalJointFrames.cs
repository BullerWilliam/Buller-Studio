using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private (float[] Position,float[] Rotation) PendingJointFrame(SceneNode node,string frame)
    {
        var (position,rotation)=LocalJointFrameMath.Read(node,frame);
        if(!instances.TryGetValue(node.Id,out var table))return (position,rotation);
        var aliases=LocalJointFrameMath.Aliases(frame);
        float[] Read(string property,float[] fallback,float max)
        {
            var value=table.Get(property);
            if(value.Type!=DataType.Table)return fallback;
            var vector=ReadVector(value,fallback);
            return vector.All(float.IsFinite)?LimitVector(vector,-max,max):fallback;
        }
        return(Read(aliases.Position,position,1000000),Read(aliases.Rotation,rotation,360000));
    }
    private DynValue GetLocalJointFrameProperty(SceneNode node,string property)
    {
        var name=LocalJointFrameMath.FrameName(node,property)!;
        var (position,rotation)=PendingJointFrame(node,name);
        if(LocalJointFrameMath.IsCanonical(node,property))
            return InstancePivotMath.TryFrame(position,rotation,out var frame)?MakeCFrame(frame):DynValue.Nil;
        return VectorValue(property.EndsWith("Position",StringComparison.OrdinalIgnoreCase)?position:rotation);
    }
    private void PublishLocalJointFrame(SceneNode node,Table instance,string frame)
    {
        var aliases=LocalJointFrameMath.Aliases(frame);var (position,rotation)=LocalJointFrameMath.Read(node,frame);
        instance.Set(aliases.Position,VectorValue(position));
        instance.Set(aliases.Rotation,VectorValue(rotation));
    }
    private DynValue SetLocalJointFrameProperty(SceneNode node,string property,DynValue value)
    {
        if(!instances.TryGetValue(node.Id,out var instance)||!IsLiveInstance(node,instance))
            throw new ScriptRuntimeException("The joint is no longer live.");
        var name=LocalJointFrameMath.FrameName(node,property)!;
        var (oldPosition,oldRotation)=LocalJointFrameMath.Read(node,name);
        float[] position,rotation;
        if(LocalJointFrameMath.IsCanonical(node,property))
        {
            if(!IsTypedValue(value,"CFrame")||!cframeComponents.TryGetValue(value.Table,out var frame)||
                !LocalJointFrameMath.TryDecompose(frame,out position,out rotation))
                throw new ScriptRuntimeException("Expected a finite rigid joint CFrame within local position bounds.");
            if(LocalJointFrameMath.SameRotation(oldRotation,rotation))rotation=oldRotation;
        }
        else
        {
            (position,rotation)=PendingJointFrame(node,name);
            if(value.Type!=DataType.Table)throw new ScriptRuntimeException("Expected a joint vector.");
            bool isPosition=property.EndsWith("Position",StringComparison.OrdinalIgnoreCase);
            var requested=ReadVector(value,isPosition?position:rotation);
            if(!requested.All(float.IsFinite))throw new ScriptRuntimeException("Expected a finite joint vector.");
            if(isPosition)position=LimitVector(requested,-1000000,1000000);
            else rotation=LimitVector(requested,-360000,360000);
        }
        bool positionChanged=!oldPosition.SequenceEqual(position);
        bool rotationChanged=!oldRotation.SequenceEqual(rotation);
        bool frameChanged=positionChanged||!LocalJointFrameMath.SameRotation(oldRotation,rotation);
        LocalJointFrameMath.Store(node,name,position,rotation);
        PublishLocalJointFrame(node,instance,name);
        var aliases=LocalJointFrameMath.Aliases(name);
        if(positionChanged)NotifyPropertyChanged(node,aliases.Position,VectorValue(position));
        if(rotationChanged)NotifyPropertyChanged(node,aliases.Rotation,VectorValue(rotation));
        if(frameChanged)NotifyPropertyChanged(node,name,GetLocalJointFrameProperty(node,name));
        return DynValue.Nil;
    }
}

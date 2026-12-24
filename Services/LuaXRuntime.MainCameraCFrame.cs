using System.Numerics;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private DynValue GetLocalMainCameraCFrame(SceneNode node)
    {
        if(node.CameraMode=="Subject"&&ReferenceEquals(node,project.Workspace.Children.FirstOrDefault(child=>child.Type=="Camera"))&&
            localRenderedCameraPose?.Invoke(node) is {} pose)
        {
            var basis=Vector3.Cross(Vector3.Normalize(pose.LookDirection),Vector3.Normalize(pose.UpDirection));
            if(IsFinite(basis)&&basis.LengthSquared()>1e-12f&&CFrameDirection.TryLook(pose.Position,pose.LookDirection,pose.UpDirection,false,out var rendered))
                return MakeCFrame(rendered);
        }
        return TryReadLiveAttachmentFrame(node,out var authored)?MakeCFrame(authored):DynValue.Nil;
    }

    public void SynchronizeLocalCameraTransform(SceneNode node)
    {
        if(node.Type!="Camera"||node.CameraMode!="Custom"||!ReferenceEquals(node,project.Workspace.Children.FirstOrDefault(child=>child.Type=="Camera"))||
            !instances.TryGetValue(node.Id,out var instance)||!IsLiveInstance(node,instance)||!InstancePivotMath.TryFrame(node.Position,node.Rotation,out var frame))return;
        bool moved=!TryReadVector3(instance.Get("Position"),out var oldPosition)||!node.Position.SequenceEqual(VectorArray(oldPosition));
        bool turned=!TryReadVector3(instance.Get("Rotation"),out var oldRotation)||!node.Rotation.SequenceEqual(VectorArray(oldRotation));
        if(!moved&&!turned)return;
        instance.Set("Position",VectorValue(node.Position));instance.Set("Rotation",VectorValue(node.Rotation));
        if(moved)NotifyPropertyChanged(node,"Position",VectorValue(node.Position));
        if(turned)NotifyPropertyChanged(node,"Rotation",VectorValue(node.Rotation));
        NotifyPropertyChanged(node,"CFrame",MakeCFrame(frame));
    }
}

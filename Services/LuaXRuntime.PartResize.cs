using System.Numerics;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly HashSet<string> resizingLocalParts=new(StringComparer.Ordinal);
    private static bool IsLocalResizablePrimitive(SceneNode node)=>node.Type is "Part" or "WedgePart" or "CornerWedgePart";
    private static bool IsLocalResizeProperty(SceneNode node,string name)=>IsLocalResizablePrimitive(node)&&name.ToLowerInvariant() is ("resizeincrement" or "resizeablefaces");
    private DynValue GetLocalResizeProperty(SceneNode node,string name)=>name.Equals("ResizeIncrement",StringComparison.OrdinalIgnoreCase)?DynValue.NewNumber(1):MakePartHandleMask(63,false);

    private bool HasLocalResizeJoint(SceneNode part)
    {
        var attachments=GameProjectStore.Flatten(part.Children).Where(SceneNodeTypes.IsAttachment).Select(n=>n.Id).ToHashSet(StringComparer.Ordinal);
        foreach(var joint in KnownNodes())
        {
            if(joint.Type is ("WeldConstraint" or "Weld" or "Motor" or "Motor6D")&&(joint.Part0==part.Id||joint.Part1==part.Id))return true;
            if(IsAttachmentConstraint(joint.Type)&&(attachments.Contains(joint.Attachment0)||attachments.Contains(joint.Attachment1)))return true;
        }
        return false;
    }

    private void InstallLocalPartResize(SceneNode node,Table instance)
    {
        var method=DynValue.NewCallback((_,args)=>
        {
            int i=GetInstanceMethodArgumentIndex(node,args);
            if(!IsLiveInstance(node,instance)||args.Count!=i+2||args[i].Type!=DataType.String||args[i+1].Type!=DataType.Number)
                throw new ScriptRuntimeException("BasePart:Resize expects NormalId and deltaAmount on a live BasePart.");
            double delta=args[i+1].Number;
            if(!IsLocalResizablePrimitive(node)||!AxisFaceGeometry.TryFace(args[i].String,out var normal)||
                !double.IsFinite(delta)||delta==0||delta!=Math.Truncate(delta)||Math.Abs(delta)>1000000||resizingLocalParts.Contains(node.Id))return DynValue.False;
            SynchronizeInstances();
            if(!IsLiveInstance(node,instance))throw new ScriptRuntimeException("The BasePart is no longer live.");
            if(FindParentNode(node)?.Type=="Terrain"&&LocalTerrainRegionData.TryCell(node,out var ignoredCell)||HasLocalResizeJoint(node))return DynValue.False;
            int axis=normal.X!=0?0:normal.Y!=0?1:2;
            if(node.Size.Length!=3||node.Position.Length!=3||node.Rotation.Length!=3||
                !node.Size.All(float.IsFinite)||!node.Position.All(float.IsFinite)||!node.Rotation.All(float.IsFinite))return DynValue.False;
            double dimension=node.Size[axis]+delta;
            if(dimension<.001||dimension>1000000)return DynValue.False;
            var direction=Vector3.TransformNormal(normal,RotationMath.FromDegrees(node.Rotation));
            var center=new Vector3(node.Position[0],node.Position[1],node.Position[2])+direction*(float)(delta/2);
            if(!IsFinite(center)||Math.Abs(center.X)>1000000||Math.Abs(center.Y)>1000000||Math.Abs(center.Z)>1000000)return DynValue.False;
            if(!resizingLocalParts.Add(node.Id))return DynValue.False;
            try
            {
                var size=(float[])node.Size.Clone();size[axis]=(float)dimension;
                node.Size=size;node.Position=VectorArray(center);
                instance.Set("Size",VectorValue(size));instance.Set("Position",VectorValue(node.Position));
                RefreshBasePartModelAncestors(node);MarkScriptDrivenTransform(node);
                NotifyPropertyChanged(node,"Size",VectorValue(node.Size));
                if(IsLiveInstance(node,instance))NotifyPropertyChanged(node,"Position",VectorValue(node.Position));
                if(IsLiveInstance(node,instance))NotifyPropertyChanged(node,"CFrame",GetBasePartCFrame(node));
                return DynValue.True;
            }
            finally{resizingLocalParts.Remove(node.Id);}
        });
        instance.Set("Resize",method);instance.Set("resize",method);
    }
}

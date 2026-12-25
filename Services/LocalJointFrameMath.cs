using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class LocalJointFrameMath
{
    internal static string? FrameName(SceneNode node,string property)
    {
        if(node.Type is not ("Weld" or "ManualWeld" or "ManualGlue" or "Snap" or "Motor" or "Motor6D"))return null;
        return property.ToLowerInvariant() switch
        {
            "c0" or "part0offsetposition" or "part0offsetrotation"=>"C0",
            "c1" or "part1offsetposition" or "part1offsetrotation"=>"C1",
            "transform" or "transformposition" or "transformrotation" when node.Type=="Motor6D"=>"Transform",
            _=>null
        };
    }
    internal static bool IsCanonical(SceneNode node,string property)=>FrameName(node,property) is {} name&&name.Equals(property,StringComparison.OrdinalIgnoreCase);
    internal static (string Position,string Rotation) Aliases(string frame)=>frame switch
    {
        "C0"=>("Part0OffsetPosition","Part0OffsetRotation"),
        "C1"=>("Part1OffsetPosition","Part1OffsetRotation"),
        _=>("TransformPosition","TransformRotation")
    };
    internal static (float[] Position,float[] Rotation) Read(SceneNode node,string frame)=>frame switch
    {
        "C0"=>(node.Part0OffsetPosition,node.Part0OffsetRotation),
        "C1"=>(node.Part1OffsetPosition,node.Part1OffsetRotation),
        _=>(node.MotorTransformPosition,node.MotorTransformRotation)
    };
    internal static void Store(SceneNode node,string frame,float[] position,float[] rotation)
    {
        switch(frame)
        {
            case "C0":node.Part0OffsetPosition=position;node.Part0OffsetRotation=rotation;break;
            case "C1":node.Part1OffsetPosition=position;node.Part1OffsetRotation=rotation;break;
            default:node.MotorTransformPosition=position;node.MotorTransformRotation=rotation;break;
        }
    }
    internal static bool TryDecompose(float[] frame,out float[] position,out float[] rotation)
    {
        position=[];rotation=[];
        if(!CFrameDirection.IsRigid(frame)||frame.Take(3).Any(v=>Math.Abs(v)>1000000))return false;
        position=frame[..3];rotation=PivotToMath.Degrees(frame);
        return InstancePivotMath.TryFrame(position,rotation,out var recomposed)&&
            Enumerable.Range(3,9).All(i=>Math.Abs(recomposed[i]-frame[i])<=.00002f);
    }
    internal static bool SameRotation(float[] previous,float[] next)
    {
        return InstancePivotMath.TryFrame([0,0,0],previous,out var a)&&InstancePivotMath.TryFrame([0,0,0],next,out var b)
            &&Enumerable.Range(3,9).All(i=>Math.Abs(a[i]-b[i])<=.000001f);
    }
}

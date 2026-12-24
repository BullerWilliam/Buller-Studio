using System.Numerics;
using BullerStudio.Services;

namespace BullerStudio.Models;

public sealed class LocalDragDetectorData
{
    public static readonly string[] BooleanFields=["ApplyAtCenterOfMass","Enabled","RunLocally"];
    public static readonly string[] VectorFields=["Orientation","Axis","SecondaryAxis","WorldAxis","WorldSecondaryAxis","MinDragTranslation","MaxDragTranslation"];
    public static readonly string[] NumericFields=["MaxActivationDistance","MaxDragAngle","MinDragAngle","MaxForce","MaxTorque","Responsiveness","TrackballRadialPullFactor","TrackballRollFactor"];
    public static readonly string[] UriFields=["ActivatedCursorIcon","ActivatedCursorIconContent","CursorIcon","CursorIconContent"];
    public static readonly string[] KeyFields=["KeyboardModeSwitchKeyCode","GamepadModeSwitchKeyCode","VRSwitchKeyCode"];
    public static readonly Dictionary<string,string[]> Enums=new()
    {
        ["DragStyle"]=["TranslateLine","TranslatePlane","TranslatePlaneOrLine","TranslateLineOrPlane","TranslateViewPlane","RotateAxis","RotateTrackball","Scriptable","BestForDevice"],
        ["ResponseStyle"]=["Geometric","Physical","Custom"],
        ["PermissionPolicy"]=["Nobody","Everybody","Scriptable"]
    };
    public static readonly string[] Properties=[..BooleanFields,..VectorFields,..NumericFields,..UriFields,..KeyFields,..Enums.Keys,"DragFrame","ReferenceInstance"];
    public Dictionary<string,bool> Booleans {get;set;}=new();
    public Dictionary<string,float[]> Vectors {get;set;}=new();
    public Dictionary<string,double> Numbers {get;set;}=new();
    public Dictionary<string,string> Text {get;set;}=new();
    public string ReferenceId {get;set;}=string.Empty;
    public float[] DragFrame {get;set;}=SceneNode.IdentityCFrame();
    public float[] MotionFrame {get;set;}=SceneNode.IdentityCFrame();
    public static bool IsDrag(SceneNode? node)=>node?.Type=="DragDetector";
    public static bool CanParent(SceneNode source,SceneNode? parent)=>source.Children.Count==0&&parent is not null&&(SceneNodeTypes.IsBasePart(parent)||SceneNodeTypes.IsModel(parent));
    public bool GetBool(string name)=>Booleans.GetValueOrDefault(name,name=="Enabled");
    public double GetNumber(string name)=>Numbers.GetValueOrDefault(name,name switch {"MaxActivationDistance"=>32,"MaxForce" or "MaxTorque"=>10000,"Responsiveness"=>10,"TrackballRadialPullFactor" or "TrackballRollFactor"=>1,_=>0});
    public string GetText(string name)=>Text.GetValueOrDefault(UriKey(name),name switch {"DragStyle"=>"BestForDevice","ResponseStyle"=>"Geometric","PermissionPolicy"=>"Everybody","KeyboardModeSwitchKeyCode"=>"LeftControl","GamepadModeSwitchKeyCode"=>"ButtonL1","VRSwitchKeyCode"=>"ButtonL1",_=>string.Empty});
    public static string UriKey(string name)=>name.EndsWith("Content",StringComparison.Ordinal)?name[..^7]:name;
    public bool TrySetNumber(string name,double value)
    {
        if(!double.IsFinite(value)||Math.Abs(value)>float.MaxValue)return false;
        if(name.StartsWith("Trackball",StringComparison.Ordinal))value=Math.Clamp(value,0,1);
        else if(name is "MaxActivationDistance" or "MaxForce" or "MaxTorque" or "Responsiveness")value=Math.Max(0,value);
        Numbers[name]=value;return true;
    }
    public float[] GetVector(string name)
    {
        if(name=="Orientation")return PivotToMath.Degrees(MotionFrame);
        if(name is "Axis" or "SecondaryAxis")
        {
            AttachmentFrameMath.TryAxis(MotionFrame,name=="Axis",out var v);return [v.X,v.Y,v.Z];
        }
        return Vectors.TryGetValue(name,out var vector)?[..vector]:[0,0,0];
    }
    public bool TrySetVector(string name,float[] vector)
    {
        if(vector.Length!=3||!vector.All(float.IsFinite)||name.StartsWith("World",StringComparison.Ordinal))return false;
        if(name=="Orientation")
        {
            if(!InstancePivotMath.TryFrame([0,0,0],vector.Select(v=>(float)Math.IEEERemainder(v,360)).ToArray(),out var frame)||!CFrameDirection.IsRigid(frame))return false;
            MotionFrame=frame;return true;
        }
        if(name is "Axis" or "SecondaryAxis")
        {
            var requested=new Vector3(vector[0],vector[1],vector[2]);
            var length=requested.Length();
            if(!float.IsFinite(length)||length<.00001f)return false;
            requested/=length;
            if(!AttachmentFrameMath.TryAxis(MotionFrame,false,out var x)||!AttachmentFrameMath.TryAxis(MotionFrame,true,out var y))return false;
            if(name=="Axis")
            {
                y=requested;x-=Vector3.Dot(x,y)*y;
                if(x.LengthSquared()<.000001f){var fallback=Math.Abs(y.X)<.9f?Vector3.UnitX:Vector3.UnitZ;x=fallback-Vector3.Dot(fallback,y)*y;}
            }
            else
            {
                x=requested-Vector3.Dot(requested,y)*y;
                if(x.LengthSquared()<.000001f)return false;
            }
            x=Vector3.Normalize(x);var z=Vector3.Normalize(Vector3.Cross(x,y));x=Vector3.Normalize(Vector3.Cross(y,z));
            if(!CFrameDirection.TryFromMatrix(Vector3.Zero,x,y,z,out var next))return false;
            MotionFrame=next;return true;
        }
        Vectors[name]=[..vector];return true;
    }
}

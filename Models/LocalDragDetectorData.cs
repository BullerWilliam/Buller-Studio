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
}

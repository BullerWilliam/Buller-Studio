namespace BullerStudio.Models;

public sealed class LocalRigDescriptionData
{
    public static readonly string[] Joints=["Root","Waist","Spine","Chest","Neck","HeadBase","LeftClavicle","LeftShoulder","LeftElbow","LeftWrist","RightClavicle","RightShoulder","RightElbow","RightWrist","LeftHip","LeftKnee","LeftAnkle","LeftToeBase","RightHip","RightKnee","RightAnkle","RightToeBase"];
    public static readonly string[] Fingers=["Thumb","Index","Middle","Ring","Pinky"];
    public static readonly string[] DigitJoints=Fingers.SelectMany(finger=>new[]{finger+"1",finger+"2",finger+"3"}).ToArray();
    public static readonly string[] DigitProperties=[..DigitJoints.SelectMany(j=>new[]{j,j+"TposeAdjustment"}),..Fingers.SelectMany(finger=>new[]{finger+"Range",finger+"Size"}),"Side"];
    public static readonly string[] Sides=["None","Left","Right"];
    public string Side {get;set;}="None";
    public static bool IsDigits(SceneNode? node)=>node?.Type=="DigitsRigDescription";
    public static string[] PropertiesFor(SceneNode node)=>IsDigits(node)?DigitProperties:Properties;
    public static string[] JointsFor(SceneNode node)=>IsDigits(node)?DigitJoints:Joints;
    public static readonly string[] R15=["Root","Waist","Neck","LeftShoulder","LeftElbow","LeftWrist","RightShoulder","RightElbow","RightWrist","LeftHip","LeftKnee","LeftAnkle","RightHip","RightKnee","RightAnkle"];
    public static readonly string[] R6=["Root","Neck","LeftShoulder","RightShoulder","LeftHip","RightHip"];
    public static readonly string[] Methods=["GetJointFromName","GetJointNames","GetR15JointNames","GetR6JointNames"];
    public static readonly string[] Properties=[..Joints.SelectMany(j=>new[]{j,j+"RangeMin",j+"RangeMax",j+"Size",j+"TposeAdjustment"}),"OriginOffset"];
    private static readonly Dictionary<string,string> Aliases=new(StringComparer.OrdinalIgnoreCase)
    {
        ["HumanoidRootPart"]="Root",["LowerTorso"]="Root",["UpperTorso"]="Waist",["Head"]="Neck",
        ["LeftUpperArm"]="LeftShoulder",["LeftLowerArm"]="LeftElbow",["LeftHand"]="LeftWrist",
        ["RightUpperArm"]="RightShoulder",["RightLowerArm"]="RightElbow",["RightHand"]="RightWrist",
        ["LeftUpperLeg"]="LeftHip",["LeftLowerLeg"]="LeftKnee",["LeftFoot"]="LeftAnkle",
        ["RightUpperLeg"]="RightHip",["RightLowerLeg"]="RightKnee",["RightFoot"]="RightAnkle"
    };
    public Dictionary<string,string> ReferenceIds { get; set; }=new(StringComparer.Ordinal);
    public Dictionary<string,float[]> Vectors { get; set; }=new(StringComparer.Ordinal);
    public Dictionary<string,float[]> Frames { get; set; }=new(StringComparer.Ordinal);
    public Dictionary<string,float> Sizes { get; set; }=new(StringComparer.Ordinal);
    public static bool IsRig(SceneNode? node)=>node?.Type is "HumanoidRigDescription" or "DigitsRigDescription";
    public static bool ValidJoint(SceneNode? node)=>node?.Type is "Motor6D" or "AnimationConstraint" or "Bone";
    public static bool CanParent(SceneNode source,string? parentType)
    {
        if(!IsRig(source))return false;
        bool common=parentType is "Workspace" or "Folder" or "Configuration" or "Model" or "Actor" or "Humanoid" or "AnimationController" or "ReplicatedStorage" or "ReplicatedFirst" or "ServerStorage" or "ServerScriptService";
        if(IsDigits(source))return source.Children.Count==0&&(common||parentType=="HumanoidRigDescription");
        return common&&source.Children.All(child=>IsDigits(child)&&CanParent(child,"HumanoidRigDescription"));
    }
    public static string? JointName(string name)=>Joints.FirstOrDefault(j=>j.Equals(name,StringComparison.OrdinalIgnoreCase))??Aliases.GetValueOrDefault(name);
    public static bool IsFrame(string name)=>name=="OriginOffset"||name.EndsWith("TposeAdjustment",StringComparison.Ordinal);
    public static bool IsVector(string name)=>name.EndsWith("RangeMin",StringComparison.Ordinal)||name.EndsWith("RangeMax",StringComparison.Ordinal)||name.EndsWith("Range",StringComparison.Ordinal);
    public string Ref(string name)=>ReferenceIds.GetValueOrDefault(name,string.Empty);
    public float[] Frame(string name)=>Frames.TryGetValue(name,out var frame)?[..frame]:SceneNode.IdentityCFrame();
    public float[] Vector(string name)=>Vectors.TryGetValue(name,out var vector)?[..vector]:[0,0,0];
    public float Size(string name)=>Sizes.GetValueOrDefault(name,0);
    public bool TrySetSize(string name,double value)
    {
        if(!double.IsFinite(value)||value<0||value>float.MaxValue)return false;
        Sizes[name]=(float)value;return true;
    }
}

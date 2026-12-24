using System.Numerics;
using BullerStudio.Models;
using BullerStudio.Services;

CheckJoint(false,"Weld");
CheckJoint(true,"Weld");
CheckJoint(false,"Motor6D");
CheckJoint(true,"Motor6D");
Console.WriteLine("MIXED_ANGLE_WELD_PHYSICS_OK");
CheckRigidAssembly(true);
CheckRigidAssembly(false);
Console.WriteLine("MIXED_ANGLE_WELD_CONSTRAINT_OK");
var type=typeof(PhysicsSimulationService).Assembly.GetType("BullerStudio.Services.RotationMath")!;
var method=type.GetMethod("ToDegrees")!;
List<float[]> cases=
[
    [12,23,-31],[-42,123,75],[18,-70,141],[89.999f,45,70],[-89.999f,-130,23],
    [90,40,65],[-90,40,65],[90,-30,-70],[-90,-30,-70],[0,0,180],[0,90,90],
    [120,30,-40],[-120,30,40],[0,180,180]
];
var random=new Random(4091);
for(int i=0;i<512;i++)cases.Add([(float)(random.NextDouble()*360-180),(float)(random.NextDouble()*360-180),(float)(random.NextDouble()*360-180)]);
foreach(var rotation in cases)
{
    var matrix=Rot(rotation);
    var actual=(float[])method.Invoke(null,[matrix])!;
    MatrixNear(Rot(actual),matrix,"roundtrip "+string.Join(",",rotation),.0001f);
}
for(int i=0;i<cases.Count-1;i++)
{
    var matrix=Rot(cases[i])*Rot(cases[i+1]);
    var actual=(float[])method.Invoke(null,[matrix])!;
    MatrixNear(Rot(actual),matrix,"composed roundtrip "+i,.0001f);
}
Console.WriteLine($"MIXED_ANGLE_ROTATION_ROUNDTRIP_OK {cases.Count*2-1}");

static Matrix4x4 Rot(float[] degrees)
{
    var f=MathF.PI/180;
    return Matrix4x4.CreateRotationZ(degrees[2]*f)*Matrix4x4.CreateRotationX(degrees[0]*f)*Matrix4x4.CreateRotationY(degrees[1]*f);
}
static Vector3 Vec(float[] vector)=>new(vector[0],vector[1],vector[2]);
static void Near(Vector3 actual,Vector3 expected,string label,float tolerance=.001f)
{
    if(Vector3.Distance(actual,expected)>tolerance)throw new Exception($"{label} actual {actual}, expected {expected}");
}
static void MatrixNear(Matrix4x4 actual,Matrix4x4 expected,string label,float tolerance=.0002f)
{
    Near(Vector3.TransformNormal(Vector3.UnitX,actual),Vector3.TransformNormal(Vector3.UnitX,expected),label+" X",tolerance);
    Near(Vector3.TransformNormal(Vector3.UnitY,actual),Vector3.TransformNormal(Vector3.UnitY,expected),label+" Y",tolerance);
    Near(Vector3.TransformNormal(Vector3.UnitZ,actual),Vector3.TransformNormal(Vector3.UnitZ,expected),label+" Z",tolerance);
}
static void CheckJoint(bool reverse,string type)
{
    var project=new GameProject();project.Workspace.Gravity=0;
    var a=new SceneNode{Type="Part",Name="Part0",Anchored=!reverse,CanCollide=false,Position=[12,6,9],Rotation=[14,27,-33]};
    var b=new SceneNode{Type="Part",Name="Part1",Anchored=reverse,CanCollide=false,Position=[-7,5,11],Rotation=[-22,49,61]};
    var joint=new SceneNode{Type=type,Part0=a.Id,Part1=b.Id,Part0OffsetPosition=[1,2,-1],Part0OffsetRotation=[6,17,-23],Part1OffsetPosition=[-.5f,1,.25f],Part1OffsetRotation=[-19,9,13]};
    if(type=="Motor6D"){joint.MotorTransformPosition=[.25f,-.5f,.75f];joint.MotorTransformRotation=[23,-14,18];}
    a.Children.Add(joint);project.Workspace.Children.AddRange([a,b]);
    var physics=new PhysicsSimulationService(project,_=>{});
    for(int trial=0;trial<4;trial++)
    {
        if(trial>0)
        {
            var anchor=reverse?b:a;
            anchor.Position=[trial*3,trial*-2,trial+5];
            anchor.Rotation=trial switch {1=>[12,23,-31],2=>[65,-38,72],_=>[-45,88,-127]};
        }
        physics.Step(.02f);
        var ar=Rot(a.Rotation);var br=Rot(b.Rotation);
        var offset0=Rot(joint.Part0OffsetRotation);var offset1=Rot(joint.Part1OffsetRotation);
        var position0=Vec(a.Position)+Vector3.Transform(Vec(joint.Part0OffsetPosition),ar)
            +Vector3.Transform(Vec(joint.MotorTransformPosition),offset0*ar);
        var position1=Vec(b.Position)+Vector3.Transform(Vec(joint.Part1OffsetPosition),br);
        var frame0=Rot(joint.MotorTransformRotation)*offset0*ar;
        var frame1=offset1*br;
        Near(position1,position0,$"{type} reverse={reverse} trial={trial} joint position");
        MatrixNear(frame1,frame0,$"{type} reverse={reverse} trial={trial} joint orientation");
    }
}
static void CheckRigidAssembly(bool anchored)
{
    var project=new GameProject();project.Workspace.Gravity=0;
    var a=new SceneNode{Type="Part",Anchored=anchored,CanCollide=false,Position=[1,2,3],Rotation=[12,23,-31]};
    var b=new SceneNode{Type="Part",CanCollide=false,Position=[3,6,9],Rotation=[-15,44,65]};
    var c=new SceneNode{Type="Part",CanCollide=false,Position=[8,2,7],Rotation=[52,-34,-53]};
    project.Workspace.Children.AddRange([a,b,c,new SceneNode{Type="WeldConstraint",Part0=a.Id,Part1=b.Id},new SceneNode{Type="WeldConstraint",Part0=b.Id,Part1=c.Id}]);
    var physics=new PhysicsSimulationService(project,_=>{});
    physics.Step(.02f);
    var source=anchored?a:b;
    var beforeSrc=Vec(source.Position);var beforeRotation=Rot(source.Rotation);
    var others=new[]{a,b,c}.Where(n=>!ReferenceEquals(n,source)).Select(n=>(node:n,position:Vec(n.Position),rotation:Rot(n.Rotation))).ToArray();
    source.Position=[-12,7,21];source.Rotation=[55,-31,47];
    var delta=Matrix4x4.Transpose(beforeRotation)*Rot(source.Rotation);
    physics.Step(.02f);
    foreach(var item in others)
    {
        Near(Vec(item.node.Position),Vec(source.Position)+Vector3.TransformNormal(item.position-beforeSrc,delta),"rigid assembly position");
        MatrixNear(Rot(item.node.Rotation),item.rotation*delta,"rigid assembly orientation");
    }
    physics.Step(.02f);
    foreach(var item in others)MatrixNear(Rot(item.node.Rotation),item.rotation*delta,"rigid assembly stable orientation");
}

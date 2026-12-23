using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
scene.Workspace.Gravity=0;
var first=new SceneNode { Type="Part",Name="First",Anchored=false,Position=[0,0,0],Size=[2,2,2],CanCollide=false };
var second=new SceneNode { Type="Part",Name="Second",Anchored=false,Position=[4,0,0],Size=[2,2,2],CanCollide=false };
var anchor=new SceneNode { Type="Part",Name="Anchor",Position=[12,0,0],Size=[2,2,2],Anchored=true };
var link=new SceneNode { Type="WeldConstraint",Name="Link",Part0=first.Id,Part1=second.Id,Enabled=true };
first.Children.Add(link);
scene.Workspace.Children.AddRange([first,second,anchor]);
var script=new GameScript { Source="""
    local a,b=workspace.First,workspace.Second
    local function near(x,y) assert(math.abs(x-y)<.001,tostring(x).." vs "..tostring(y)) end
    local m1,m2=a:GetMass(),b:GetMass()
    assert(m1>0 and m2>0,"mass")
    near(m1,m2)
    local members=a:GetConnectedParts(true)
    assert(#members==1 and members[1]==b,"connected parts "..tostring(#members))
    a:ApplyImpulse(Vector3.new((m1+m2)*3,0,0))
    near(a.AssemblyLinearVelocity.X,3)
    near(b.AssemblyLinearVelocity.X,3)
    a:ApplyImpulseAtPosition(Vector3.new(0,(m1+m2)*2,0),Vector3.new(4,0,0))
    near(a.AssemblyLinearVelocity.Y,2)
    near(b.AssemblyLinearVelocity.Y,2)
    assert(a.AssemblyAngularVelocity.Z>0,"angular response")
    near(a.AssemblyAngularVelocity.Z,b.AssemblyAngularVelocity.Z)
    local center=Vector3.new(2,0,0)
    local v=a:GetVelocityAtPosition(center)
    near(v.X,3)
    near(v.Y,2)
    assert(a:GetVelocityAtPosition(Vector3.new(4,0,0)).Y>v.Y,"off center velocity")
    workspace.Anchor:ApplyImpulse(Vector3.new(100,0,0))
    near(workspace.Anchor.AssemblyLinearVelocity.Magnitude,0)
    a:BreakJoints()
    assert(#a:GetConnectedParts(true)==0,"broken joint still connected")
    a:ApplyImpulse(Vector3.new(m1,0,0))
    near(a.AssemblyLinearVelocity.X,4)
    near(b.AssemblyLinearVelocity.X,3)
    print("ASSEMBLY_IMPULSE_OK")
    """};
scene.Scripts.Add(script);
var logs=new List<string>();
new LuaXRuntime(scene,output:logs.Add).Run(script.Id);
if (!logs.SequenceEqual(["ASSEMBLY_IMPULSE_OK",$"{script.Name} finished."])) throw new Exception(string.Join(" | ",logs));
if (first.Children.Any(node=>node.Id==link.Id) || Math.Abs(first.Velocity[0]-4)>.001 || Math.Abs(second.Velocity[0]-3)>.001) throw new Exception("Assembly split or velocity failed.");
Console.WriteLine("Assembly impulse, off-center angular response and joint break passed.");

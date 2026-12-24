using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();scene.Workspace.Gravity=50;
var lua=new GameScript{Source="""
local function p(n,x,y,anchored)
    local a=Instance.new("Part",workspace);a.Name=n;a.Size=Vector3.new(2,2,2);a.Position=Vector3.new(x,y,0);a.Anchored=anchored;return a
end
local a=p("JointAnchor",0,5,true);local b=p("JointMiddle",4,5,false);local c=p("JointEnd",8,5,false);local floor=p("Floor",30,0,true);floor.Size=Vector3.new(8,2,8);local loose=p("Loose",30,2,false)
assert(type(a.GetJoints)=="function" and type(a.IsGrounded)=="function","joint query APIs missing")
assert(a:IsGrounded() and not b:IsGrounded() and not loose:IsGrounded())
local function set(list,...) local expected={...};assert(#list==#expected,"joint count "..#list.." expected "..#expected);for _,v in ipairs(expected) do local found=false;for _,j in ipairs(list) do if j==v then found=true end end;assert(found,"missing joint "..v.Name) end end
local w=Instance.new("WeldConstraint",a);w.Name="WeldA";w.Part0=a;w.Part1=b
local w2=Instance.new("WeldConstraint",b);w2.Name="WeldB";w2.Part0=b;w2.Part1=c
set(a:GetJoints(),w);set(b:GetJoints(),w,w2);set(c:GetJoints(),w2)
assert(b:IsGrounded() and c:IsGrounded())
local ret=b:GetJoints();ret[1]=nil;set(b:GetJoints(),w,w2)
w2.Enabled=false;set(b:GetJoints(),w);set(c:GetJoints());assert(not c:IsGrounded());w2.Enabled=true
w.Enabled=false;assert(not b:IsGrounded() and not c:IsGrounded());w.Enabled=true
local aa=Instance.new("Attachment",a);local bb=Instance.new("Attachment",b);local cc=Instance.new("Attachment",c)
for _,kind in ipairs({"Weld","Motor","Motor6D"}) do
    local j=Instance.new(kind,a);j.Part0=a;j.Part1=c
    set(a:GetJoints(),w,j);set(c:GetJoints(),w2,j);j:Destroy()
end
for _,kind in ipairs({"LineForce","TorsionSpringConstraint","RopeConstraint","RodConstraint","BallSocketConstraint","HingeConstraint","PrismaticConstraint","CylindricalConstraint","PlaneConstraint","UniversalConstraint","RigidConstraint","AlignOrientation"}) do
    local j=Instance.new(kind,a);j.Attachment0=aa;j.Attachment1=cc
    if kind=="AlignOrientation" then j.Mode="TwoAttachment" end
    set(a:GetJoints(),w,j);set(c:GetJoints(),w2,j);j.Enabled=false;set(a:GetJoints(),w);j:Destroy()
end
local spring=Instance.new("SpringConstraint",a);spring.Name="ConnectingSpring";spring.Attachment0=aa;spring.Attachment1=cc
set(a:GetJoints(),w,spring);set(c:GetJoints(),w2,spring);set(b:GetJoints(),w,w2)
spring.Enabled=false;set(a:GetJoints(),w);spring.Enabled=true
spring.Attachment1=bb;set(b:GetJoints(),w,w2,spring);spring.Attachment1=cc
cc.Parent=nil;set(a:GetJoints(),w);cc.Parent=c;set(a:GetJoints(),w,spring)
local align=Instance.new("AlignPosition",a);align.Attachment0=aa;align.Attachment1=bb;align.Mode="TwoAttachment";set(a:GetJoints(),w,spring,align)
align.Mode="OneAttachment";set(a:GetJoints(),w,spring);align:Destroy()
local nc=Instance.new("NoCollisionConstraint",a);nc.Part0=a;nc.Part1=b;set(a:GetJoints(),w,spring);nc:Destroy()
local force=Instance.new("VectorForce",a);force.Attachment0=aa;set(a:GetJoints(),w,spring);force:Destroy()
local outside=Instance.new("Part",game:GetService("ServerStorage"));local ext=Instance.new("Attachment",outside)
spring.Attachment1=ext;set(a:GetJoints(),w);set(outside:GetJoints());spring.Attachment1=cc
spring.Parent=nil;set(a:GetJoints(),w);spring.Parent=a;set(a:GetJoints(),w,spring)
local fake=Instance.new("Folder",a);fake.Name="GetJoints";set(a:GetJoints(),w,spring)
assert(not pcall(function() a:GetJoints(b) end));assert(not pcall(function() a:IsGrounded(b) end))
a.Anchored=false;assert(not a:IsGrounded() and not b:IsGrounded() and not c:IsGrounded());a.Anchored=true;assert(c:IsGrounded())
spring:Destroy();set(a:GetJoints(),w);set(c:GetJoints(),w2)
local clone=a:Clone();set(clone:GetJoints());assert(not clone:IsGrounded());clone:Destroy();assert(not pcall(function() clone:GetJoints() end))
print("LOCAL_PART_JOINTS_OK")
"""};
scene.Scripts.Add(lua);var logs=new List<string>();new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.Contains("LOCAL_PART_JOINTS_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;GameProjectStore.EnsureProject(restored);
var reload=new GameScript{Source="""
local a,b,c=workspace.JointAnchor,workspace.JointMiddle,workspace.JointEnd
assert(a:IsGrounded() and b:IsGrounded() and c:IsGrounded() and not workspace.Loose:IsGrounded())
assert(#a:GetJoints()==1 and a:GetJoints()[1]==a.WeldA and #b:GetJoints()==2 and #c:GetJoints()==1)
print("LOCAL_PART_JOINTS_RELOAD_OK")
"""};
restored.Scripts.Clear();restored.Scripts.Add(reload);logs.Clear();var runtime=new LuaXRuntime(restored,output:logs.Add);runtime.Run(reload.Id);
if(!logs.Contains("LOCAL_PART_JOINTS_RELOAD_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
var physics=new PhysicsSimulationService(restored,_=>{});var aNode=restored.Workspace.Children.Single(n=>n.Name=="JointAnchor");var bNode=restored.Workspace.Children.Single(n=>n.Name=="JointMiddle");var cNode=restored.Workspace.Children.Single(n=>n.Name=="JointEnd");
for(int i=0;i<20;i++)physics.Step(.02f);if(Math.Abs(bNode.Position[1]-5)>.01||Math.Abs(cNode.Position[1]-5)>.01)throw new Exception("Grounded assembly did not actually stay fixed.");
aNode.Children.Single(n=>n.Name=="WeldA").Enabled=false;for(int i=0;i<20;i++)physics.Step(.02f);if(bNode.Position[1]>=3||cNode.Position[1]>=3)throw new Exception("Released assembly did not actually fall.");
Console.WriteLine("LOCAL_PART_JOINTS_OK");Console.WriteLine("LOCAL_PART_JOINTS_RELOAD_OK");Console.WriteLine("LOCAL_PART_JOINTS_PHYSICS_OK");

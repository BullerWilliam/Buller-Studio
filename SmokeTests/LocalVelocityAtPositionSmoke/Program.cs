using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;

var project=new GameProject();project.Workspace.Gravity=0;
var script=new GameScript{Source="""
local function near(v,w) assert(typeof(v)=="Vector3" and (v-w).Magnitude<.0002,"velocity "..tostring(v).." expected "..tostring(w)) end
local a=Instance.new("Part",workspace);a.Name="VelocityProbe";a.Anchored=false;a.CanCollide=false
a.Position=Vector3.new(10,20,30)
a.AssemblyLinearVelocity=Vector3.new(2,3,4)
a.AssemblyAngularVelocity=Vector3.new(0,0,2)
near(a:GetVelocityAtPosition(Vector3.new(11,20,30)),Vector3.new(2,5,4))
near(a:GetVelocityAtPosition(a.Position),Vector3.new(2,3,4))
a.Velocity=Vector3.new(-4,6,2)
near(a:GetVelocityAtPosition(a.Position),Vector3.new(-4,6,2))
a.Position=Vector3.new(-1,4,8);a.AssemblyAngularVelocity=Vector3.new(1,2,3)
near(a:GetVelocityAtPosition(Vector3.new(2,6,7)),Vector3.new(-12,16,-2))
a.AssemblyAngularVelocity=Vector3.zero
near(a:GetVelocityAtPosition(Vector3.new(-100,30,-40)),Vector3.new(-4,6,2))
for _,bad in ipairs({{},Vector2.new(1,2),CFrame.new(),123,Vector3.new(math.huge,0,0),Vector3.new(0/0,0,0)}) do
    assert(not pcall(function() a:GetVelocityAtPosition(bad) end),"accepted invalid point")
end
assert(not pcall(function() a:GetVelocityAtPosition() end))
assert(not pcall(function() a:GetVelocityAtPosition(Vector3.zero,Vector3.zero) end))
local b=Instance.new("Part",workspace);b.Name="VelocityLink";b.Anchored=false;b.CanCollide=false
a.Size=Vector3.new(2,2,2);b.Size=a.Size
a.CustomPhysicalProperties=PhysicalProperties.new(1,0,0);b.CustomPhysicalProperties=PhysicalProperties.new(3,0,0)
a.Position=Vector3.new(0,5,0);b.Position=Vector3.new(8,5,0)
local weld=Instance.new("WeldConstraint",a);weld.Name="VelocityWeld";weld.Part0=a;weld.Part1=b
a.AssemblyLinearVelocity=Vector3.zero;b.AssemblyLinearVelocity=Vector3.zero
a.AssemblyAngularVelocity=Vector3.zero;b.AssemblyAngularVelocity=Vector3.zero
near(a:GetVelocityAtPosition(Vector3.new(6,5,0)),Vector3.zero)
a:ApplyImpulse(Vector3.new(64,0,0));a:ApplyAngularImpulse(Vector3.new(0,0,32))
local omega=a.AssemblyAngularVelocity.Z;assert(omega>0)
near(a:GetVelocityAtPosition(Vector3.new(6,5,0)),Vector3.new(2,0,0))
near(a:GetVelocityAtPosition(Vector3.new(8,5,0)),Vector3.new(2,2*omega,0))
near(b:GetVelocityAtPosition(Vector3.new(8,5,0)),Vector3.new(2,2*omega,0))
b.Position=Vector3.new(12,5,0)
near(a:GetVelocityAtPosition(Vector3.new(9,5,0)),Vector3.new(2,0,0))
weld.Enabled=false
near(a:GetVelocityAtPosition(Vector3.new(0,5,0)),Vector3.new(2,0,0))
local clone=a:Clone();local point=clone.Position;clone.AssemblyAngularVelocity=Vector3.zero
near(clone:GetVelocityAtPosition(point),clone.AssemblyLinearVelocity);clone:Destroy()
assert(not pcall(function() clone:GetVelocityAtPosition(point) end))
print("LOCAL_VELOCITY_AT_POSITION_OK")
"""};project.Scripts.Add(script);var logs=new List<string>();
new LuaXRuntime(project,output:logs.Add).Run(script.Id);
if(!logs.Contains("LOCAL_VELOCITY_AT_POSITION_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_VELOCITY_AT_POSITION_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(project,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;GameProjectStore.EnsureProject(restored);restored.Scripts.Clear();
var reload=new GameScript{Source="""
local a=workspace.VelocityProbe
a.AssemblyLinearVelocity=Vector3.new(4,-2,1);a.AssemblyAngularVelocity=Vector3.new(0,2,0)
assert((a:GetVelocityAtPosition(a.Position+Vector3.new(0,0,2))-Vector3.new(8,-2,1)).Magnitude<.0002)
print("LOCAL_VELOCITY_AT_POSITION_RELOAD_OK")
"""};restored.Scripts.Add(reload);logs.Clear();new LuaXRuntime(restored,output:logs.Add).Run(reload.Id);
if(!logs.Contains("LOCAL_VELOCITY_AT_POSITION_RELOAD_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_VELOCITY_AT_POSITION_RELOAD_OK");

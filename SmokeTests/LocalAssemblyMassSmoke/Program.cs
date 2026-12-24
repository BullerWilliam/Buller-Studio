using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var bridge=new GameProject();
var bridgeFirst=new SceneNode{Type="Part",Name="BridgeFirst",Size=[2,2,2],Anchored=false};
var bridgeLast=new SceneNode{Type="Part",Name="BridgeLast",Position=[20,0,0],Size=[2,2,2],Anchored=false};
var invalidMiddle=new SceneNode{Type="Part",Name="OutsideWorld"};bridge.ServerStorage.Children.Add(invalidMiddle);
bridgeFirst.Children.Add(new SceneNode{Type="WeldConstraint",Part0=bridgeFirst.Id,Part1=invalidMiddle.Id});
bridgeLast.Children.Add(new SceneNode{Type="WeldConstraint",Part0=invalidMiddle.Id,Part1=bridgeLast.Id});
bridge.Workspace.Children.AddRange([bridgeFirst,bridgeLast]);
PhysicsSimulationService.ApplyImpulse(bridge,bridgeFirst,new System.Numerics.Vector3(8,0,0));
if(bridgeLast.Velocity[0]!=0||bridgeFirst.Velocity[0]==0)throw new Exception("Invalid outside-Workspace joint bridge leaked impulse between separate assemblies.");
Console.WriteLine("LOCAL_ASSEMBLY_MASS_INVALID_BRIDGE_OK");
var scene=new GameProject();scene.Workspace.Gravity=0;var lua=new GameScript{Source="""
local function p(n,x,size,density,parent)
    local a=Instance.new("Part",parent or workspace);a.Name=n;a.Size=Vector3.new(size,size,size);a.Position=Vector3.new(x,5,0);a.Anchored=false;a.CanCollide=false;a.CustomPhysicalProperties=PhysicalProperties.new(density,0,0);return a
end
local function near(a,b) assert(math.abs(a-b)<.0002,"unexpected mass "..tostring(a).." vs "..tostring(b)) end
local function vnear(a,b) assert((a-b).Magnitude<.0002,"unexpected center "..tostring(a).." vs "..tostring(b)) end
local a=p("AssemblyA",0,2,1);local b=p("AssemblyB",8,2,3)
assert(type(a.AssemblyMass)=="number" and typeof(a.AssemblyCenterOfMass)=="Vector3","assembly mass APIs missing")
near(a.AssemblyMass,8);vnear(a.AssemblyCenterOfMass,Vector3.new(0,5,0));near(b.AssemblyMass,24)
local weld=Instance.new("WeldConstraint",a);weld.Name="MassWeld";weld.Part0=a;weld.Part1=b
near(a.AssemblyMass,32);near(b.AssemblyMass,32);vnear(a.AssemblyCenterOfMass,Vector3.new(6,5,0));vnear(b:GetProperty("AssemblyCenterOfMass"),a.AssemblyCenterOfMass)
assert(a.AssemblyRootPart==b and a:GetRootPart()==b)
assert(not pcall(function() a.AssemblyMass=123 end));assert(not pcall(function() a:SetProperty("AssemblyCenterOfMass",Vector3.zero) end));near(a.AssemblyMass,32)
a:ApplyImpulse(Vector3.new(64,0,0));vnear(a.AssemblyLinearVelocity,Vector3.new(2,0,0));vnear(b.AssemblyLinearVelocity,Vector3.new(2,0,0))
a:ApplyImpulseAtPosition(Vector3.new(0,32,0),a.AssemblyCenterOfMass);vnear(a.AssemblyAngularVelocity,Vector3.zero)
b.Size=Vector3.new(4,2,2);near(a.AssemblyMass,56);vnear(a.AssemblyCenterOfMass,Vector3.new(48/7,5,0))
b.Position=Vector3.new(14,5,0);vnear(a.AssemblyCenterOfMass,Vector3.new(12,5,0))
b.Massless=true;near(a.AssemblyMass,8.1);vnear(a.AssemblyCenterOfMass,Vector3.new(1.4/8.1,5,0));b.Massless=false
b.Anchored=true;assert(a.AssemblyMass==math.huge and b.AssemblyMass==math.huge);vnear(a.AssemblyCenterOfMass,b.Position);assert(a:GetRootPart()==b)
b.Anchored=false;weld.Enabled=false;near(a.AssemblyMass,8);near(b.AssemblyMass,48);vnear(a.AssemblyCenterOfMass,a.Position);weld.Enabled=true
local outside=p("OutsideBridge",40,2,1,game:GetService("ServerStorage"));local foreign=p("ForeignMass",50,2,1)
local first=Instance.new("WeldConstraint",a);first.Part0=a;first.Part1=outside
local second=Instance.new("WeldConstraint",foreign);second.Part0=outside;second.Part1=foreign
near(a.AssemblyMass,56);near(foreign.AssemblyMass,8);assert(#foreign:GetConnectedParts(true)==0)
local before=foreign.AssemblyLinearVelocity;a:ApplyImpulse(Vector3.new(56,0,0));assert(foreign.AssemblyLinearVelocity==before)
first:Destroy();second:Destroy();outside:Destroy();foreign:Destroy()
local named=Instance.new("Folder",a);named.Name="AssemblyMass";near(a.AssemblyMass,56)
local clone=a:Clone();assert(clone:GetRootPart()==nil and clone.AssemblyRootPart==nil);near(clone.AssemblyMass,8);vnear(clone.AssemblyCenterOfMass,clone.Position);clone:Destroy()
assert(not pcall(function() clone:GetRootPart() end))
print("LOCAL_ASSEMBLY_MASS_OK")
"""};scene.Scripts.Add(lua);var logs=new List<string>();new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.Contains("LOCAL_ASSEMBLY_MASS_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;GameProjectStore.EnsureProject(restored);restored.Scripts.Clear();
var reload=new GameScript{Source="""
local a,b=workspace.AssemblyA,workspace.AssemblyB;assert(math.abs(a.AssemblyMass-56)<.0002 and a.AssemblyRootPart==b and a:GetRootPart()==b)
assert((a.AssemblyCenterOfMass-Vector3.new(12,5,0)).Magnitude<.0002);a.MassWeld:Destroy();assert(a.AssemblyMass==8 and a.AssemblyRootPart==a)
print("LOCAL_ASSEMBLY_MASS_RELOAD_OK")
"""};restored.Scripts.Add(reload);logs.Clear();new LuaXRuntime(restored,output:logs.Add).Run(reload.Id);if(!logs.Contains("LOCAL_ASSEMBLY_MASS_RELOAD_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_ASSEMBLY_MASS_OK");Console.WriteLine("LOCAL_ASSEMBLY_MASS_RELOAD_OK");

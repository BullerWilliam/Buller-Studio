using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;

var project=new GameProject();project.Workspace.Gravity=0;var test=new GameScript{Source="""
local function near(a,b) assert(type(a)=="number" and math.abs(a-b)<.0002,tostring(a).." vs "..tostring(b)) end
local p=Instance.new("Part",workspace);p.Name="LiveMass";p.Anchored=false;p.CanCollide=false
p.Size=Vector3.new(2,2,2);p.CustomPhysicalProperties=PhysicalProperties.new(2,.4,.5)
near(p:GetMass(),16)
near(p.Mass,16);near(p:GetProperty("Mass"),16);near(p:getMass(),16)
assert(p.CurrentPhysicalProperties==PhysicalProperties.new(2,.4,.5))
local massChanged,propsChanged=0,0
p:GetPropertyChangedSignal("Mass"):Connect(function() massChanged=massChanged+1;assert(p.Mass==p:GetMass()) end)
p:GetPropertyChangedSignal("CurrentPhysicalProperties"):Connect(function() propsChanged=propsChanged+1;assert(p.CurrentPhysicalProperties==p:GetProperty("CurrentPhysicalProperties")) end)
p.Size=Vector3.new(4,2,2)
near(p.Mass,32);near(p:getMass(),32);assert(massChanged==1 and propsChanged==0)
p.CustomPhysicalProperties=PhysicalProperties.new(3,.2,.1)
near(p:GetMass(),48);near(p.Mass,48);assert(massChanged==2 and propsChanged==1)
p.Material=Enum.Material.Metal
assert(p.CurrentPhysicalProperties==PhysicalProperties.new(3,.2,.1));assert(massChanged==2 and propsChanged==1)
p.CustomPhysicalProperties=nil
assert(p.CurrentPhysicalProperties==PhysicalProperties.new(Enum.Material.Metal))
near(p.Mass,16*7.85);assert(massChanged==3 and propsChanged==2)
p.Material=Enum.Material.Wood
assert(p:GetProperty("CurrentPhysicalProperties")==PhysicalProperties.new(Enum.Material.Wood))
near(p.Mass,16*.35);assert(massChanged==4 and propsChanged==3)
p:SetProperty("CustomPhysicalProperties",PhysicalProperties.new(2,.2,.4))
near(p.Mass,32);assert(massChanged==5 and propsChanged==4)
p.Massless=true;near(p.Mass,.1);assert(massChanged==6 and propsChanged==4)
p.Massless=false;near(p:getMass(),32);assert(massChanged==7 and propsChanged==4)
assert(not pcall(function() p.Mass=17 end));assert(not pcall(function() p.CurrentPhysicalProperties=PhysicalProperties.new(9,0,0) end))
assert(not pcall(function() p:SetProperty("Mass",17) end));assert(not pcall(function() p:SetProperty("CurrentPhysicalProperties",PhysicalProperties.new(9,0,0)) end))
assert(not pcall(function() p:GetMass(1) end));assert(not pcall(function() p:getMass({}) end))
near(p.Mass,32);assert(massChanged==7 and propsChanged==4)
local folder=Instance.new("Folder",p);folder.Name="Mass";near(p.Mass,32);assert(folder.Mass==nil and folder.CurrentPhysicalProperties==nil)
local folder2=Instance.new("Folder",p);folder2.Name="CurrentPhysicalProperties";assert(p.CurrentPhysicalProperties==PhysicalProperties.new(2,.2,.4))
local clone=p:Clone();near(clone.Mass,32);clone.Size=Vector3.new(1,1,1);near(clone:GetMass(),2);near(p.Mass,32);clone:Destroy()
assert(not pcall(function() clone:GetMass() end))
p:ApplyImpulse(Vector3.new(p.Mass*3,0,0));near(p.AssemblyLinearVelocity.X,3)
print("LOCAL_LIVE_PART_MASS_OK")
"""};project.Scripts.Add(test);var logs=new List<string>();new LuaXRuntime(project,output:logs.Add).Run(test.Id);
if(!logs.Contains("LOCAL_LIVE_PART_MASS_OK"))throw new Exception(string.Join(Environment.NewLine,logs));Console.WriteLine("LOCAL_LIVE_PART_MASS_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(project,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;GameProjectStore.EnsureProject(restored);restored.Scripts.Clear();
var reload=new GameScript{Source="""
local p=workspace.LiveMass
assert(p.Mass==32 and p:getMass()==32 and p.CurrentPhysicalProperties==PhysicalProperties.new(2,.2,.4))
p.CustomPhysicalProperties=nil
assert(p.CurrentPhysicalProperties==PhysicalProperties.new(Enum.Material.Wood))
assert(math.abs(p.Mass-5.6)<.0002)
print("LOCAL_LIVE_PART_MASS_RELOAD_OK")
"""};restored.Scripts.Add(reload);logs.Clear();new LuaXRuntime(restored,output:logs.Add).Run(reload.Id);
if(!logs.Contains("LOCAL_LIVE_PART_MASS_RELOAD_OK"))throw new Exception(string.Join(Environment.NewLine,logs));Console.WriteLine("LOCAL_LIVE_PART_MASS_RELOAD_OK");

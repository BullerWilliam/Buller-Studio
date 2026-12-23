using BullerStudio.Models;
using BullerStudio.Services;
var scene=new GameProject();
var lua=new GameScript { Source="""
local function vec(v,x,y,z) assert(math.abs(v.X-x)<.001 and math.abs(v.Y-y)<.001 and math.abs(v.Z-z)<.001) end
local m=Instance.new("Model",workspace)
local p=Instance.new("Part",m)
p:SetProperty("Position",Vector3.new(10,20,30))
m.WorldPivot=CFrame.new(2,4,6)*CFrame.Angles(0,math.pi/2,0)
vec(m:GetPivot().Position,2,4,6)
vec(m.WorldPivot.Position,2,4,6)
vec(m:GetProperty("WorldPivot").LookVector,-1,0,0)
vec(p.Position,10,20,30)
m.WorldPivot=Vector3.new(8,9,10)
vec(m.WorldPivot.Position,2,4,6)
m:SetProperty("WorldPivot",CFrame.new(1,2,3))
vec(m.WorldPivot.Position,1,2,3)
vec(p.Position,10,20,30)
m:SetProperty("PrimaryPart",p)
m.WorldPivot=CFrame.new(100,100,100)
vec(m:GetPivot().Position,10,20,30)
print("WORLD_PIVOT_OK")
"""}; scene.Scripts.Add(lua);
var logs=new List<string>();
new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.Contains("WORLD_PIVOT_OK"))throw new Exception(string.Join(Environment.NewLine,logs));

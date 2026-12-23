using BullerStudio.Models;
using BullerStudio.Services;
var scene=new GameProject();
var lua=new GameScript { Source="""
local function vec(v,x,y,z) assert(math.abs(v.X-x)<.001 and math.abs(v.Y-y)<.001 and math.abs(v.Z-z)<.001) end
local m=Instance.new("Model",workspace)
local p=Instance.new("Part",m)
p:SetProperty("Position",Vector3.new(10,20,30))
m:SetProperty("PrimaryPart",p)
local n=Instance.new("Model",m)
local q=Instance.new("Part",n)
q:SetProperty("Position",Vector3.new(12,20,30))
local a=Instance.new("Attachment",q)
a:SetProperty("Position",Vector3.new(1,2,3))
m:PivotTo(CFrame.new(2,4,6)*CFrame.Angles(0,math.pi/2,0))
vec(m:GetPivot().Position,2,4,6)
vec(p:GetPivot().Position,2,4,6)
vec(q:GetPivot().Position,2,4,4)
vec(q:GetPivot().LookVector,-1,0,0)
vec(a:GetProperty("Position"),1,2,3)
q:PivotTo(CFrame.new(1,1,1))
vec(q:GetPivot().Position,1,1,1)
m:PivotTo(Vector3.new(5,6,7))
vec(p:GetPivot().Position,2,4,6)
print("PIVOT_TO_OK")
"""};
scene.Scripts.Add(lua);
var logs=new List<string>();
new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.Contains("PIVOT_TO_OK"))throw new Exception(string.Join(Environment.NewLine,logs));

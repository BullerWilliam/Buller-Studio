using BullerStudio.Models;
using BullerStudio.Services;
var scene=new GameProject();
var lua=new GameScript { Source="""
local function vec(v,x,y,z) assert(math.abs(v.X-x)<.001 and math.abs(v.Y-y)<.001 and math.abs(v.Z-z)<.001) end
local a=CFrame.new(2,4,6)*CFrame.Angles(0,math.pi/2,0)
assert(typeof(a)=="CFrame")
vec(a.Position,2,4,6)
vec(a.LookVector,-1,0,0)
local b=CFrame.new(2,0,0)
vec((a*b).Position,2,4,4)
vec((b*a).Position,4,4,6)
local p=a*Vector3.new(2,0,0)
assert(typeof(p)=="Vector3")
vec(p,2,4,4)
vec(a.Position,2,4,6)
vec(b.Position,2,0,0)
assert(a*{X=2,Y=0,Z=0}==nil)
assert(a*2==nil)
print("CFRAME_MULTIPLY_OK")
"""}; scene.Scripts.Add(lua);
var logs=new List<string>();
new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.Contains("CFRAME_MULTIPLY_OK"))throw new Exception(string.Join(Environment.NewLine,logs));

using BullerStudio.Models;
using BullerStudio.Services;
var scene=new GameProject();
var lua=new GameScript { Source="""
local x=UDim.new(.25,40)
local y=UDim.new(.5,-20)
local z=x+y
assert(typeof(z)=="UDim" and z.Scale==.75 and z.Offset==20)
z=x-y
assert(z.Scale==-.25 and z.Offset==60)
assert(x.Scale==.25 and x.Offset==40)
local a=UDim2.new(x,y)
assert(typeof(a)=="UDim2" and a.Width==a.X and a.Height==a.Y and a.X.Offset==40 and a.Y.Offset==-20)
local b=UDim2.new(.5,-10,.25,40)
local sum=a+b
assert(sum.X.Scale==.75 and sum.X.Offset==30 and sum.Y.Scale==.75 and sum.Y.Offset==20)
local diff=a-b
assert(diff.X.Scale==-.25 and diff.X.Offset==50 and diff.Y.Scale==.25 and diff.Y.Offset==-60)
local half=a:Lerp(b,.5)
assert(half.X.Scale==.375 and half.X.Offset==15 and half.Y.Scale==.375 and half.Y.Offset==10)
assert(a:lerp(b,0).X.Offset==40 and a:Lerp(b,1).Y.Offset==40)
assert(a:Lerp(b,2)==nil)
assert(a+{X=x,Y=y}==nil and UDim2.new(x,2)==nil)
local gui=Instance.new("ScreenGui",game.Gui)
local frame=Instance.new("Frame",gui)
frame:SetProperty("Position",sum)
assert(frame.Position.X.Offset==30 and frame.Position.Y.Scale==.75)
print("UDIM_ARITHMETIC_OK")
"""}; scene.Scripts.Add(lua);
var logs=new List<string>();
new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.Contains("UDIM_ARITHMETIC_OK"))throw new Exception(string.Join(Environment.NewLine,logs));

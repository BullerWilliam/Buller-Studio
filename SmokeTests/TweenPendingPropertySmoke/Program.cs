using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source="""
local ts=game:GetService('TweenService')
local info=TweenInfo.new(.5,Enum.EasingStyle.Linear)
local gui=Instance.new('ScreenGui',game.Gui)
local image=Instance.new('ImageLabel',gui); image.Name='PendingImage'
local pad=Instance.new('UIPadding',image)
image.SliceCenter=Rect.new(0,0,20,40)
pad.PaddingTop=UDim.new(.25,10)
image.Position=UDim2.new(.2,20,.4,40)
local r=ts:Create(image,info,{SliceCenter=Rect.new(12,24,44,80),Position=UDim2.new(.6,60,.8,80)})
local u=ts:Create(pad,info,{PaddingTop=UDim.new(.75,50)})
local p=Instance.new('Part',workspace); p.Anchored=true; p.Name='PendingPart'
p.Position=Vector3.new(10,20,0); p.Transparency=.2
local t=ts:Create(p,info,{Position=Vector3.new(30,20,0),Transparency=.8})
p.Position=Vector3.new(14,20,0); p.Transparency=.4
r:Play(); u:Play(); t:Play()
task.wait(.125)
local function near(a,b) assert(math.abs(a-b)<.001,tostring(a)..' expected '..tostring(b)) end
near(image.SliceCenter.Max.Y,50); near(image.Position.X.Scale,.3); near(image.Position.Y.Offset,50); near(pad.PaddingTop.Scale,.375); near(pad.PaddingTop.Offset,20)
near(p.Position.X,18); near(p.Transparency,.5)
t:Cancel(); r:Cancel(); u:Cancel()
p.Position=Vector3.new(22,20,0); p.Transparency=.6
local cancelled=0
local replacing=ts:Create(p,info,{Position=Vector3.new(38,20,0),Transparency=1})
local connection=p:GetPropertyChangedSignal('Position'):Connect(function() if replacing.PlaybackState=='Playing' and p.Position.X>22 then replacing:Cancel() end end)
replacing.Completed:Connect(function(status) assert(status=='Cancelled'); cancelled=cancelled+1 end)
replacing:Play()
task.wait(.125)
near(p.Position.X,26)
assert(replacing.PlaybackState=='Cancelled')
task.wait(.125)
near(p.Position.X,26); assert(cancelled==1)
connection:Disconnect()
print('TWEEN_PENDING_PROPERTY_OK')
""" };
scene.Scripts.Add(lua);
var logs=new List<string>(); var runtime=new LuaXRuntime(scene,output:logs.Add);
runtime.Run(lua.Id);
for(var i=0;i<8;i++)runtime.Update(.125f);
if(!logs.SequenceEqual(["TWEEN_PENDING_PROPERTY_OK",$"{lua.Name} finished."]))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("TWEEN_PENDING_PROPERTY_OK");

using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
local f=Instance.new("Frame",game.StarterGui.ScreenGui)
f.Position=UDim2.fromOffset(0,0)
f.Size=UDim2.fromOffset(20,30)
assert(type(f.TweenPosition)=="function","missing legacy GUI tween")
local events={}
local function result(name)
    return function(status,...)
        assert(select("#",...)==0)
        table.insert(events,name..":"..status)
    end
end
local lin=Enum.EasingStyle.Linear
local out=Enum.EasingDirection.Out
assert(f:TweenPosition(UDim2.fromOffset(100,50),out,lin,.4,false,result("position")))
assert(not f:TweenPosition(UDim2.fromOffset(10,10),out,lin,1,false,result("rejected")))
assert(f:TweenSize(UDim2.fromOffset(100,80),out,lin,.4,false,result("size")))
task.wait(.1)
assert(f.Position.X.Offset>0 and f.Position.X.Offset<100)
assert(f.Size.X.Offset>20 and f.Size.X.Offset<100)
assert(not f:TweenSizeAndPosition(UDim2.fromOffset(200,100),UDim2.fromOffset(200,100),out,lin,1,false))
assert(f:TweenSizeAndPosition(UDim2.fromOffset(70,60),UDim2.fromOffset(30,40),out,lin,.2,true,result("both")))
task.wait(.4)
assert(f.Size.X.Offset==70 and f.Size.Y.Offset==60)
assert(f.Position.X.Offset==30 and f.Position.Y.Offset==40)
assert(#events==3 and events[1]=="position:"..Enum.TweenStatus.Canceled and events[2]=="size:"..Enum.TweenStatus.Canceled and events[3]=="both:"..Enum.TweenStatus.Completed)
local service=game:GetService("TweenService")
local modern=service:Create(f,TweenInfo.new(.3,lin,out),{Position=UDim2.fromOffset(90,90)})
modern:Play()
assert(not f:TweenPosition(UDim2.fromOffset(10,10),out,lin,.1,false))
assert(f:TweenPosition(UDim2.fromOffset(20,20),out,lin,.1,true,result("modernOverride")))
assert(modern.PlaybackState==Enum.PlaybackState.Cancelled)
task.wait(.2)
assert(f.Position.X.Offset==20 and events[4]=="modernOverride:"..Enum.TweenStatus.Completed)
assert(not pcall(function() f:TweenSize(Vector2.new(1,2)) end))
assert(not pcall(function() f:TweenSize(UDim2.fromOffset(1,2),"invalid") end))
assert(not pcall(function() f:TweenSize(UDim2.fromOffset(1,2),out,lin,-1) end))
assert(f:TweenSize(UDim2.fromOffset(50,60)))
task.wait(1.2)
assert(f.Size.X.Offset==50 and f.Size.Y.Offset==60)
assert(f:TweenPosition(UDim2.fromOffset(300,300),out,lin,1,false,result("destroy")))
f:Destroy()
task.wait(.1)
assert(#events==5 and events[5]=="destroy:"..Enum.TweenStatus.Canceled)
assert(not f:TweenPosition(UDim2.fromOffset(20,20)))
print("LOCAL_LEGACY_GUI_TWEEN_OK")
"""};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene,output:logs.Add);
runtime.Run(lua.Id);
for(int i=0;i<120;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_LEGACY_GUI_TWEEN_OK") || logs.Any(line=>line.Contains("callback:") || line.Contains("assertion failed") || line.Contains("Script:")))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_LEGACY_GUI_TWEEN_OK");

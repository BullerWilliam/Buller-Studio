using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var module = new SceneNode { Type="ModuleScript", Name="TweenState" };
scene.ReplicatedStorage.Children.Add(module);
scene.Scripts.Add(new GameScript { Id=module.Id, Name=module.Name, Source="return {}" });
var logs = new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
void Run(string source)
{
    var lua = new GameScript { Source="local state=require(game.ReplicatedStorage.TweenState); local ts=game:GetService('TweenService'); "+source };
    scene.Scripts.Add(lua); runtime.Run(lua.Id);
    if (!logs.Any(line=>line==lua.Name+" finished.") || logs.Any(line=>line.Contains("Script:",StringComparison.Ordinal))) throw new Exception(string.Join(Environment.NewLine,logs));
}
Run("""
local gui=Instance.new('ScreenGui',game.Gui); gui.Name='TweenGui'; local image=Instance.new('ImageLabel',gui); image.Name='Image'; image:SetProperty('SliceCenter',Rect.new(0,0,20,40))
local pad=Instance.new('UIPadding',image); pad.Name='Pad'; pad:SetProperty('PaddingTop',UDim.new(0,0))
local info=TweenInfo.new(.5,Enum.EasingStyle.Linear)
state.r=ts:Create(image,info,{SliceCenter=Rect.new(12,24,44,80)})
state.u=ts:Create(pad,info,{PaddingTop=UDim.new(.5,40)})
assert(typeof(state.r)=='Tween','Rect tween absent'); assert(typeof(state.u)=='Tween','UDim tween absent')
state.r.Completed:Connect(function(status) print('RECT_END',status) end)
state.u.Completed:Connect(function(status) print('UDIM_END',status) end)
state.r:Play(); state.u:Play()
""");
runtime.Update(.125f);
Run("""
local r=game.Gui.TweenGui.Image.SliceCenter; local u=game.Gui.TweenGui.Image.Pad.PaddingTop
print('VALUES',r.Min.X,r.Min.Y,r.Max.X,r.Max.Y,u.Scale,u.Offset); assert(r.Min.X==3 and r.Min.Y==6 and r.Max.X==26 and r.Max.Y==50)
assert(u.Scale==.125 and u.Offset==10)
state.r:Pause(); state.u:Pause()
""");
runtime.Update(.125f);
Run("assert(game.Gui.TweenGui.Image.SliceCenter.Min.X==3 and game.Gui.TweenGui.Image.Pad.PaddingTop.Offset==10); state.r:Play(); state.u:Play()");
runtime.Update(.125f);
Run("assert(game.Gui.TweenGui.Image.SliceCenter.Max.Y==60 and game.Gui.TweenGui.Image.Pad.PaddingTop.Offset==20); state.r:Cancel(); state.u:Cancel()");
runtime.Update(.125f);
Run("""
assert(game.Gui.TweenGui.Image.SliceCenter.Max.Y==60 and game.Gui.TweenGui.Image.Pad.PaddingTop.Offset==20)
state.r:Play(); state.u:Play()
""");
runtime.Update(.25f);
Run("assert(game.Gui.TweenGui.Image.SliceCenter.Max.Y==70 and game.Gui.TweenGui.Image.Pad.PaddingTop.Offset==30)");
runtime.Update(.25f);
Run("""
local image=game.Gui.TweenGui.Image; local pad=image.Pad
assert(image.SliceCenter.Min.X==12 and image.SliceCenter.Max.Y==80 and pad.PaddingTop.Scale==.5 and pad.PaddingTop.Offset==40)
assert(state.r.PlaybackState=='Completed' and state.u.PlaybackState=='Completed')
assert(ts:Create(image,TweenInfo.new(1),{SliceCenter=UDim.new(1,2)})==nil)
assert(ts:Create(pad,TweenInfo.new(1),{PaddingTop=Rect.new(0,0,1,1)})==nil)
local a=ts:Create(pad,TweenInfo.new(.5,Enum.EasingStyle.Linear),{PaddingTop=UDim.new(0,0)})
local b=ts:Create(pad,TweenInfo.new(.25,Enum.EasingStyle.Linear),{PaddingTop=UDim.new(1,60)})
a:Play(); b:Play(); assert(a.PlaybackState=='Cancelled'); state.b=b
""");
runtime.Update(.125f);
Run("assert(game.Gui.TweenGui.Image.Pad.PaddingTop.Scale==.75 and game.Gui.TweenGui.Image.Pad.PaddingTop.Offset==50)");
runtime.Update(.125f);
Run("assert(game.Gui.TweenGui.Image.Pad.PaddingTop.Scale==1 and game.Gui.TweenGui.Image.Pad.PaddingTop.Offset==60 and state.b.PlaybackState=='Completed')");
foreach(var tag in new[]{"RECT_END","UDIM_END"}) foreach(var status in new[]{"Cancelled","Completed"}) if(logs.Count(line=>line==tag+"\t"+status)!=1) throw new Exception(string.Join(Environment.NewLine,logs));
var image=scene.Gui.Children.Single(n=>n.Name=="TweenGui").Children.Single(n=>n.Name=="Image");
if(!image.SliceCenter.SequenceEqual(new float[]{12,24,44,80}) || !image.Children.Single(n=>n.Name=="Pad").PaddingTop.SequenceEqual(new float[]{1,60})) throw new Exception("Scene property mismatch");
Console.WriteLine("TWEEN_RECT_UDIM_OK");

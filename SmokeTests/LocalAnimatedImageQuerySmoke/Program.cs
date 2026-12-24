using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;

var folder=Path.Combine(Path.GetTempPath(),"BullerGifQuery-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(Path.Combine(folder,"assets"));
try
{
    var gif=Convert.FromHexString("47494638396102000100800000FF00000000FF21F904000A0000002C0000000002000100000202440A0021F90400140000002C00000000020001000002024C0A003B");
    File.WriteAllBytes(Path.Combine(folder,"assets","test.gif"),gif);
    File.WriteAllBytes(Path.Combine(folder,"assets","bad.gif"),gif[..^2]);
    File.WriteAllBytes(Path.Combine(folder,"assets","unregistered.gif"),gif);
    var project=new GameProject{ProjectPath=folder};
    project.Assets.Add(new ProjectAsset{Id="testgif",Name="test.gif",RelativePath="assets/test.gif",Type="gif",Size=gif.Length});
    project.Assets.Add(new ProjectAsset{Id="badgif",Name="bad.gif",RelativePath="assets/bad.gif",Type="gif",Size=gif.Length-2});
    var author=new GameScript{Source="""
local provider=game:GetService("AnimationClipProvider")
local uri=Content.fromUri("rbxasset://assets/test.gif")
local alias=Content.fromUri("buller-asset://testgif")
assert(type(provider.GetAnimatedImageClipsAsync)=="function","GIF clip query missing")
local clips=provider:GetAnimatedImageClipsAsync(uri)
assert(#clips==1 and clips[1]=="Default")
local frames=provider:GetAnimatedImageClipFramesAsync(uri,"Default")
assert(#frames==2 and frames[1].FrameName=="1" and frames[2].FrameName=="2")
assert(math.abs(frames[1].Duration-.1)<1e-8 and math.abs(frames[2].Duration-.2)<1e-8)
frames[1].Duration=99
local fresh=provider:GetAnimatedImageClipFramesAsync(alias,"default")
assert(fresh[1].Duration<1 and #fresh==2)
local image=Instance.new("ImageLabel",Instance.new("ScreenGui",game.StarterGui))
local player=Instance.new("AnimationPlayer",image)
player.AutoPlay=false
player.AnimationContent=uri
for _,t in ipairs({-2,0,.05,.099,.1,.15,.3,99}) do
    player.TimePosition=t
    local expected=player:GetParameter("CurrentFrame")
    assert(provider:GetAnimatedImageFrameIndexAtTimeAsync(uri,"Default",t)==expected,"frame disagreement")
end
local function bad(fn) assert(not pcall(fn)) end
bad(function() provider:GetAnimatedImageClipsAsync("rbxasset://assets/test.gif") end)
bad(function() provider:GetAnimatedImageClipsAsync(Content.fromAssetId(123)) end)
bad(function() provider:GetAnimatedImageClipsAsync(Content.none) end)
bad(function() provider:GetAnimatedImageClipsAsync(Content.fromUri("https://example.invalid/test.gif")) end)
bad(function() provider:GetAnimatedImageClipsAsync(Content.fromUri("rbxasset://assets/unregistered.gif")) end)
bad(function() provider:GetAnimatedImageClipsAsync(Content.fromUri("rbxasset://assets/bad.gif")) end)
bad(function() provider:GetAnimatedImageClipsAsync(Content.fromUri("rbxasset://assets/../assets/test.gif")) end)
bad(function() provider:GetAnimatedImageClipsAsync({Uri="rbxasset://assets/test.gif"}) end)
bad(function() provider:GetAnimatedImageClipFramesAsync(uri,"unknown") end)
bad(function() provider:GetAnimatedImageFrameIndexAtTimeAsync(uri,"Default",0/0) end)
bad(function() provider:GetAnimatedImageFrameIndexAtTimeAsync(uri,"Default",math.huge) end)
assert(game:GetService("KeyframeSequenceProvider").GetAnimatedImageClipsAsync==nil)
print("LOCAL_ANIMATED_IMAGE_QUERY_OK")
"""};
    project.Scripts.Add(author);
    var logs=new List<string>();
    var runtime=new LuaXRuntime(project,output:logs.Add);
    runtime.Run(author.Id);
    if(!logs.Contains("LOCAL_ANIMATED_IMAGE_QUERY_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
    if(!File.ReadAllBytes(Path.Combine(folder,"assets","test.gif")).SequenceEqual(gif))throw new Exception("Source GIF changed.");
    var asset=project.Assets.Single(a=>a.Id=="testgif");
    GameProjectStore.MoveAssetAsync(project,asset,"Moved").GetAwaiter().GetResult();
    var moved=new GameScript{Source="""
local provider=game:GetService("AnimationClipProvider")
assert(not pcall(function() provider:GetAnimatedImageClipsAsync(Content.fromUri("rbxasset://assets/test.gif")) end))
local alias=Content.fromUri("buller-asset://testgif")
assert(#provider:GetAnimatedImageClipFramesAsync(alias,"Default")==2)
local target=Content.fromUri("rbxasset://assets/Moved/test.gif")
assert(provider:GetAnimatedImageFrameIndexAtTimeAsync(target,"default",.1)==2)
print("GIF_MOVED_QUERY_OK")
"""};
    project.Scripts.Add(moved);
    runtime.Run(moved.Id);
    if(!logs.Contains("GIF_MOVED_QUERY_OK")||!File.ReadAllBytes(Path.Combine(folder,"assets","Moved","test.gif")).SequenceEqual(gif))
        throw new Exception("Moved asset query failed: "+string.Join(Environment.NewLine,logs));
    Console.WriteLine("LOCAL_ANIMATED_IMAGE_QUERY_OK");
}
finally{Directory.Delete(folder,true);}

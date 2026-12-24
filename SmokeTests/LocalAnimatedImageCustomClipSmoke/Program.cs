using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;

var folder=Path.Combine(Path.GetTempPath(),"BullerGifCustom-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(Path.Combine(folder,"assets"));
try
{
    var gif=Convert.FromHexString("47494638396102000100800000FF00000000FF21F904000A0000002C0000000002000100000202440A0021F90400140000002C00000000020001000002024C0A003B");
    File.WriteAllBytes(Path.Combine(folder,"assets","test.gif"),gif);
    var project=new GameProject{ProjectPath=folder};
    project.Assets.Add(new ProjectAsset{Id="testgif",Name="test.gif",RelativePath="assets/test.gif",Type="gif",Size=gif.Length});
    var authorNode=new SceneNode{Type="Script",Name="Author",RunContext="Client"};
    project.Workspace.Children.Add(authorNode);
    var author=new GameScript{Id=authorNode.Id,Name=authorNode.Name,Source="""
local provider=game:GetService("AnimationClipProvider")
local uri=Content.fromUri("rbxasset://assets/test.gif")
local alias=Content.fromUri("buller-asset://testgif")
assert(type(provider.AddAnimatedImageClipAsync)=="function","custom clip API missing")
local signal=provider:GetAnimatedImageClipsChangedSignal(uri)
assert(typeof(signal)=="RBXScriptSignal" and signal==provider:GetAnimatedImageClipsChangedSignal(alias))
local count=0
local c
c=signal:Connect(function(names)
    assert(#names==2 and names[1]=="Default" and names[2]=="Reverse")
    count=count+1
    names[1]="mutated"
end)
local frames=provider:GetAnimatedImageClipFramesAsync(uri,"Default")
local custom={{FrameName=frames[2].FrameName,Duration=.15},{FrameName=frames[1].FrameName,Duration=.25},{FrameName=frames[2].FrameName,Duration=.1}}
provider:AddAnimatedImageClipAsync(alias,"Reverse",custom)
custom[1].Duration=99
assert(#provider:GetAnimatedImageClipsAsync(uri)==2)
local listed=provider:GetAnimatedImageClipFramesAsync(uri,"Reverse")
assert(#listed==3 and listed[1].FrameName=="2" and listed[2].FrameName=="1" and math.abs(listed[1].Duration-.15)<1e-8)
assert(provider:GetAnimatedImageFrameIndexAtTimeAsync(uri,"Reverse",.15)==2)
assert(provider:GetAnimatedImageFrameIndexAtTimeAsync(uri,"Reverse",.4)==3)
local image=Instance.new("ImageLabel",Instance.new("ScreenGui",game.StarterGui));image.Name="CustomImage"
local p=Instance.new("AnimationPlayer",image)
p.AutoPlay=false;p.Loop=false;p.AnimationContent=uri
p:SetParameter("Clip","Reverse")
assert(p:GetParameter("Clip")=="Reverse" and p:GetParameter("CurrentFrame")==1)
p:SetParameter("CurrentFrame",2)
assert(math.abs(p.TimePosition-.15)<1e-8 and p:GetParameter("CurrentFrame")==2)
p.TimePosition=0
p:Play();task.wait(.2)
assert(p:IsA("AnimationPlayer") and p:GetParameter("CurrentFrame")==2 and p.IsPlaying)
task.wait(.35)
assert(not p.IsPlaying and p:GetParameter("CurrentFrame")==3)
assert(count==1)
provider:AddAnimatedImageClipAsync(uri,"Reverse",{{FrameName="1",Duration=.2}})
assert(#provider:GetAnimatedImageClipFramesAsync(alias,"Reverse")==1 and p:GetParameter("CurrentFrame")==1)
task.wait(.025)
assert(count==2)
c:Disconnect()
provider:AddAnimatedImageClipAsync(uri,"Reverse",{{FrameName="2",Duration=.2}})
task.wait(.025)
assert(count==2)
p:SetParameter("Clip")
assert(p:GetParameter("Clip")=="Default" and #provider:GetAnimatedImageClipFramesAsync(uri,"Default")==2)
local function bad(fn) assert(not pcall(fn)) end
bad(function() provider:AddAnimatedImageClipAsync(uri,"Bad",{{FrameName="9",Duration=.1}}) end)
bad(function() provider:AddAnimatedImageClipAsync(uri,"Bad",{{FrameName="1",Duration=0}}) end)
bad(function() provider:AddAnimatedImageClipAsync(uri,"Bad",{{FrameName="1",Duration=0/0}}) end)
bad(function() provider:AddAnimatedImageClipAsync(uri,"Bad",{[2]={FrameName="1",Duration=.1}}) end)
bad(function() provider:AddAnimatedImageClipAsync(Content.fromAssetId(123),"Bad",custom) end)
bad(function() p:SetParameter("Clip","Bad") end)
assert(#provider:GetAnimatedImageClipsAsync(uri)==2)
provider:AddAnimatedImageClipAsync(uri,"default",{{FrameName="2",Duration=.4}})
assert(#provider:GetAnimatedImageClipsAsync(alias)==2)
assert(#provider:GetAnimatedImageClipFramesAsync(alias,"Default")==1)
assert(provider:GetAnimatedImageClipFramesAsync(alias,"default")[1].FrameName=="2")
assert(p:GetParameter("CurrentFrame")==1 and p:GetParameter("Clip")=="Default")
print("GIF_CUSTOM_CLIP_OK")
"""};
    project.Scripts.Add(author);
    var logs=new List<string>();
    var frameColors=new List<(int Index,byte Blue)>();
    var runtime=new LuaXRuntime(project,(node,property,_)=>{
        if(property=="LocalAnimationFrame"&&node.Type=="ImageLabel"&&node.Children.SingleOrDefault(n=>n.Type=="AnimationPlayer")?.LocalAnimationPlayback is {Clip:not null,ClipName:"Reverse"} state)
            frameColors.Add((state.FrameIndex,state.Clip.Frames[state.FrameIndex].Bgra[0]));
    },output:logs.Add);
    runtime.Run(author.Id);
    for(var i=0;i<80&&runtime.HasPendingScripts;i++)runtime.Update(.025f);
    if(!logs.Contains("GIF_CUSTOM_CLIP_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
    if(!frameColors.Contains((0,255))||!frameColors.Contains((1,0))||!frameColors.Contains((2,255)))throw new Exception("Custom frame order/pixels were not actually used.");
    var other=new GameScript{Source="""
local provider=game:GetService("AnimationClipProvider")
local uri=Content.fromUri("rbxasset://assets/test.gif")
assert(#provider:GetAnimatedImageClipsAsync(uri)==1)
assert(not pcall(function() provider:GetAnimatedImageClipFramesAsync(uri,"Reverse") end))
print("GIF_SCOPE_OK")
"""};
    project.Scripts.Add(other);runtime.Run(other.Id);
    if(!logs.Contains("GIF_SCOPE_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
    project.Scripts.Remove(author);authorNode.Enabled=false;
    runtime.RunAll();
    var reset=new GameScript{Id=authorNode.Id,Name=authorNode.Name,Source="""
local p=game:GetService("AnimationClipProvider")
local c=Content.fromUri("buller-asset://testgif")
assert(#p:GetAnimatedImageClipsAsync(c)==1)
print("GIF_RESET_OK")
"""};
    authorNode.Enabled=true;project.Scripts.Add(reset);runtime.Run(reset.Id);
    if(!logs.Contains("GIF_RESET_OK")||!File.ReadAllBytes(Path.Combine(folder,"assets","test.gif")).SequenceEqual(gif))throw new Exception("Reset/source error: "+string.Join(Environment.NewLine,logs));
    Console.WriteLine("LOCAL_ANIMATED_IMAGE_CUSTOM_CLIP_OK");
}
finally{Directory.Delete(folder,true);}

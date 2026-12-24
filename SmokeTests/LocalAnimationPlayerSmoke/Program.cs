using System.IO;
using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var folder=Path.Combine(Path.GetTempPath(),"BullerLocalAnimation-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(Path.Combine(folder,"assets"));
try
{
    var gif=Convert.FromHexString("47494638396102000100800000FF00000000FF21F904000A0000002C0000000002000100000202440A0021F90400140000002C00000000020001000002024C0A003B");
    File.WriteAllBytes(Path.Combine(folder,"assets","test.gif"),gif);
    var scene=new GameProject{ProjectPath=folder};
    scene.Assets.Add(new ProjectAsset{Id="testgif",Name="test.gif",RelativePath="assets/test.gif",Type="gif",Size=gif.Length});
    var author=new GameScript{Name="AnimationAuthor",Source="""
        local screen=Instance.new("ScreenGui",game.StarterGui); screen.Name="Demo"
        local image=Instance.new("ImageLabel",screen); image.Name="Image"
        local a=Instance.new("AnimationPlayer",image); assert(a,"AnimationPlayer creation"); a.Name="Player"
        assert(a.AutoPlay and a.Enabled and a.Loop and a.Speed==1 and not a.IsPlaying)
        a.AutoPlay=false; a.Loop=false
        a.AnimationContent=Content.fromUri("rbxasset://assets/test.gif")
        assert(typeof(a.AnimationContent)=="Content" and a.AnimationContent.Uri=="rbxasset://assets/test.gif")
        a.Speed=2
        assert(a:GetParameter("Clip")=="Default" and a:GetParameter("CurrentFrame")==1)
        assert(not pcall(function() a.IsPlaying=true end) and not pcall(function() a.Speed=0/0 end))
        a:SetParameter("CurrentFrame",2); assert(a:GetParameter("CurrentFrame")==2 and math.abs(a.TimePosition-.1)<.00001)
        a.TimePosition=0
        local ended=0; local stopped=0
        a.Ended:Connect(function() ended=ended+1 end); a.Stopped:Connect(function() stopped=stopped+1 end)
        a:Play(); assert(a.IsPlaying)
        task.wait(.06)
        assert(a:GetParameter("CurrentFrame")==2 and a.IsPlaying,"second frame")
        a:Pause(); local t=a.TimePosition; task.wait(.1); assert(a.TimePosition==t and not a.IsPlaying)
        a:Play(); task.wait(.1)
        assert(not a.IsPlaying and ended==1 and a:GetParameter("CurrentFrame")==2,"ended")
        a.Speed=-1; a:Play(); assert(a.IsPlaying and math.abs(a.TimePosition-.3)<.00001)
        task.wait(.15)
        assert(a:GetParameter("CurrentFrame")==2 and a.IsPlaying)
        a:Stop(); assert(not a.IsPlaying and stopped==1 and math.abs(a.TimePosition-.15)<.03)
        a.Speed=1; a.Loop=true; a:Play(); task.wait(.35)
        assert(a.IsPlaying and ended==1 and a.TimePosition<.3,"loop")
        a:Stop(); assert(stopped==2)
        print("LOCAL_ANIMATION_PLAYER_OK")
        """};
    scene.Scripts.Add(author);
    var logs=new List<string>();var renderedFrames=new List<int>();
    var runtime=new LuaXRuntime(scene,(node,property,_)=>{
        if(property=="LocalAnimationFrame"&&node.Type=="ImageLabel"&&node.Children.SingleOrDefault(n=>n.Type=="AnimationPlayer")?.LocalAnimationPlayback is {Clip:not null} state)
            renderedFrames.Add(state.FrameIndex);
    },output:logs.Add);runtime.Run(author.Id);

    for(int i=0;i<50&&runtime.HasPendingScripts;i++)runtime.Update(.025f);
    if(!logs.SequenceEqual(["LOCAL_ANIMATION_PLAYER_OK","AnimationAuthor finished."]))throw new Exception(string.Join(Environment.NewLine,logs));
    if(!renderedFrames.Contains(0)||!renderedFrames.Contains(1))throw new Exception("Image frame invalidation did not follow playback.");
    Console.WriteLine("LOCAL_ANIMATION_PLAYER_OK");
    var clip=LocalGifAnimation.Decode(gif);
    if(clip.Frames.Length!=2||clip.Width!=2||clip.Height!=1||Math.Abs(clip.Duration-.3)>.00001||
        !clip.Frames[0].Bgra.SequenceEqual(new byte[]{0,0,255,255,255,0,0,255})||
        !clip.Frames[1].Bgra.SequenceEqual(new byte[]{255,0,0,255,255,0,0,255}))
        throw new Exception("Decoded GIF pixels and timing.");
    var delta=LocalGifAnimation.Decode(Convert.FromHexString("474946383961040004008100000000000000ffff000000000021ff0b4e45545343415045322e30030100000021f90405070000002c000000000400040000080c0001080c2040a0c1830203020021f9040d080000002c0000000004000200810000000000ffff000000000008090001081428004080800021f90409090000002c0100010003000200810000000000ffff000000000008080001080040304040003b"));
    if(delta.Frames.Length!=3||delta.Width!=4||delta.Height!=4||Math.Abs(delta.Duration-.24)>.000001)
        throw new Exception("Delta GIF durations.");
    var red=new byte[]{0,0,255,255};var blue=new byte[]{255,0,0,255};var transparent=new byte[4];
    var expected=new[]{new Dictionary<int,byte[]>{{3,blue},{4,red}},new Dictionary<int,byte[]>{{3,blue},{4,red},{5,red},{7,blue}},new Dictionary<int,byte[]>{{3,blue},{4,red},{6,red},{11,blue}}};
    for(int f=0;f<3;f++)for(int pixel=0;pixel<16;pixel++)
        if(!delta.Frames[f].Bgra.AsSpan(pixel*4,4).SequenceEqual(expected[f].GetValueOrDefault(pixel,transparent)))throw new Exception($"GIF compositing {f}:{pixel}");
    bool invalid=false;try{LocalGifAnimation.Decode(gif[..^2]);}catch(IOException){invalid=true;}
    if(!invalid||LocalGifAnimation.Load(scene,"https://example.com/test.gif") is not null||LocalGifAnimation.Load(scene,"rbxasset://assets/not-registered.gif") is not null)
        throw new Exception("Invalid or unauthorized asset accepted.");
    Console.WriteLine("LOCAL_GIF_PIXEL_DECODE_OK");
    var asset=scene.Assets.Single();
    GameProjectStore.MoveAssetAsync(scene,asset,"Moved").GetAwaiter().GetResult();
    var movedPlayer=GameProjectStore.Flatten(scene.Gui.Children).Single(n=>n.Type=="AnimationPlayer");
    if(movedPlayer.LocalAnimationPlayer?.Uri!="rbxasset://assets/Moved/test.gif"||
        LocalGifAnimation.Load(scene,movedPlayer.LocalAnimationPlayer.Uri) is null||LocalGifAnimation.Load(scene,"buller-asset://testgif") is null||
        !File.ReadAllBytes(Path.Combine(folder,"assets","Moved","test.gif")).SequenceEqual(gif))
        throw new Exception("Asset move did not preserve live local content.");
    Console.WriteLine("LOCAL_ANIMATION_ASSET_MOVE_OK");

    var player=GameProjectStore.Flatten(scene.Gui.Children).Single(n=>n.Type=="AnimationPlayer");
    if(player.LocalAnimationPlayback is not null)throw new Exception("Moved asset must invalidate transient decoded state.");
    var clone=GameProjectStore.CloneSubtree(player,out _)??throw new Exception("Could not clone.");
    if(clone.LocalAnimationPlayback is not null||clone.LocalAnimationPlayer?.Uri!=player.LocalAnimationPlayer?.Uri)throw new Exception("Clone playback state leakage.");
    var json=JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions);
    if(json.Contains("LocalAnimationPlayback")||json.Contains("Bgra"))throw new Exception("Decoded pixels persisted.");
    var restored=JsonSerializer.Deserialize<GameProject>(json,GameProjectStore.JsonOptions)!;restored.ProjectPath=folder;GameProjectStore.EnsureProject(restored);
    var restoredPlayer=GameProjectStore.Flatten(restored.Gui.Children).Single(n=>n.Type=="AnimationPlayer");
    if(restoredPlayer.LocalAnimationPlayback is not null||restoredPlayer.LocalAnimationPlayer?.AutoPlay!=false||restoredPlayer.LocalAnimationPlayer?.Loop!=true)
        throw new Exception("Reload configuration/runtime isolation.");
    var verify=new GameScript{Name="Reload",Source="""
        local a=game.StarterGui.Demo.Image.Player
        assert(not a.IsPlaying and a.TimePosition==0 and a:GetParameter("CurrentFrame")==1)
        a.AnimationContent=Content.fromUri("buller-asset://testgif")
        a.AutoPlay=true; a:Play(); assert(a.IsPlaying); a.Enabled=false; assert(not a.IsPlaying)
        a.Enabled=true; a:Play(); assert(a.IsPlaying)
        a.AnimationContent=Content.fromAssetId(123); a:Play(); assert(not a.IsPlaying and a:GetParameter("CurrentFrame")==nil)
        a.AnimationContent=Content.fromUri("buller-asset://testgif"); assert(a.IsPlaying)
        a:Destroy(); print("LOCAL_ANIMATION_PLAYER_RELOAD_OK")
        """};
    restored.Scripts.Clear();restored.Scripts.Add(verify);logs.Clear();var runtime2=new LuaXRuntime(restored,output:logs.Add);runtime2.Run(verify.Id);
    if(!logs.SequenceEqual(["LOCAL_ANIMATION_PLAYER_RELOAD_OK","Reload finished."])||restoredPlayer.LocalAnimationPlayback is not null)
        throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine("LOCAL_ANIMATION_PLAYER_RELOAD_OK");

}
finally{Directory.Delete(folder,true);}

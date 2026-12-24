using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
scene.Players.Children.Add(new SceneNode{Type="Player",Name="LocalPlayer",Id="runtime-local"});
var server=new GameScript{Name="WindowServer",Source="""
    local service=game:GetService("TextChatService")
    local lobby=Instance.new("TextChannel",service.TextChannels); lobby.Name="Lobby"
    local other=Instance.new("TextChannel",service.TextChannels); other.Name="Other"
    lobby:AddUserAsync(game.Players.LocalPlayer.UserId)
    local command=Instance.new("TextChatCommand",lobby); command.PrimaryAlias="/hide"
    local screen=Instance.new("ScreenGui",game.StarterGui); screen.Name="WindowScreen"
    local w=Instance.new("TextChannelWindow",screen); assert(w,"TextChannelWindow creation"); w.Name="Window"
    assert(w:IsA("GuiObject") and w:IsA("GuiBase2d") and w.Target==nil and w.UseDefaultFont,"defaults "..tostring(w.Target).." "..tostring(w.UseDefaultFont).." "..tostring(w:IsA("GuiObject")))
    w.Size=UDim2.fromOffset(400,300); w.Position=UDim2.fromOffset(10,20)
    local changes=0; w:GetPropertyChangedSignal("Target"):Connect(function() changes=changes+1 end)
    w.Target=lobby; w.Target=lobby
    assert(w.Target==lobby and changes==1 and not pcall(function() w.Target=screen end),"target setter count "..changes.." target "..tostring(w.Target==lobby))
    w.UseDefaultFont=false; w.ShowAvatars=true; w.FontFace=Font.fromEnum(Enum.Font.GothamBold)
    assert(w.FontFace.Weight==Enum.FontWeight.Bold and not w.UseDefaultFont and w.ShowAvatars,"font/toggles "..tostring(w.FontFace.Weight).." "..tostring(w.UseDefaultFont).." "..tostring(w.ShowAvatars))
    assert(not pcall(function() w.FontFace="bad" end) and not pcall(function() w.ShowAvatars=1 end),"typed failures")
    local corner=Instance.new("UICorner",w); local bad=Instance.new("Frame",w); local off=Instance.new("TextChannelWindow",workspace)
    assert(corner.Parent==w and bad.Parent==nil and off.Parent==nil,"hierarchy guards")
    bad:Destroy(); off:Destroy()
    local copy=w:Clone(); copy:SetProperty("Name","OtherWindow"); copy:SetProperty("Parent",screen)
    copy.Target=other; copy.ShowAvatars=false
    assert(copy.Target==other and w.Target==lobby and w.ShowAvatars,"clone")
    print("LOCAL_TEXT_CHANNEL_WINDOW_AUTHORING_OK")
    """};
var client=new GameScript{Name="WindowClient",Source="""
    local chat=game.TextChatService
    local lobby=chat.TextChannels.Lobby; local other=chat.TextChannels.Other
    lobby:SendAsync("/hide secret")
    lobby:SendAsync("hello <b>literal</b>")
    lobby:DisplaySystemMessage("system")
    other:DisplaySystemMessage("separate")
    assert(other:SendAsync("blocked").Status==Enum.TextChatMessageStatus.InvalidTextChannelPermissions)
    assert(lobby:SendAsync(string.rep("x",4200)).Status==Enum.TextChatMessageStatus.MessageTooLong)
    print("LOCAL_TEXT_CHANNEL_WINDOW_DISPATCH_OK")
    """};
scene.ServerScriptService.Children.Add(new SceneNode{Type="Script",Id=server.Id,Name=server.Name});
scene.ReplicatedStorage.Children.Add(new SceneNode{Type="Script",RunContext="Client",Id=client.Id,Name=client.Name});
scene.Scripts.AddRange([server,client]);
var log=new List<string>();var refreshes=new List<string>();
var runtime=new LuaXRuntime(scene,(node,property,_)=>{if(property=="LocalChatHistory")refreshes.Add(node.Name);},output:log.Add);
runtime.Run(server.Id);runtime.Run(client.Id);
if(!log.SequenceEqual(["LOCAL_TEXT_CHANNEL_WINDOW_AUTHORING_OK","WindowServer finished.","LOCAL_TEXT_CHANNEL_WINDOW_DISPATCH_OK","WindowClient finished."]))throw new Exception(string.Join(Environment.NewLine,log));
Console.WriteLine("LOCAL_TEXT_CHANNEL_WINDOW_AUTHORING_OK");
Console.WriteLine("LOCAL_TEXT_CHANNEL_WINDOW_DISPATCH_OK");
var windows=GameProjectStore.Flatten(scene.Gui.Children).Where(n=>n.Type=="TextChannelWindow").ToDictionary(n=>n.Name);
var main=windows["Window"];var alternate=windows["OtherWindow"];
if(!refreshes.SequenceEqual(["Window","Window","OtherWindow"]))throw new Exception("Targeted UI invalidation: "+string.Join(",",refreshes));
if(LocalChatWindowData.EffectiveFont(main).Weight!="Bold")throw new Exception("Custom face selection.");
main.LocalChatWindow!.UseDefaultFont=true;
if(LocalChatWindowData.EffectiveFont(main)==main.GuiFontFace)throw new Exception("Default face selection.");
main.LocalChatWindow.UseDefaultFont=false;
var mainRows=LocalChatWindowHistory.Rows(scene,main);var alternateRows=LocalChatWindowHistory.Rows(scene,alternate);
if(mainRows.Count!=2||mainRows[0].Text!="hello <b>literal</b>"||mainRows[1].Text!="system"||mainRows[1].Sender!=""||
    !LocalChatWindowData.DisplayText(mainRows[0],true).StartsWith("[L] LocalPlayer: ")||LocalChatWindowData.DisplayText(mainRows[0],false)!="LocalPlayer: hello <b>literal</b>"||
    alternateRows.Count!=1||alternateRows[0].Text!="separate")throw new Exception("Window projection and local sender/system separation.");
var serialized=JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions);
if(serialized.Contains("hello <b>literal</b>")||serialized.Contains("LocalChatHistory"))throw new Exception("Transient history persisted.");
var restored=JsonSerializer.Deserialize<GameProject>(serialized,GameProjectStore.JsonOptions)!;GameProjectStore.EnsureProject(restored);
var loaded=GameProjectStore.Flatten(restored.Gui.Children).Where(n=>n.Type=="TextChannelWindow").ToDictionary(n=>n.Name);
if(loaded["Window"].LocalChatWindow?.TargetId!=main.LocalChatWindow?.TargetId||loaded["Window"].GuiFontFace?.Weight!="Bold"||LocalChatWindowHistory.Rows(restored,loaded["Window"]).Count!=0)
    throw new Exception("Reload configuration/history isolation.");
Console.WriteLine("LOCAL_TEXT_CHANNEL_WINDOW_PROJECTION_RELOAD_OK");
var switcher=new GameScript{Name="WindowChange",Source="""
    local w=game.StarterGui.WindowScreen.Window
    local old=w.Target; local other=game.TextChatService.TextChannels.Other
    w.Target=other; assert(w.Target==other)
    w.Target=nil; assert(w.Target==nil)
    w.Target=old; local count=0; w:GetPropertyChangedSignal("Target"):Connect(function() count=count+1 end)
    old:Destroy(); assert(w.Target==nil and count==1)
    print("LOCAL_TEXT_CHANNEL_WINDOW_LIFECYCLE_OK")
    """};
scene.Scripts.Add(switcher);log.Clear();runtime.Run(switcher.Id);
if(!log.SequenceEqual(["LOCAL_TEXT_CHANNEL_WINDOW_LIFECYCLE_OK","WindowChange finished."])||LocalChatWindowHistory.Rows(scene,main).Count!=0)
    throw new Exception(string.Join(Environment.NewLine,log));
Console.WriteLine("LOCAL_TEXT_CHANNEL_WINDOW_LIFECYCLE_OK");
var folder=restored.TextChatService.Children.Single(n=>n.Name=="TextChannels");
for(int i=0;i<12;i++)
{
    var channel=new SceneNode{Type="TextChannel",Name=$"Burst{i}"};folder.Children.Add(channel);
    for(int j=0;j<110;j++)LocalChatWindowHistory.Record(restored,channel,"LocalPlayer",$"row{j}");
    if(channel.LocalChatHistory?.Count!=100||channel.LocalChatHistory[0].Text!="row10")throw new Exception("Per-channel cap.");
}
if(folder.Children.Sum(n=>n.LocalChatHistory?.Count??0)!=LocalChatWindowHistory.TotalLimit)throw new Exception("Total history cap.");
Console.WriteLine("LOCAL_TEXT_CHANNEL_WINDOW_HISTORY_BOUNDS_OK");

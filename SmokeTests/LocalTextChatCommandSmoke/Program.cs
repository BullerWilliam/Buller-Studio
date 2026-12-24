using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
scene.Players.Children.Add(new SceneNode {Type="Player",Name="LocalPlayer",Id="runtime-local"});
var server=new GameScript {Name="ChatServer",Source="""
    local chat=game:GetService("TextChatService")
    assert(chat,"local chat service")
    assert(chat==game.TextChatService and chat.Parent==game and game:FindFirstChild("TextChatService")==chat and not Instance.new("TextChatService") and not Instance.new("TextSource"))
    assert(not pcall(function() chat.MessageReceived:Connect(function() end) end),"server receive signal rejected")
    local c=Instance.new("TextChannel",chat.TextChannels); assert(c,"channel"); c.Name="Lobby"
    local other=Instance.new("TextChannel",chat.TextChannels); other.Name="Other"
    local p=game.Players.LocalPlayer
    local source,added=c:AddUserAsync(p.UserId)
    assert(source and added and source.UserId==p.UserId and source.CanSend and source.Parent==c,"membership")
    local again,created=c:AddUserAsync(p.UserId); assert(again==source and not created,"idempotent")
    local missing,missingAdded=c:AddUserAsync(1234567); assert(missing==nil and not missingAdded,"unknown player")
    other:AddUserAsync(p.UserId)
    assert(not pcall(function() c:SendAsync("bad") end),"server cannot send")
    local global=Instance.new("TextChatCommand",chat.TextChatCommands); assert(global,"command"); global.Name="Global"
    global.PrimaryAlias="/wave"; global.SecondaryAlias="/w"
    global.Triggered:Connect(function(origin,text)
        assert(origin.UserId==p.UserId)
        print("GLOBAL:"..text)
    end)
    local scoped=Instance.new("TextChatCommand",c); scoped.Name="Scoped"; scoped.PrimaryAlias="hello"; scoped.MatchMode=Enum.TextChatCommandMatchMode.WholeWord; scoped.DeliverMessage=true
    scoped.Triggered:Connect(function(origin,text) assert(origin==source and text=="hello"); print("SCOPED:"..text) end)
    local exact=Instance.new("TextChatCommand",c); exact.Name="Exact"; exact.PrimaryAlias="secret"; exact.MatchMode=Enum.TextChatCommandMatchMode.Exact
    exact.Triggered:Connect(function(origin,text) print("EXACT:"..text) end)
    local conflict=Instance.new("TextChatCommand",c); conflict.Name="Conflict"; conflict.PrimaryAlias="hello"; conflict.MatchMode=Enum.TextChatCommandMatchMode.Exact; conflict.Enabled=false
    conflict.Triggered:Connect(function(origin,text) print("CONFLICT:"..text) end)
    local changed=0; global:GetPropertyChangedSignal("AutocompleteVisible"):Connect(function() changed=changed+1 end)
    global.AutocompleteVisible=false; global.AutocompleteVisible=false; assert(changed==1 and not global.AutocompleteVisible)
    assert(not pcall(function() global.MatchMode="bad" end) and not pcall(function() global.Enabled=1 end))
    print("LOCAL_CHAT_SERVER_OK")
    """};
var client=new GameScript {Name="ChatClient",Source="""
    local chat=game.TextChatService; local c=chat.TextChannels.Lobby; local other=chat.TextChannels.Other
    local received=0; local sent=0
    chat.SendingMessage:Connect(function(m) sent=sent+1 end)
    c.MessageReceived:Connect(function(m) received=received+1; assert(m.TextChannel==c and m.Status==Enum.TextChatMessageStatus.Success) end)
    assert(not pcall(function() c:AddUserAsync(game.Players.LocalPlayer.UserId) end),"client cannot add")
    c:SendAsync("/WAVE hi")
    assert(received==0 and sent==0,"sunk command")
    local normal=c:SendAsync("/waves", "demo"); assert(normal.Text=="/waves" and normal.Metadata=="demo" and typeof(normal.Timestamp)=="DateTime" and normal.TextSource.UserId==game.Players.LocalPlayer.UserId,"local message")
    assert(received==1 and sent==1,"ordinary dispatch")
    c:SendAsync("say HELLO!"); assert(received==2 and sent==2,"delivered scoped")
    other:SendAsync("hello"); assert(received==2 and sent==3,"channel scope")
    c:SendAsync("secret no"); assert(received==3 and sent==4)
    c:SendAsync("SECRET"); assert(received==3 and sent==4,"exact sink")
    c:SendAsync("/w second"); assert(received==3 and sent==4,"secondary alias")
    c.Conflict.Enabled=true; c:SendAsync("hello"); assert(received==3 and sent==4,"sink takes priority")
    c.Conflict.Enabled=false; local system=c:DisplaySystemMessage("system","local"); assert(system.TextSource==nil and system.Text=="system" and received==4 and sent==4)
    local source=c:FindFirstChildOfClass("TextSource"); source.CanSend=false
    assert(c:SendAsync("blocked").Status==Enum.TextChatMessageStatus.InvalidTextChannelPermissions and received==4 and sent==4)
    source.CanSend=true
    assert(c:SendAsync("bad",string.rep("x",201)).Text=="" and received==4 and sent==4)
    print("LOCAL_CHAT_CLIENT_OK")
    """};
scene.ServerScriptService.Children.Add(new SceneNode{Type="Script",Id=server.Id,Name=server.Name});
scene.ReplicatedStorage.Children.Add(new SceneNode{Type="Script",RunContext="Client",Id=client.Id,Name=client.Name});
scene.Scripts.AddRange([server,client]);
var log=new List<string>();var runtime=new LuaXRuntime(scene,output:log.Add);
runtime.Run(server.Id);runtime.Run(client.Id);
var expected=new[]{"LOCAL_CHAT_SERVER_OK","ChatServer finished.","GLOBAL:/WAVE hi","SCOPED:hello","EXACT:SECRET","GLOBAL:/w second","CONFLICT:hello","LOCAL_CHAT_CLIENT_OK","ChatClient finished."};
if(!log.SequenceEqual(expected))throw new Exception(string.Join(Environment.NewLine,log));
Console.WriteLine("LOCAL_CHAT_COMMAND_DISPATCH_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
var verify=new GameScript{Source="""
    local chat=game.TextChatService
    assert(chat.TextChatCommands.Global.PrimaryAlias=="/wave" and not chat.TextChatCommands.Global.AutocompleteVisible)
    assert(chat.TextChannels.Lobby.Scoped.MatchMode=="WholeWord" and chat.TextChannels.Lobby.Scoped.DeliverMessage)
    assert(chat.TextChannels.Lobby:FindFirstChildOfClass("TextSource")==nil)
    local copy=chat.TextChannels.Lobby:Clone(); assert(copy.Scoped.PrimaryAlias=="hello")
    copy.Scoped.PrimaryAlias="different"; assert(chat.TextChannels.Lobby.Scoped.PrimaryAlias=="hello")
    print("LOCAL_CHAT_RELOAD_OK")
    """};
restored.Scripts.Clear();restored.Scripts.Add(verify);log.Clear();new LuaXRuntime(restored,output:log.Add).Run(verify.Id);
if(!log.SequenceEqual(["LOCAL_CHAT_RELOAD_OK",$"{verify.Name} finished."]))throw new Exception(string.Join(Environment.NewLine,log));
Console.WriteLine("LOCAL_CHAT_RELOAD_OK");

var matcher=new LocalChatData{PrimaryAlias="/wave",SecondaryAlias="/w"};
if(matcher.Match("/WAVE hi")!="/wave"||matcher.Match("/waves") is not null||matcher.Match("Hi /wave") is not null||matcher.Match("/wave\t") is not null||matcher.Match("/w hello")!="/w")throw new Exception("StartsWith boundary.");
matcher.PrimaryAlias="wave";matcher.SecondaryAlias="x";matcher.MatchMode="WholeWord";
if(matcher.Match("Hello WAVE!")!="wave"||matcher.Match("waves") is not null||matcher.Match("hello,wave") is not null||matcher.Match("x") is not null)throw new Exception("WholeWord boundary/minimum.");
matcher.MatchMode="Exact";
if(matcher.Match("WAVE")!="wave"||matcher.Match("wave hi") is not null||matcher.Match("x") is not null)throw new Exception("Exact boundary/minimum.");
Console.WriteLine("LOCAL_CHAT_MATCH_BOUNDARIES_OK");

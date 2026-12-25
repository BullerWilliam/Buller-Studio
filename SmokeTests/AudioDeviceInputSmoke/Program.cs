using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;
var project=new GameProject();
var input=new SceneNode{Type="AudioDeviceInput",Name="Input"};
var fader=new SceneNode{Type="AudioFader",Name="Fader"};
var output=new SceneNode{Type="AudioDeviceOutput",Name="Output"};
var wire1=new SceneNode{Type="Wire",Name="Wire1",LocalAudioGraph=new LocalAudioGraphData{SourceId=input.Id,TargetId=fader.Id,SourceName="Output",TargetName="Input"}};
var wire2=new SceneNode{Type="Wire",Name="Wire2",LocalAudioGraph=new LocalAudioGraphData{SourceId=fader.Id,TargetId=output.Id,SourceName="Output",TargetName="Input"}};
project.Workspace.Children.AddRange([input,fader,output,wire1,wire2]);
input.ObjectValueId=fader.Id;
project.Players.Children.Add(new SceneNode{Type="Player",Name="LocalPlayer"});
project.Scripts.Add(new GameScript{Source="""
local made=Instance.new("AudioDeviceInput");assert(made:IsA("AudioDeviceInput") and made.Active==false and made.IsReady==false);made:Destroy()
local i=workspace.Input
assert(i.Player==nil,"malformed persisted Player reference normalized")
assert(i:IsA("AudioDeviceInput") and i:IsA("Instance"),"constructor/ancestry")
assert(i.AccessType=="Deny" and i.Volume==1 and i.Muted==false and i.Active==false and i.IsReady==false,"defaults")
assert(#i:GetInputPins()==0 and i:GetOutputPins()[1]=="Output","pins")
local changed=0
local player=game.Players.LocalPlayer;i.Player=player;assert(i.Player==player)
assert(not pcall(function() i.Player=workspace.Fader end))
assert(not pcall(function() i.IsReady=true end))
i.WiringChanged:Connect(function(connected,pin) changed=changed+1 end)
i:SetUserIdAccessList({123,456})
local ids=i:GetUserIdAccessList();assert(ids[1]==123 and ids[2]==456 and ids[3]==nil,"access list")
assert(not pcall(function() i:SetUserIdAccessList({1,2.5}) end),"fraction accepted")
assert(not pcall(function() i:SetUserIdAccessList({[2]=1}) end),"sparse accepted")
i.AccessType="Allow";i.Muted=true;i.Volume=.5
assert(not pcall(function() i.Volume=3.1 end),"volume upper bound accepted")
assert(not pcall(function() i:SetUserIdAccessList({9007199254740992}) end),"unsafe user ID accepted")
assert(i.AccessType=="Allow" and i.Muted and i.Volume==.5)
assert(not pcall(function() i.AccessType="Bad" end),"invalid access type")
assert(not pcall(function() i.Active=true end),"active writable")
local clone=i:Clone();assert(clone.AccessType=="Allow" and clone.Muted and clone:GetUserIdAccessList()[2]==456,"clone")
assert(i:GetConnectedWires("Output")[1]==workspace.Wire1,"graph wire")
ids[1]=999;assert(i:GetUserIdAccessList()[1]==123,"snapshot isolation")
workspace.Wire1.SourceName="Bad";workspace.Wire1.SourceName="Output"
task.wait(.05);assert(changed>0,"wiring event")
print("AUDIO_DEVICE_INPUT_OK")
"""});
GameProjectStore.EnsureProject(project);
project=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(project))!;
GameProjectStore.EnsureProject(project);
var logs=new List<string>();var runtime=new LuaXRuntime(project,output:logs.Add);runtime.Run(project.Scripts[0].Id);for(var n=0;n<10;n++)runtime.Update(.02f);if(!logs.Contains("AUDIO_DEVICE_INPUT_OK"))throw new Exception(string.Join("\n",logs));var reloaded=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(project,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;GameProjectStore.EnsureProject(reloaded);reloaded.Scripts.Clear();
var verify=new GameScript{Source="""
local i=workspace.Input
assert(i.AccessType=="Allow" and i.Muted==true and i.Volume==.5)
assert(i.Player==game.Players.LocalPlayer and i:GetUserIdAccessList()[1]==123)
assert(i:GetConnectedWires("Output")[1]==workspace.Wire1)
print("AUDIO_DEVICE_INPUT_RELOAD_OK")
"""};
reloaded.Scripts.Add(verify);var savedLogs=new List<string>();new LuaXRuntime(reloaded,output:savedLogs.Add).Run(verify.Id);if(!savedLogs.Contains("AUDIO_DEVICE_INPUT_RELOAD_OK"))throw new Exception(string.Join("\n",savedLogs));
Console.WriteLine("AUDIO_DEVICE_INPUT_OK");

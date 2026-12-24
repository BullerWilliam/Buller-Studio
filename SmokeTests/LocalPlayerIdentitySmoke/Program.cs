using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;

var folder=Path.Combine(Path.GetTempPath(),"buller-player-identity-smoke-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(folder);
try
{
var scene=new GameProject{ProjectPath=folder};
var local=new SceneNode{Type="Player",Name="LocalPlayer",Id="runtime-local"};
var other=new SceneNode{Type="Player",Name="Alice",Id="local-alice"};
scene.Players.Children.AddRange([local,other]);
var lua=new GameScript {Source="""
    local players=game:GetService("Players")
    local localPlayer=players.LocalPlayer
    local alice=players:FindFirstChild("Alice")
    assert(localPlayer and alice)
    assert(localPlayer.UserId==-1 and type(alice.UserId)=="number" and alice.UserId<-1)
    assert(localPlayer.DisplayName=="LocalPlayer" and alice.DisplayName=="Alice")
    assert(players:GetPlayerByUserId(localPlayer.UserId)==localPlayer and players:GetPlayerByUserId(alice.UserId)==alice)
    assert(players:GetNameFromUserIdAsync(alice.UserId)=="Alice")
    assert(players:GetUserIdFromNameAsync("alice")==alice.UserId)
    assert(players:GetPlayerByUserId(123456)==nil)
    assert(not pcall(function() players:GetNameFromUserIdAsync(123456) end))
    assert(not pcall(function() players:GetUserIdFromNameAsync("unknown") end))
    assert(not pcall(function() localPlayer.UserId=123 end))
    assert(not pcall(function() alice.DisplayName="wrong" end))
    assert(localPlayer:GetProperty("UserId")==-1)
    local store=game:GetService("DataStoreService"):GetDataStore("players")
    store:SetAsync(tostring(localPlayer.UserId),10,{localPlayer.UserId})
    local value,info=store:GetAsync(tostring(localPlayer.UserId))
    assert(value==10 and info:GetUserIds()[1]==localPlayer.UserId)
    print("LOCAL_ALICE_ID:"..tostring(alice.UserId))
    print("LOCAL_PLAYER_IDENTITY_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (logs.Count!=3 || !logs[0].StartsWith("LOCAL_ALICE_ID:") || logs[1]!="LOCAL_PLAYER_IDENTITY_OK" || logs[2]!=$"{lua.Name} finished.") throw new Exception(string.Join(Environment.NewLine,logs));
var aliceId=logs[0];
var observer=new GameScript {Source="""
    local players=game:GetService("Players")
    assert(typeof(players.PlayerAdded)=="RBXScriptSignal" and typeof(players.PlayerRemoving)=="RBXScriptSignal")
    players.PlayerAdded:Connect(function(player)
        assert(players:GetPlayerByUserId(player.UserId)==player)
        print("LOCAL_JOIN_"..player.Name)
    end)
    players.PlayerRemoving:Connect(function(player)
        assert(player.Parent==players and players:GetPlayerByUserId(player.UserId)==player)
        print("LOCAL_LEAVE_"..player.Name)
        if player.Name=="Newcomer" then player:Destroy() end
    end)
    """};
scene.Scripts.Add(observer);
logs.Clear();
runtime.Run(observer.Id);
logs.Clear();
runtime.NotifyInitialLocalPlayers();
runtime.NotifyInitialLocalPlayers();
if(!logs.SequenceEqual(["LOCAL_JOIN_LocalPlayer","LOCAL_JOIN_Alice"])) throw new Exception(string.Join(Environment.NewLine,logs));
logs.Clear();
var newcomer=new SceneNode{Type="Player",Name="Newcomer",Id="runtime-new"};
scene.Players.Children.Add(newcomer);
runtime.RegisterExternalSubtree(newcomer);
runtime.RegisterExternalSubtree(newcomer);
runtime.RemoveExternalSubtree(newcomer);
runtime.RemoveExternalSubtree(newcomer);
if(!logs.SequenceEqual(["LOCAL_JOIN_Newcomer","LOCAL_LEAVE_Newcomer"]) || scene.Players.Children.Contains(newcomer))
    throw new Exception(string.Join(Environment.NewLine,logs));
logs.Clear();
runtime.NotifyLocalPlayersLeaving();
runtime.NotifyLocalPlayersLeaving();
if(!logs.SequenceEqual(["LOCAL_LEAVE_LocalPlayer","LOCAL_LEAVE_Alice"])) throw new Exception(string.Join(Environment.NewLine,logs));
scene.Scripts.Clear();
logs.Clear();
runtime.RunAll();
runtime.NotifyInitialLocalPlayers();
if(logs.Count!=0) throw new Exception("Stale lifecycle callbacks: "+string.Join(Environment.NewLine,logs));
var fresh=new GameProject{ProjectPath=folder};
fresh.Players.Children.AddRange([new SceneNode{Type="Player",Name="LocalPlayer",Id="different-runtime-id"},new SceneNode{Type="Player",Name="Alice",Id="local-alice"}]);
var verify=new GameScript{Source="""
    local players=game:GetService("Players")
    assert(players.LocalPlayer.UserId==-1)
    print("LOCAL_ALICE_ID:"..tostring(players.Alice.UserId))
    local value,info=game:GetService("DataStoreService"):GetDataStore("players"):GetAsync("-1")
    assert(value==10 and info:GetUserIds()[1]==-1)
    print("LOCAL_PLAYER_IDENTITY_REOPEN_OK")
    """};
fresh.Scripts.Add(verify);
logs.Clear();
new LuaXRuntime(fresh,output:logs.Add).Run(verify.Id);
if(!logs.SequenceEqual([aliceId,"LOCAL_PLAYER_IDENTITY_REOPEN_OK",$"{verify.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_PLAYER_IDENTITY_OK");
Console.WriteLine("LOCAL_PLAYER_LIFECYCLE_OK");
Console.WriteLine("LOCAL_PLAYER_IDENTITY_REOPEN_OK");
}
finally { Directory.Delete(folder,true); }

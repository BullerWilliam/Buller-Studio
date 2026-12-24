using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var red = new SceneNode { Type = "Team", Name = "Red", TeamColor = "#FF0000" };
var blue = new SceneNode { Type = "Team", Name = "Blue", TeamColor = "#0000FF" };
var green = new SceneNode { Type = "Team", Name = "Green", TeamColor = "#00FF00" };
scene.Teams.Children.AddRange([red,blue,green]);
var alice = new SceneNode { Type = "Player", Name = "LocalPlayer", Team = red.Id };
var bob = new SceneNode { Type = "Player", Name = "Bob" };
scene.Players.Children.AddRange([alice,bob]);
var observer = new SceneNode { Type = "Script", Name = "TeamObserver" };
var state = new SceneNode { Type = "ModuleScript", Name = "TeamState" };
scene.ServerScriptService.Children.Add(observer);
scene.ReplicatedStorage.Children.Add(state);
scene.Scripts.Add(new GameScript { Id = state.Id, Name = state.Name, Source = "return {}" });
scene.Scripts.Add(new GameScript { Id = observer.Id, Name = observer.Name, Source = """
local teams=game:GetService("Teams")
local players=game:GetService("Players")
local red,blue,green=teams.Red,teams.Blue,teams.Green
local alice,bob=players.LocalPlayer,players.Bob
local state=require(game.ReplicatedStorage.TeamState)
local newcomer
local function contains(team,player)
    for _,member in ipairs(team:GetPlayers()) do if member==player then return true end end
    return false
end
local function checkPlayer(player)
    assert(typeof(player)=="Player")
    if player.Name=="LocalPlayer" then assert(player==alice)
    elseif player.Name=="Bob" then assert(player==bob)
    else
        assert(player.Name=="Newcomer")
        if newcomer then assert(player==newcomer) else newcomer=player end
    end
end
assert(contains(red,alice) and #red:GetPlayers()==1 and #blue:GetPlayers()==0)
assert(typeof(red.PlayerAdded)=="RBXScriptSignal" and typeof(red.PlayerRemoved)=="RBXScriptSignal","team membership signals missing")
local stale
state.connections={}
for _,team in ipairs({red,blue,green}) do
    local name=team.Name
    state.connections[name.."Added"]=team.PlayerAdded:Connect(function(player,...)
        assert(select("#",...)==0)
        checkPlayer(player)
        assert(contains(team,player) and player.Team==team)
        print(name.."Added",player.Name)
        if name=="Red" and stale then stale:Disconnect() end
    end)
    state.connections[name.."Removed"]=team.PlayerRemoved:Connect(function(player,...)
        assert(select("#",...)==0)
        checkPlayer(player)
        assert(not contains(team,player))
        print(name.."Removed",player.Name)
    end)
end
stale=red.PlayerAdded:Connect(function() print("STALE_RED") end)
state.greenSignal=green.PlayerAdded
assert(typeof(state.connections.RedAdded)=="RBXScriptConnection" and state.connections.RedAdded.Connected)
print("TEAM_READY")
""" });
var logs = new List<string>();
var runtime = new LuaXRuntime(scene, output: logs.Add);
runtime.Run(observer.Id);
runtime.NotifyInitialLocalPlayers();
runtime.Update(.05f);
void Run(string source)
{
    var lua = new GameScript { Source = source };
    scene.Scripts.Add(lua);
    runtime.Run(lua.Id);
    runtime.Update(.05f);
}
Run("game.Players.LocalPlayer:SetProperty('Team',game.Teams.Blue)");
Run("game.Players.LocalPlayer:SetProperty('Team',game.Teams.Blue)");
Run("local p=game.Players.LocalPlayer; p:SetProperty('Team',{Id=game.Teams.Red.Id}); assert(p.Team==game.Teams.Blue)");
Run("game.Players.LocalPlayer.Team={Id=game.Teams.Red.Id}");
Run("assert(game.Players.LocalPlayer.Team==game.Teams.Blue)");
Run("local p=game.Players.LocalPlayer; p:SetProperty('Team','Red'); assert(p.Team==game.Teams.Blue)");
Run("game.Players.LocalPlayer.Team='Red'");
Run("assert(game.Players.LocalPlayer.Team==game.Teams.Blue)");
Run("game.Players.LocalPlayer.Team=game.Teams.Red");
Run("assert(game.Players.LocalPlayer.Team==game.Teams.Red)");
alice.Team = blue.Id;
runtime.SynchronizeExternalProperty(alice,"Team");
runtime.SynchronizeExternalProperty(alice,"TeamColor");
runtime.Update(.05f);
runtime.SynchronizeExternalProperty(alice,"Team");
runtime.Update(.05f);
Run("game.Players.LocalPlayer:SetProperty('Team',nil)");
Run("game.Players.Bob.Team=game.Teams.Red");
runtime.RemoveExternalSubtree(bob);
runtime.RemoveExternalSubtree(bob);
runtime.Update(.05f);
var newcomer = new SceneNode { Type = "Player", Name = "Newcomer", Team = blue.Id };
scene.Players.Children.Add(newcomer);
runtime.RegisterExternalSubtree(newcomer);
runtime.RegisterExternalSubtree(newcomer);
runtime.Update(.05f);
runtime.RemoveExternalSubtree(newcomer);
runtime.Update(.05f);
Run("game.Players.LocalPlayer:SetProperty('Team',game.Teams.Green)");
Run("local s=require(game.ReplicatedStorage.TeamState); game.Teams.Green:Destroy(); assert(not s.connections.GreenAdded.Connected and not s.connections.GreenRemoved.Connected and s.greenSignal:Connect(function() print('STALE_GREEN') end)==nil); assert(game.Players.LocalPlayer.Team==nil)");
Run("game.ServerScriptService.TeamObserver:SetProperty('Enabled',false); local s=require(game.ReplicatedStorage.TeamState); for _,connection in pairs(s.connections) do assert(not connection.Connected) end;print('OWNER_CLEARED')");
alice.Team=red.Id;
runtime.SynchronizeExternalProperty(alice,"Team");
runtime.Update(.05f);
string[] expected = [
    "TEAM_READY","RedRemoved\tLocalPlayer","BlueAdded\tLocalPlayer",
    "BlueRemoved\tLocalPlayer","RedAdded\tLocalPlayer",
    "RedRemoved\tLocalPlayer","BlueAdded\tLocalPlayer","BlueRemoved\tLocalPlayer",
    "RedAdded\tBob","RedRemoved\tBob","BlueAdded\tNewcomer","BlueRemoved\tNewcomer",
    "GreenAdded\tLocalPlayer","OWNER_CLEARED"
];
var actual = logs.Where(s=>!s.EndsWith(" finished.",StringComparison.Ordinal)).ToArray();
if (!actual.SequenceEqual(expected)) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("TEAM_MEMBERSHIP_SIGNALS_OK");

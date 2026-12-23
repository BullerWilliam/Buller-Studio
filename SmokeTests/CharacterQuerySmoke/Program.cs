using BullerStudio.Models;
using BullerStudio.Services;
var scene=new GameProject();
var character=new SceneNode{Type="Model",Name="CharacterProbe"};
var humanoid=new SceneNode{Type="Humanoid",Name="Humanoid"};
var head=new SceneNode{Type="Part",Name="Head",Position=[3,4,0]};
var root=new SceneNode{Type="MeshPart",Name="HumanoidRootPart"};
character.Children.AddRange([humanoid,head,root]);
var seat=new SceneNode{Type="VehicleSeat",Name="SeatProbe",Occupant=humanoid.Id};
scene.Workspace.Children.AddRange([character,seat]);
scene.Players.Children.Add(new SceneNode{Type="Player",Name="ProbePlayer",Character=character.Id});
var lua=new GameScript { Source="""
local player=game.Players:FindFirstChild("ProbePlayer")
local m=workspace:FindFirstChild("CharacterProbe")
local h=m:FindFirstChild("Humanoid")
local head=m:FindFirstChild("Head")
local root=m:FindFirstChild("HumanoidRootPart")
assert(h.RootPart==root and h:GetProperty("RootPart")==root)
assert(h.SeatPart==workspace:FindFirstChild("SeatProbe"))
assert(player:DistanceFromCharacter(Vector3.new(0,0,0))==5)
head.Position=Vector3.new(0,0,12)
assert(player:DistanceFromCharacter(Vector3.new(0,0,0))==12)
local ok=pcall(function() h.RootPart=head end)
assert(not ok and h.RootPart==root)
root:Destroy()
assert(h.RootPart==nil)
workspace:FindFirstChild("SeatProbe"):Destroy()
assert(h.SeatPart==nil)
player:SetProperty("Character",nil)
assert(player:DistanceFromCharacter(Vector3.new(0,0,0))==0)
print("CHARACTER_QUERY_OK")
"""}; scene.Scripts.Add(lua);
var logs=new List<string>();
new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.Contains("CHARACTER_QUERY_OK"))throw new Exception(string.Join(Environment.NewLine,logs));

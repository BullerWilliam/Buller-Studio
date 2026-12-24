using BullerStudio.Models;
using BullerStudio.Services;

var project = new GameProject();
var one = new SceneNode { Type = "Model", Name = "One" };
var two = new SceneNode { Type = "Actor", Name = "Two" };
var player = new SceneNode { Type = "Player", Name = "LocalPlayer", Character = one.Id };
player.Children.Add(new SceneNode { Type = "Folder", Name = "Character" });
project.Workspace.Children.AddRange([one,two]);
project.Players.Children.Add(player);
var script = new GameScript { Source = """
local p=game.Players.LocalPlayer
local one=workspace.One
local two=workspace.Two
assert(p.Character==one and game.Players:GetPlayerFromCharacter(one)==p)
local seen={}
p.CharacterRemoving:Connect(function(c) table.insert(seen,"remove "..c.Name) end)
p.CharacterAdded:Connect(function(c) table.insert(seen,"add "..c.Name) end)
local changed=0
p:GetPropertyChangedSignal("Character"):Connect(function() changed=changed+1 end)
p.Character=two
assert(p.Character==two and p:GetProperty("Character")==two)
assert(game.Players:GetPlayerFromCharacter(one)==nil and game.Players:GetPlayerFromCharacter(two)==p)
p.Character=two
assert(not pcall(function() p.Character={Id=one.Id} end))
assert(not pcall(function() p.Character=workspace end))
assert(p.Character==two and game.Players:GetPlayerFromCharacter({Id=two.Id})==nil)
task.wait()
assert(#seen==2 and seen[1]=="remove One" and seen[2]=="add Two" and changed==1)
print("CHARACTER_ASSIGNMENT_OK")
task.wait(0.1)
local three=workspace.Three
assert(p.Character==three and game.Players:GetPlayerFromCharacter(two)==nil and game.Players:GetPlayerFromCharacter(three)==p)
assert(#seen==4 and seen[3]=="remove Two" and seen[4]=="add Three" and changed==2)
three:Destroy()
assert(p.Character==nil and game.Players:GetPlayerFromCharacter(three)==nil)
assert(not pcall(function() p.Character=three end))
task.wait()
assert(#seen==5 and seen[5]=="remove Three" and changed==3)
assert(p:FindFirstChild("Character")~=nil)
print("CHARACTER_LIFECYCLE_OK")
""" };
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
runtime.Update(.025f);
if (!logs.Contains("CHARACTER_ASSIGNMENT_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
var three = new SceneNode { Type = "Model", Name = "Three" };
project.Workspace.Children.Add(three);
runtime.RegisterExternalSubtree(three);
runtime.SetExternalPlayerCharacter(player,three);
runtime.SetExternalPlayerCharacter(player,three);
for(int i=0;i<20;i++) runtime.Update(.025f);
if (!logs.Contains("CHARACTER_LIFECYCLE_OK") || player.Character!="") throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("CHARACTER_ASSIGNMENT_OK");
Console.WriteLine("CHARACTER_LIFECYCLE_OK");

using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
scene.Workspace.AutoManageCharacter=false;
var character=new SceneNode { Type="Model", Name="Character" };
var other=new SceneNode { Type="Model", Name="Other" };
var player=new SceneNode { Type="Player", Name="LocalPlayer", Character=character.Id };
var backpack=new SceneNode { Type="Backpack", Name="Backpack" };
var tool=new SceneNode { Type="Tool", Name="Tool" };
backpack.Children.Add(tool);
player.Children.Add(backpack);
scene.Players.Children.Add(player);
var client=new SceneNode { Type="Script", Name="ToolListener", RunContext="Client" };
var remotePlayer=new SceneNode { Type="Player", Name="OtherPlayer", Character=other.Id };
scene.Players.Children.Add(remotePlayer);
var initial=new SceneNode { Type="Tool", Name="Initial" };
var folder=new SceneNode { Type="Folder", Name="Nested" };
character.Children.AddRange([initial,folder]);
var module=new SceneNode { Type="ModuleScript", Name="State" };
scene.ReplicatedStorage.Children.Add(module);
scene.Scripts.Add(new GameScript { Id=module.Id, Name=module.Name, Source="return {}" });
scene.Workspace.Children.AddRange([character,other,client]);
var lua=new GameScript { Id=client.Id, Name=client.Name, Source="""
local c=game:GetService("ContextActionService")
assert(typeof(c.LocalToolEquipped)=="RBXScriptSignal","LocalToolEquipped missing")
assert(typeof(c.LocalToolUnequipped)=="RBXScriptSignal","LocalToolUnequipped missing")
local state=require(game.ReplicatedStorage.State)
local tool=game.Players.LocalPlayer.Backpack.Tool
state.tool=tool
local stale
state.eq=c.LocalToolEquipped:Connect(function(...)
    assert(select("#",...)==1)
    local t=...
    assert(t.ClassName=="Tool")
    if t.Name=="Tool" then assert(t==tool) end
    assert(t.Parent==game.Players.LocalPlayer.Character)
    print("EQUIP "..t.Name)
    if stale then stale:Disconnect() end
end)
stale=c.LocalToolEquipped:Connect(function() error("STALE") end)
state.un=c.LocalToolUnequipped:Connect(function(...)
    assert(select("#",...)==1)
    local t=...
    if t.Name=="Tool" then assert(t==tool) end
    assert(t.Parent~=game.Players.LocalPlayer.Character)
    print("UNEQUIP "..t.Name)
end)
assert(typeof(state.eq)=="RBXScriptConnection" and state.eq.Connected and state.un.Connected)
print("CLIENT_READY")
""" };
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene,output:logs.Add);
runtime.Run(lua.Id);
if(!logs.SequenceEqual(["CLIENT_READY",$"{lua.Name} finished."])) throw new Exception(string.Join(" | ",logs));
var server=new SceneNode { Type="Script", Name="Server" };
scene.ServerScriptService.Children.Add(server);
runtime.RegisterExternalSubtree(server);
var serverScript=new GameScript { Id=server.Id, Name=server.Name, Source="""
local c=game:GetService("ContextActionService")
assert(c.LocalToolEquipped:Connect(function() error("SERVER_WRONG") end)==nil)
print("SERVER_READY")
""" };
scene.Scripts.Add(serverScript);
runtime.Run(serverScript.Id);
void Step() => runtime.Update(.02f);
void Check(params string[] expected)
{
    var seen=logs.Where(l=>l.StartsWith("EQUIP ")||l.StartsWith("UNEQUIP ")).ToArray();
    if(!seen.SequenceEqual(expected)||logs.Any(l=>l.Contains("STALE")||l.Contains("SERVER_WRONG")||l.Contains("assertion failed"))) throw new Exception(string.Join(" | ",logs));
}
void Move(SceneNode item,SceneNode parent)
{
    if(!runtime.SetParent(item,parent)) throw new Exception("host parent failed "+item.Name+" -> "+parent.Name);
    Step();
}
Step(); Check();
Move(tool,other); Check();
Move(tool,folder); Check();
Move(tool,character); Check("EQUIP Tool");
Move(tool,character); runtime.InvokeToolEquipped(tool.Id,true); Step(); Check("EQUIP Tool");
Move(tool,backpack); Check("EQUIP Tool","UNEQUIP Tool");
var nonTool=new SceneNode { Type="Folder", Name="Folder" };
character.Children.Add(nonTool); runtime.RegisterExternalSubtree(nonTool); Step(); Check("EQUIP Tool","UNEQUIP Tool");
var external=new SceneNode { Type="Tool", Name="External" };
character.Children.Add(external);runtime.RegisterExternalSubtree(external);Step();Check("EQUIP Tool","UNEQUIP Tool","EQUIP External");
runtime.RemoveExternalSubtree(external);Step();Check("EQUIP Tool","UNEQUIP Tool","EQUIP External","UNEQUIP External");
var newCharacter=new SceneNode { Type="Model", Name="NewCharacter" };
scene.Workspace.Children.Add(newCharacter);runtime.RegisterExternalSubtree(newCharacter);runtime.SetExternalPlayerCharacter(player,newCharacter);Step();
Check("EQUIP Tool","UNEQUIP Tool","EQUIP External","UNEQUIP External");
Move(tool,character); Check("EQUIP Tool","UNEQUIP Tool","EQUIP External","UNEQUIP External");
Move(tool,newCharacter); Check("EQUIP Tool","UNEQUIP Tool","EQUIP External","UNEQUIP External","EQUIP Tool");
var mover=new GameScript { Source="""
local state=require(game.ReplicatedStorage.State)
state.tool.Parent=game.Players.LocalPlayer.Backpack
print("SCRIPT_MOVE_OK")
""" };
scene.Scripts.Add(mover);runtime.Run(mover.Id);Step();Check("EQUIP Tool","UNEQUIP Tool","EQUIP External","UNEQUIP External","EQUIP Tool","UNEQUIP Tool");
var scriptTool=new GameScript { Source="""
local state=require(game.ReplicatedStorage.State)
local t=Instance.new("Tool",game.Players.LocalPlayer.Character)
t.Name="ScriptMade"
state.created=t
print("SCRIPT_NEW_OK")
""" };
scene.Scripts.Add(scriptTool);runtime.Run(scriptTool.Id);Step();
Check("EQUIP Tool","UNEQUIP Tool","EQUIP External","UNEQUIP External","EQUIP Tool","UNEQUIP Tool","EQUIP ScriptMade");
var scriptDestroy=new GameScript { Source="""
require(game.ReplicatedStorage.State).created:Destroy()
print("SCRIPT_DESTROY_OK")
""" };
scene.Scripts.Add(scriptDestroy);runtime.Run(scriptDestroy.Id);Step();
Check("EQUIP Tool","UNEQUIP Tool","EQUIP External","UNEQUIP External","EQUIP Tool","UNEQUIP Tool","EQUIP ScriptMade","UNEQUIP ScriptMade");
var disconnect=new GameScript { Source="""
local state=require(game.ReplicatedStorage.State)
state.eq:Disconnect()
assert(not state.eq.Connected and state.un.Connected)
print("DISCONNECT_OK")
""" };
scene.Scripts.Add(disconnect);runtime.Run(disconnect.Id);Move(tool,newCharacter);Check("EQUIP Tool","UNEQUIP Tool","EQUIP External","UNEQUIP External","EQUIP Tool","UNEQUIP Tool","EQUIP ScriptMade","UNEQUIP ScriptMade");
runtime.RemoveExternalSubtree(client);Step();
Move(tool,backpack);Check("EQUIP Tool","UNEQUIP Tool","EQUIP External","UNEQUIP External","EQUIP Tool","UNEQUIP Tool","EQUIP ScriptMade","UNEQUIP ScriptMade");
var ownerCheck=new GameScript { Source="""
assert(not require(game.ReplicatedStorage.State).un.Connected)
print("OWNER_CLEANUP_OK")
""" };
scene.Scripts.Add(ownerCheck);runtime.Run(ownerCheck.Id);
if(!logs.Contains("OWNER_CLEANUP_OK")||!logs.Contains("SCRIPT_MOVE_OK")||!logs.Contains("DISCONNECT_OK")||!logs.Contains("SERVER_READY")||!logs.Contains("SCRIPT_NEW_OK")||!logs.Contains("SCRIPT_DESTROY_OK"))throw new Exception(string.Join(" | ",logs));
Console.WriteLine("LOCAL_CONTEXT_TOOL_SIGNALS_OK");

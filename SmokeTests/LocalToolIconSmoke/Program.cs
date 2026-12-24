using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;
var scene=new GameProject();
scene.Workspace.AutoManageCharacter=false;
var character=new SceneNode { Type="Model", Name="Character" };
var other=new SceneNode { Type="Model", Name="Other" };
var player=new SceneNode { Type="Player", Name="LocalPlayer", Character=character.Id };
var remote=new SceneNode { Type="Player", Name="OtherPlayer", Character=other.Id };
var backpack=new SceneNode { Type="Backpack", Name="Backpack" };
var tool=new SceneNode { Type="Tool", Name="Tool", Texture="rbxassetid://12345" };
var collision=new SceneNode { Type="Folder", Name="TextureId" };
tool.Children.Add(collision);
var second=new SceneNode { Type="Tool", Name="Second", Texture="rbxassetid://99999" };
var nested=new SceneNode { Type="Folder", Name="Nested" };
var hidden=new SceneNode { Type="Tool", Name="Hidden", Texture="rbxassetid://55555" };
nested.Children.Add(hidden);
character.Children.AddRange([tool,nested]);
backpack.Children.Add(second);
player.Children.Add(backpack);
scene.Players.Children.AddRange([player,remote]);
var client=new SceneNode { Type="Script", Name="ToolIcon", RunContext="Client" };
scene.Workspace.Children.AddRange([character,other,client]);
var lua=new GameScript { Id=client.Id, Name=client.Name };
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene,output:logs.Add);
void Run(string source,string expected)
{
    lua.Source=source;
    var prior=logs.Count;
    runtime.Run(lua.Id);
    if(!logs.Skip(prior).SequenceEqual([expected,$"{lua.Name} finished."])) throw new Exception(string.Join(" | ",logs));
}
Run("""
local c=game:GetService("ContextActionService")
assert(type(c.GetCurrentLocalToolIcon)=="function","GetCurrentLocalToolIcon missing")
local t=workspace.Character.Tool
assert(t.TextureId=="rbxassetid://12345" and t:GetProperty("TextureId")==t.TextureId)
assert(t:FindFirstChild("TextureId").ClassName=="Folder")
t:FindFirstChild("TextureId"):Destroy()
assert(t.TextureId=="rbxassetid://12345")
assert(c:GetCurrentLocalToolIcon()==t.TextureId)
assert(not pcall(function() c:GetCurrentLocalToolIcon(1) end))
t.TextureId="rbxassetid://23456"
assert(c:GetCurrentLocalToolIcon()==t.TextureId)
print("ICON_INITIAL_OK")
""","ICON_INITIAL_OK");
if(tool.Texture!="rbxassetid://23456")throw new Exception("Lua TextureId did not update stored model");
Run("""
local c=game:GetService("ContextActionService")
local t=workspace.Character.Tool
assert(t:GetProperty("TextureId")=="rbxassetid://23456")
local changed=0
local conn=t:GetPropertyChangedSignal("TextureId"):Connect(function() changed=changed+1 end)
t:SetProperty("TextureId","rbxassetid://34567")
assert(changed==1)
conn:Disconnect()
t:SetProperty("TextureId",123)
assert(t.TextureId=="rbxassetid://34567" and c:GetCurrentLocalToolIcon()==t.TextureId)
local copy=t:Clone()
assert(copy.TextureId==t.TextureId)
copy:Destroy()
print("ICON_SET_AND_CLONE_OK")
""","ICON_SET_AND_CLONE_OK");
tool.Texture="rbxassetid://45678";
runtime.SynchronizeExternalProperty(tool,"TextureId");
Run("""
local c=game:GetService("ContextActionService")
assert(c:GetCurrentLocalToolIcon()=="rbxassetid://45678")
print("ICON_EXTERNAL_OK")
""","ICON_EXTERNAL_OK");
void Move(SceneNode item,SceneNode parent)
{
    if(!runtime.SetParent(item,parent))throw new Exception("host Tool parenting failed");
    runtime.Update(.02f);
}
Move(tool,backpack);
Run("""
assert(game:GetService("ContextActionService"):GetCurrentLocalToolIcon()==nil)
print("ICON_BACKPACK_NIL")
""","ICON_BACKPACK_NIL");
Move(tool,other);
runtime.InvokeToolEquipped(tool.Id,true);
Run("""
assert(game:GetService("ContextActionService"):GetCurrentLocalToolIcon()==nil)
print("ICON_OTHER_PLAYER_NIL")
""","ICON_OTHER_PLAYER_NIL");
Move(second,character);
Run("""
local c=game:GetService("ContextActionService")
assert(c:GetCurrentLocalToolIcon()=="rbxassetid://99999")
workspace.Character.Second.TextureId=""
assert(c:GetCurrentLocalToolIcon()=="")
print("ICON_SECOND_OK")
""","ICON_SECOND_OK");
Move(tool,character);
runtime.InvokeToolEquipped(tool.Id,true);
Run("""
assert(game:GetService("ContextActionService"):GetCurrentLocalToolIcon()=="rbxassetid://45678")
print("ICON_HOST_MARKED_OK")
""","ICON_HOST_MARKED_OK");
runtime.SetExternalPlayerCharacter(player,null);
Run("""
assert(game:GetService("ContextActionService"):GetCurrentLocalToolIcon()==nil)
print("ICON_NO_CHARACTER_NIL")
""","ICON_NO_CHARACTER_NIL");
runtime.SetExternalPlayerCharacter(player,other);
Move(tool,other);
Run("""
assert(game:GetService("ContextActionService"):GetCurrentLocalToolIcon()=="rbxassetid://45678")
print("ICON_NEW_CHARACTER_OK")
""","ICON_NEW_CHARACTER_OK");
var server=new GameScript { Source="""
assert(game:GetService("ContextActionService"):GetCurrentLocalToolIcon()==nil)
print("ICON_SERVER_NIL")
""" };
scene.Scripts.Add(server);runtime.Run(server.Id);
if(!logs.Contains("ICON_SERVER_NIL"))throw new Exception(string.Join(" | ",logs));
var folder=Path.Combine(Path.GetTempPath(),"buller-tool-icon-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(folder);
try
{
    scene.ProjectPath=folder;
    await GameProjectStore.SaveAsync(scene);
    var loaded=await GameProjectStore.LoadAsync(folder);
    var reloaded=GameProjectStore.Flatten(loaded.Workspace.Children).FirstOrDefault(n=>n.Id==tool.Id);
    if(reloaded?.Type!="Tool" || reloaded.Texture!="rbxassetid://45678")throw new Exception("TextureId persistence failed");
}
finally { Directory.Delete(folder,true); }
runtime.RemoveExternalSubtree(tool);
Run("""
assert(game:GetService("ContextActionService"):GetCurrentLocalToolIcon()==nil)
print("ICON_DESTROYED_NIL")
""","ICON_DESTROYED_NIL");
Console.WriteLine("LOCAL_TOOL_ICON_OK");

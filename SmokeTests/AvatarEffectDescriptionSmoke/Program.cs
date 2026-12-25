using System.IO;
using BullerStudio.Models; using BullerStudio.Services;
var project=new GameProject();var folderNode=new SceneNode{Type="Folder",Name="AvatarEffects"};var persisted=new SceneNode{Type="AvatarEffectDescription",Name="PersistedEffect",AvatarEffectAssetId=9007199254740991,AvatarEffectType="Spawn"};folderNode.Children.Add(persisted);project.Workspace.Children.Add(folderNode);
var script=new GameScript{Source="""
local folder=workspace.AvatarEffects
local a=Instance.new("AvatarEffectDescription")
a.Name="LuaCreatedEffect"
a.Parent=folder
assert(a.Parent==folder,"AvatarEffect parent rejected")
assert(a.AssetId==0 and a.EffectType==Enum.AvatarEffectType.None,"AvatarEffect defaults")
local changed=0;a:GetPropertyChangedSignal("AssetId"):Connect(function() changed=changed+1 end)
a.AssetId=9007199254740991
a.EffectType=Enum.AvatarEffectType.Spawn
assert(a:GetProperty("AssetId")==9007199254740991 and a:GetProperty("EffectType")==Enum.AvatarEffectType.Spawn)
a.AssetId=a.AssetId;task.wait(.01);assert(changed==1,"AssetId signal dedup")
assert(not pcall(function() a.AssetId=9007199254740992 end),"unsafe AssetId accepted")
assert(not pcall(function() a.EffectType="Bad" end),"invalid EffectType accepted")
local clone=a:Clone();assert(clone.AssetId==a.AssetId and clone.EffectType==a.EffectType,"AvatarEffect clone")
print("AVATAR_EFFECT_DESCRIPTION_OK")
"""};var destroyer=new GameScript{Source="""
local a=workspace.AvatarEffects.LuaCreatedEffect
a:Destroy()
assert(a.Parent==nil,"destroyed AvatarEffect still has Parent")
assert(not pcall(function() a.AssetId=3 end),"destroyed effect mutation accepted")
print("AVATAR_EFFECT_DESTROY_OK")
"""};project.Scripts.AddRange([script,destroyer]);var logs=new List<string>();var runtime=new LuaXRuntime(project,output:logs.Add);runtime.Run(script.Id);runtime.Update(.05f);if(!logs.Contains("AVATAR_EFFECT_DESCRIPTION_OK"))throw new Exception(string.Join("\n",logs));
var actual=GameProjectStore.Flatten(project).SingleOrDefault(n=>n.Name=="LuaCreatedEffect"&&n.Type=="AvatarEffectDescription"); if(actual is null||actual.AvatarEffectAssetId!=9007199254740991L||actual.AvatarEffectType!="Spawn")throw new Exception("Lua-created AvatarEffect missing from project tree");
var folder=Path.Combine(Path.GetTempPath(),"buller-avatar-effect-"+Guid.NewGuid().ToString("N"));project.ProjectPath=folder;
try { await GameProjectStore.SaveAsync(project); var loaded=await GameProjectStore.LoadAsync(folder); var saved=GameProjectStore.Flatten(loaded).SingleOrDefault(n=>n.Name=="LuaCreatedEffect"&&n.Type=="AvatarEffectDescription"); if(saved is null||saved.Name!="LuaCreatedEffect"||saved.AvatarEffectAssetId!=9007199254740991L||saved.AvatarEffectType!="Spawn")throw new Exception("Lua-created AvatarEffect persistence lost properties"); }
finally { if(Directory.Exists(folder))Directory.Delete(folder,true); }
runtime.Run(destroyer.Id);runtime.Update(.05f);if(!logs.Contains("AVATAR_EFFECT_DESTROY_OK"))throw new Exception(string.Join("\n",logs));if(GameProjectStore.Flatten(project).Any(n=>n.Name=="LuaCreatedEffect"))throw new Exception("Destroyed AvatarEffect remained in project tree");
Console.WriteLine("AVATAR_EFFECT_DESCRIPTION_OK");

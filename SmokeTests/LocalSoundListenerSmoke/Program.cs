using System.Numerics;
using BullerStudio.Models;
using BullerStudio.Services;
var scene=new GameProject();
var camera=new SceneNode { Type="Camera",Name="Camera",Position=[1,2,3] };
var client=new SceneNode { Type="Script",Name="Listener",RunContext="Client" };
var part=new SceneNode { Type="Part",Name="Target",Position=[10,20,30],Rotation=[0,0,0] };
var attachment=new SceneNode { Type="Attachment",Name="Attachment",Position=[1,2,3] };
part.Children.Add(attachment);
scene.Workspace.Children.AddRange([camera,client,part]);
var lua=new GameScript { Id=client.Id,Name=client.Name };
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
void Run(string source,string expected)
{
    lua.Source=source;
    var prior=logs.Count;
    runtime.Run(lua.Id);
    if(!logs.Skip(prior).SequenceEqual([expected,$"{lua.Name} finished."]))throw new Exception(string.Join(" | ",logs));
}
void Position(params float[] expected)
{
    var actual=runtime.GetLocalSoundListenerPosition();
    if(actual is null||actual.Length!=3||expected.Zip(actual,(a,b)=>Math.Abs(a-b)).Any(d=>d>.001))throw new Exception("listener position: "+string.Join(",",actual??[]));
}
Run("""
local s=game:GetService("SoundService")
assert(type(s.GetListener)=="function","GetListener missing")
assert(type(s.SetListener)=="function","SetListener missing")
local t,listener=s:GetListener()
assert(t==Enum.ListenerType.Camera and listener==nil and select("#",s:GetListener())==2)
assert(not pcall(function() s:GetListener(1) end))
print("LISTENER_INITIAL_OK")
""","LISTENER_INITIAL_OK");
Position(1,2,3);
var viewPosition=new Vector3(3,4,5);
runtime.SetLocalRenderedCameraPose(c=>ReferenceEquals(c,camera)?(viewPosition,Vector3.UnitZ,Vector3.UnitY):null);
Position(3,4,5);
viewPosition=new Vector3(4,5,6);
Position(4,5,6);
Run("""
local s=game:GetService("SoundService")
local target=CFrame.new(7,8,9)*CFrame.Angles(0,math.rad(90),0)
s:SetListener(Enum.ListenerType.CFrame,target)
local t,v=s:GetListener()
assert(t==Enum.ListenerType.CFrame and v==target)
assert(not pcall(function() s:SetListener(Enum.ListenerType.CFrame,Vector3.zero) end))
assert(not pcall(function() s:SetListener(Enum.ListenerType.Camera,workspace.Target) end))
assert(not pcall(function() s:SetListener("bad") end))
assert(not pcall(function() s:SetListener(Enum.ListenerType.ObjectPosition,workspace) end))
assert(not pcall(function() s:SetListener(Enum.ListenerType.ObjectCFrame,nil) end))
assert(select(2,s:GetListener())==target)
print("LISTENER_CFRAME_OK")
""","LISTENER_CFRAME_OK");
Position(7,8,9);
var sound=new SceneNode { Type="Sound",Volume=1,RollOffMode="Linear",RollOffMinDistance=0,RollOffMaxDistance=10 };
var source=new Vector3(7,8,9);
if(LocalSoundAttenuation.CalculateVolumeAtPosition(sound,source,runtime.GetLocalSoundListenerPosition(),1,1)!=1)throw new Exception("selected position not used for near volume");
Run("""
local s=game:GetService("SoundService")
s:SetListener(Enum.ListenerType.ObjectPosition,workspace.Target)
local t,v=s:GetListener()
assert(t==Enum.ListenerType.ObjectPosition and v==workspace.Target)
print("LISTENER_OBJECT_OK")
""","LISTENER_OBJECT_OK");
Position(10,20,30);
if(LocalSoundAttenuation.CalculateVolumeAtPosition(sound,source,runtime.GetLocalSoundListenerPosition(),1,1)!=0)throw new Exception("changed listener should be out of range");
part.Position=[1,2,3];runtime.SynchronizeExternalProperty(part,"Position");
Position(1,2,3);
Run("""
local s=game:GetService("SoundService")
s:SetListener(Enum.ListenerType.ObjectCFrame,workspace.Target.Attachment)
local t,v=s:GetListener()
assert(t==Enum.ListenerType.ObjectCFrame and v==workspace.Target.Attachment)
print("LISTENER_ATTACHMENT_OK")
""","LISTENER_ATTACHMENT_OK");
Position(2,4,6);
part.Position=[5,6,7];runtime.SynchronizeExternalProperty(part,"Position");
Position(6,8,10);
var folder=new SceneNode { Type="Folder",Name="Saved" };
scene.ReplicatedStorage.Children.Add(folder);runtime.RegisterExternalSubtree(folder);
if(!runtime.SetParent(part,folder))throw new Exception("detaching listener failed");
if(runtime.GetLocalSoundListenerPosition()!=null)throw new Exception("offworld attachment should have no listener position");
if(LocalSoundAttenuation.CalculateVolumeAtPosition(sound,source,null,1,1)!=0 || LocalSoundAttenuation.CalculateVolumeAtPosition(sound,null,null,1,1)!=1)
    throw new Exception("missing listener must mute spatial sound only");
if(!runtime.SetParent(part,scene.Workspace))throw new Exception("reattach listener failed");
Position(6,8,10);
runtime.RemoveExternalSubtree(attachment);
if(runtime.GetLocalSoundListenerPosition()!=null)throw new Exception("destroyed attachment still used");
Run("""
local s=game:GetService("SoundService")
local t,v=s:GetListener()
assert(t==Enum.ListenerType.ObjectCFrame and v==nil)
s:SetListener(Enum.ListenerType.Camera,nil)
assert(s:GetListener()==Enum.ListenerType.Camera and select(2,s:GetListener())==nil)
print("LISTENER_DESTROY_RESET_OK")
""","LISTENER_DESTROY_RESET_OK");
Position(4,5,6);
Run("""
game:GetService("SoundService"):SetListener(Enum.ListenerType.CFrame,CFrame.new(12,13,14))
print("LISTENER_BEFORE_RUNALL_OK")
""","LISTENER_BEFORE_RUNALL_OK");
Position(12,13,14);
lua.Source="""
assert(game:GetService("SoundService"):GetListener()==Enum.ListenerType.Camera)
print("LISTENER_RUNALL_OK")
""";
runtime.RunAll();
if(!logs.Contains("LISTENER_RUNALL_OK"))throw new Exception(string.Join(" | ",logs));
Position(4,5,6);
var server=new GameScript { Source="""
local s=game:GetService("SoundService")
assert(not pcall(function() s:GetListener() end))
assert(not pcall(function() s:SetListener(Enum.ListenerType.CFrame,CFrame.identity) end))
print("LISTENER_SERVER_REJECTED")
""" };
scene.Scripts.Add(server);runtime.Run(server.Id);
if(!logs.Contains("LISTENER_SERVER_REJECTED"))throw new Exception(string.Join(" | ",logs));
Console.WriteLine("LOCAL_SOUND_LISTENER_OK");

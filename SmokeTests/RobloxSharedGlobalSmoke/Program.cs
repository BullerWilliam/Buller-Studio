using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var module = new SceneNode { Type="ModuleScript",Name="SharedModule" }; scene.ReplicatedStorage.Children.Add(module);
scene.Scripts.Add(new GameScript { Id=module.Id,Name=module.Name,Source="return function() return shared end" });
var writer=new GameScript { Name="SharedWriter",Source="""
assert(type(shared)=='table','shared global absent')
assert(shared~=_G and typeof(shared)~='SharedTable')
assert(shared.marker==nil)
shared.marker={n=1}; shared.fn=function(n) return n+1 end; shared.st=SharedTable.new({foo=3})
shared.marker.self=shared.marker
assert(require(game.ReplicatedStorage.SharedModule)()==shared)
_G.separateMarker=7
privateMarker=99
print('SHARED_WRITER_OK')
""" };scene.Scripts.Add(writer);
var reader=new GameScript {Name="SharedReader",Source="""
assert(shared.marker.n==1 and shared.marker.self==shared.marker and shared.fn(4)==5)
assert(privateMarker==nil and _G.separateMarker==7 and typeof(shared.st)=="SharedTable" and shared.st.foo==3)
local original=shared
shared.marker.n=2
shared={localOnly=true}
assert(shared~=original and shared.localOnly and original.marker.n==2)
print('SHARED_READER_OK')
"""};scene.Scripts.Add(reader);
var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);
runtime.Run(writer.Id);runtime.Run(reader.Id);
if(!logs.Contains("SHARED_WRITER_OK")||!logs.Contains("SHARED_READER_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
var check=new GameScript{Name="SharedCheck",Source="assert(shared.marker.n==2 and shared.localOnly==nil); print('SHARED_CHECK_OK')"};scene.Scripts.Add(check);runtime.Run(check.Id);
if(!logs.Contains("SHARED_CHECK_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
var otherScene=new GameProject();var other=new GameScript{Name="IndependentShared",Source="assert(type(shared)=='table' and next(shared)==nil); shared.marker='other'; print('SHARED_INDEPENDENT_OK')"};otherScene.Scripts.Add(other);
new LuaXRuntime(otherScene,output:logs.Add).Run(other.Id);
if(!logs.Contains("SHARED_INDEPENDENT_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
runtime.Run(check.Id);
if(logs.Count(x=>x=="SHARED_CHECK_OK")!=2)throw new Exception(string.Join(Environment.NewLine,logs));
scene.Scripts.Remove(reader);scene.Scripts.Remove(check);
writer.Source="assert(type(shared)=='table' and next(shared)==nil and _G.separateMarker==7); assert(require(game.ReplicatedStorage.SharedModule)()==shared); shared.marker='fresh'; print('SHARED_RESET_OK')";
runtime.RunAll();
if(!logs.Contains("SHARED_RESET_OK")||logs.Any(x=>x.StartsWith("SharedWriter:")||x.StartsWith("SharedReader:")||x.StartsWith("SharedCheck:")))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("ROBLOX_SHARED_GLOBAL_OK");

using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
local s=game:GetService("SerializationService")
assert(s==game.SerializationService and s==game:FindService("SerializationService"))
assert(s:IsA("Instance") and s:IsA("Object") and typeof(s)=="SerializationService")
assert(game:FindFirstChild("SerializationService")==s)
assert(Instance.new("SerializationService")==nil)
local value={name="a"..string.char(0).."b",n=3.25,ok=true,no=false,raw=buffer.fromstring("A"..string.char(0).."B"),nested={[-2]=17,[2.5]="x",[1]="a"}}
local data=s:SerializeValue(value,Enum.SerializationFormat.Binary)
assert(typeof(data)=="buffer")
local out=s:DeserializeValue(data)
assert(out.name==value.name and out.n==3.25 and out.ok==true and out.no==false)
assert(buffer.tostring(out.raw)==buffer.tostring(value.raw))
assert(out.nested[-2]==17 and out.nested[2.5]=="x" and out.nested[1]=="a")
out.nested[1]="changed"; assert(value.nested[1]=="a")
assert(s:DeserializeValue(s:SerializeValue(false))==false)
assert(s:DeserializeValue(s:SerializeValue({})).Name==nil)
local cycle={}; cycle.self=cycle
for _,v in ipairs({cycle,function()end,workspace,Vector3.new(0,0,0),0/0,math.huge}) do
    assert(not pcall(function() s:SerializeValue(v) end),"unsupported accepted")
end
assert(not pcall(function() s:SerializeValue(nil) end))
assert(not pcall(function() s:SerializeValue(false,"JSON") end))
assert(not pcall(function() s:DeserializeValue(buffer.fromstring("broken")) end))
local duplicate="BSV1"..string.char(5,2,0,0,0,3,1,0,0,0,97,1,3,1,0,0,0,97,0)
assert(not pcall(function() s:DeserializeValue(buffer.fromstring(duplicate)) end))
local badText="BSV1"..string.char(3,1,0,0,0,255)
assert(not pcall(function() s:DeserializeValue(buffer.fromstring(badText)) end))

local raw=buffer.tostring(data)
assert(not pcall(function() s:DeserializeValue(buffer.fromstring(raw..string.char(0))) end))
assert(not pcall(function() s:DeserializeValue(buffer.fromstring(string.sub(raw,1,#raw-1))) end))
local nested={}; local current=nested;for i=1,101 do current.child={};current=current.child end
assert(not pcall(function() s:SerializeValue(nested) end))
assert(not pcall(function() s:SerializeValue(buffer.create(1048576)) end))
assert(s.SerializeInstancesAsync==nil and s.DeserializeInstancesAsync==nil)
print("LOCAL_SERIALIZATION_SERVICE_OK")
""" };
scene.Scripts.Add(lua);
var logs = new List<string>();
var runtime = new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (!logs.Contains("LOCAL_SERIALIZATION_SERVICE_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_SERIALIZATION_SERVICE_OK");

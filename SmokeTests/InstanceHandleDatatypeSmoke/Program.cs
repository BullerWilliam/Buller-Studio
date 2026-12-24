using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    assert(type(InstanceHandle)=="table","InstanceHandle absent")
    local empty=InstanceHandle.new(nil)
    local empty2=InstanceHandle.new()
    assert(typeof(empty)=="InstanceHandle" and empty==empty2 and not rawequal(empty,empty2))
    assert(empty:Get()==nil and empty:Wait()==nil and empty:Wait(1)==nil)
    local target=Instance.new("Part")
    target.Name="LocalTarget"
    local a,b=InstanceHandle.new(target),InstanceHandle.new(target)
    local other=Instance.new("Part")
    local c=InstanceHandle.new(other)
    assert(a==b and a~=c and a~=empty and not rawequal(a,b))
    assert(a:Get()==target and a:Wait()==target and a:Wait(1)==target)
    assert(InstanceHandle.new(workspace):Get()==workspace and InstanceHandle.new(game):Get()==game)
    assert(InstanceHandle.new(game:GetService("RunService")):Get()==game:GetService("RunService"))
    assert(not pcall(InstanceHandle.new,{Name="Fake",Id=target.Id}) and not pcall(InstanceHandle.new,"x"))
    assert(not pcall(a.Get,{}) and not pcall(a.Wait,a,0) and not pcall(a.Wait,a,-1) and not pcall(a.Wait,a,"1"))
    assert(not pcall(rawset,a,"Get",function() end) and not pcall(setmetatable,a,{}))
    target.Parent=workspace
    assert(a:Get()==target)
    target.Parent=nil
    assert(a:Get()==target,"unparented local live target")
    target:Destroy()
    assert(a:Get()==nil and b:Get()==nil and a==b and a~=empty and a~=c)
    other:Destroy()
    assert(c:Get()==nil and a~=c)
    local replacement=Instance.new("Part",workspace)
    replacement.Name="LocalTarget"
    assert(InstanceHandle.new(replacement)~=a and a:Get()==nil)
    print("INSTANCE_HANDLE_PREWAIT_OK")
    assert(a:Wait(0.10)==nil)
    print("INSTANCE_HANDLE_WAIT_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (!logs.Contains("INSTANCE_HANDLE_PREWAIT_OK") || logs.Contains("INSTANCE_HANDLE_WAIT_OK"))
    throw new Exception(string.Join(Environment.NewLine,logs));
runtime.Update(.05f);
if (logs.Contains("INSTANCE_HANDLE_WAIT_OK")) throw new Exception("wait returned early");
runtime.Update(.05f);
if (!logs.Contains("INSTANCE_HANDLE_WAIT_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("INSTANCE_HANDLE_DATATYPE_OK");

using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
void Run(LuaXRuntime target,GameProject project,string name,string source)
{
    var lua=new GameScript {Name=name,Source=source};
    project.Scripts.Add(lua);
    target.Run(lua.Id);
}
Run(runtime,scene,"Writer","""
    local service=game:FindService("SharedTableRegistry")
    assert(service~=nil,"SharedTableRegistry absent")
    assert(service==game:GetService("SharedTableRegistry") and service==game.SharedTableRegistry)
    assert(game:FindFirstChildOfClass("SharedTableRegistry")==service and game:IsAncestorOf(service))
    assert(typeof(service)=="SharedTableRegistry" and service.Name=="SharedTableRegistry" and service.ClassName=="SharedTableRegistry")
    assert(service:IsA("Instance") and service:IsA("SharedTableRegistry") and not service:IsA("Part"))
    local a=service:GetSharedTable("name")
    assert(typeof(a)=="SharedTable" and SharedTable.size(a)==0 and a==service:GetSharedTable("name"))
    a.count=8
    local supplied=SharedTable.new({count=13})
    service:SetSharedTable("supplied",supplied)
    assert(service:GetSharedTable("supplied")==supplied)
    supplied.count=14
    assert(service:GetSharedTable("supplied").count==14)
    assert(service:GetSharedTable("Name")~=a and service:GetSharedTable(" name ")~=a)
    assert(not pcall(service.SetSharedTable,service,"supplied",{}) and service:GetSharedTable("supplied")==supplied)
    assert(not pcall(service.GetSharedTable,service,42) and not pcall(service.SetSharedTable,service,{},supplied))
    print("SHARED_REGISTRY_WRITER_OK")
    """);
Run(runtime,scene,"Reader","""
    local service=game:GetService("SharedTableRegistry")
    local a=service:GetSharedTable("name")
    assert(a.count==8 and service:GetSharedTable("supplied").count==14)
    service:SetSharedTable("name",nil)
    local blank=service:GetSharedTable("name")
    assert(blank~=a and SharedTable.size(blank)==0 and a.count==8)
    local frozen=SharedTable.cloneAndFreeze(a)
    service:SetSharedTable("name",frozen)
    assert(service:GetSharedTable("name")==frozen and SharedTable.isFrozen(service:GetSharedTable("name")))
    service:SetSharedTable("name",nil)
    assert(service:GetSharedTable("name")~=frozen)
    print("SHARED_REGISTRY_READER_OK")
    """);
var separateScene=new GameProject();
var otherRuntime=new LuaXRuntime(separateScene,output:logs.Add);
Run(otherRuntime,separateScene,"OtherRuntime","""
    local service=game:GetService("SharedTableRegistry")
    assert(SharedTable.size(service:GetSharedTable("supplied"))==0)
    service:GetSharedTable("supplied").other=true
    print("SHARED_REGISTRY_ISOLATED_OK")
    """);
Run(runtime,scene,"Original","""
    local service=game:GetService("SharedTableRegistry")
    assert(service:GetSharedTable("supplied").count==14 and service:GetSharedTable("supplied").other==nil)
    local held=service:GetSharedTable("supplied")
    for i=1,1020 do service:SetSharedTable("cap"..i,held) end
    assert(not pcall(service.GetSharedTable,service,"overflow") and not pcall(service.SetSharedTable,service,"overflow",held))
    service:SetSharedTable("cap1",nil)
    assert(typeof(service:GetSharedTable("overflow"))=="SharedTable")
    assert(not pcall(service.GetSharedTable,service,string.rep("x",1025)))
    print("SHARED_REGISTRY_ORIGINAL_OK")
    """);
foreach(var marker in new[]{"SHARED_REGISTRY_WRITER_OK","SHARED_REGISTRY_READER_OK","SHARED_REGISTRY_ISOLATED_OK","SHARED_REGISTRY_ORIGINAL_OK"})
    if(!logs.Contains(marker)) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_SHARED_TABLE_REGISTRY_OK");

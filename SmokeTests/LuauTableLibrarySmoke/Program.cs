using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    assert(type(table.create)=="function" and type(table.find)=="function" and type(table.clone)=="function" and type(table.clear)=="function","missing table library")
    local nested={x=1}
    local a=table.create(3,nested)
    assert(#a==3 and a[1]==nested and a[1]==a[3])
    assert(next(table.create(5))==nil and next(table.create(0,1))==nil)
    local f=table.create("3",false)
    assert(#f==3 and f[1]==false and f[3]==false)
    assert(not pcall(table.create,-1) and not pcall(table.create,math.huge,1) and not pcall(table.create,"bad",1))
    local data={11,12,11, [5]=11}
    assert(table.find(data,11)==1 and table.find(data,11,2)==3 and table.find(data,11,4)==nil)
    assert(table.find(data,99)==nil and table.find(data,nil)==nil)
    assert(table.find({Vector3.new(1,2,3)},Vector3.new(1,2,3))==1)
    assert(table.find({false,false},false,2)==2)
    assert(not pcall(table.find,"abc",1) and not pcall(table.find,data,11,0))
    local sentinel={}
    local calls=0
    local mt={__index=function() calls=calls+1; return 123 end,__newindex=function() calls=calls+1 end}
    local original=setmetatable({nested=nested,[sentinel]="key",[5]=false},mt)
    assert(table.find(original,123)==nil and calls==0)
    local copy=table.clone(original)
    assert(copy~=original and copy.nested==nested and copy[sentinel]=="key" and copy[5]==false)
    assert(getmetatable(copy)==mt and copy.missing==123 and calls==1)
    rawset(copy,"nested",nil)
    assert(original.nested==nested)
    assert(not pcall(table.clone,setmetatable({}, {__metatable="locked"})))
    local count=0
    for _ in pairs(original) do count=count+1 end
    assert(count==3)
    local alias=original
    assert(select("#",table.clear(original))==0)
    assert(alias==original and next(original)==nil and getmetatable(original)==mt and calls==1)
    table.clear(original)
    assert(not pcall(table.clone,1) and not pcall(table.clear,1))
    assert(not pcall(table.clone,Vector3.one) and not pcall(table.clear,workspace))
    assert(workspace.Name=="Workspace")
    print("LUAU_TABLE_LIBRARY_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_TABLE_LIBRARY_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_TABLE_LIBRARY_OK");

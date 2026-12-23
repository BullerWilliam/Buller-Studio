using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    assert(type(table.freeze)=="function" and type(table.isfrozen)=="function","table.freeze/isfrozen absent")
    local nested={name="a"}
    local mt={marker=true}
    local t=setmetatable({3,2,1,label=nested},mt)
    local alias=t
    local rs,sm,ins,rem,sort=rawset,setmetatable,table.insert,table.remove,table.sort
    assert(not table.isfrozen(t) and table.freeze(t)==t and table.isfrozen(alias),"in-place freeze")
    assert(getmetatable(t)==mt and not table.isfrozen(mt) and not table.isfrozen(nested),"shallow")
    mt.marker=false
    nested.name="b"
    assert(t.label.name=="b" and getmetatable(t).marker==false)
    assert(#t==3 and t[1]==3 and t[2]==2 and t[3]==1)
    local count=0
    for _ in pairs(t) do count=count+1 end
    assert(count==4,"iteration unaffected")
    assert(not pcall(function() t[1]=7 end) and not pcall(function() t[4]=8 end) and not pcall(function() t.label=nil end),"ordinary assignments")
    assert(not pcall(rs,t,1,7) and not pcall(rs,t,4,8) and not pcall(rs,t,"label",nil),"rawset alias")
    assert(not pcall(sm,t,{}) and not pcall(sm,t,nil),"setmetatable alias")
    assert(not pcall(ins,t,4) and not pcall(ins,t,1,7) and not pcall(rem,t) and not pcall(sort,t),"array mutators")
    assert(not pcall(table.clear,t) and not pcall(table.move,{9},1,1,1,t),"other mutators")
    assert(t[1]==3 and t[2]==2 and t[3]==1 and t[4]==nil and t.label==nested and getmetatable(t)==mt,"failed writes unchanged")
    local working=table.clone(t)
    assert(not table.isfrozen(working) and working.label==nested and working~=t and getmetatable(working)==mt,"mutable shallow clone")
    working[1]=10
    rs(working,2,11)
    assert(working[1]==10 and working[2]==11 and t[1]==3)
    local copy={}
    table.move(t,1,3,1,copy)
    assert(copy[1]==3 and copy[2]==2 and copy[3]==1)
    local locked=setmetatable({}, {__metatable=false})
    assert(not pcall(table.freeze,locked) and not table.isfrozen(locked))
    assert(not pcall(table.freeze,t) and not pcall(table.freeze,12) and not pcall(table.isfrozen,vector.zero) and not pcall(table.freeze,buffer.create(0)))
    local redirected={}
    local redirect=setmetatable({existing=1},{__newindex=redirected})
    assert(not pcall(table.freeze,redirect) and not table.isfrozen(redirect),"local rejects unsupported newindex forwarding")
    redirect.existing=2
    redirect.newField=8
    assert(redirect.existing==2 and redirected.newField==8 and rawget(redirect,"newField")==nil,"rejected freeze leaves normal forwarding")
    local normal={3,1}
    ins(normal,2)
    sort(normal)
    assert(rem(normal)==3 and normal[1]==1 and normal[2]==2)
    assert(not pcall(rs,vector.zero,"x",3),"existing vector rawset guard unaffected")
    local empty={}
    assert(table.freeze(empty)==empty and table.isfrozen(empty) and not pcall(function() empty.x=1 end))
    print("LUAU_TABLE_FREEZE_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
new LuaXRuntime(scene, output:logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_TABLE_FREEZE_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_TABLE_FREEZE_OK");

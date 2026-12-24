using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    assert(type(newproxy)=="function","newproxy absent")
    local a,b=newproxy(),newproxy(false)
    assert(type(a)=="userdata" and typeof(a)=="userdata" and type(b)=="userdata")
    assert(getmetatable(a)==nil and getmetatable(b)==nil and a~=b and rawequal(a,a) and not rawequal(a,b))
    assert(tostring(a)==tostring(a) and tostring(a)~=tostring(b),"opaque stable display identities")
    local keys={[a]="a",[b]="b"}
    assert(keys[a]=="a" and keys[b]=="b")
    assert(not pcall(rawset,a,"x",3) and not pcall(setmetatable,a,{}))
    assert(not pcall(function() return a.x end) and not pcall(function() a.x=1 end))
    assert(not pcall(newproxy,1) and not pcall(newproxy,{}) and not pcall(newproxy,a))
    local p,q=newproxy(true),newproxy(true)
    local mt,other=getmetatable(p),getmetatable(q)
    assert(type(mt)=="table" and mt~=other and next(mt)==nil)
    mt.__type="Instance"
    assert(type(p)=="userdata" and typeof(p)=="userdata","cannot spoof host type")
    mt.__index=function(self,key)
        assert(rawequal(self,p))
        return key.."!", "discard"
    end
    assert(p.hello=="hello!" and select("#",p.hello)==1)
    local backing=setmetatable({x=42},{__index=function(_,key) return key=="fallback" and 7 or nil end})
    mt.__index=backing
    assert(p.x==42 and p.fallback==7 and p.absent==nil)
    local wrote
    mt.__newindex=function(self,key,value)
        assert(rawequal(self,p) and key=="name")
        wrote=value
    end
    p.name="value"
    assert(wrote=="value")
    mt.__newindex=backing
    p.x=100
    assert(backing.x==100 and p.x==100)
    mt.__len=function(self) return 12 end
    mt.__tostring=function(self) return "proxy" end
    mt.__add=function(self,value) return value+5 end
    mt.__call=function(self,value) return value*2 end
    assert(#p==12 and tostring(p)=="proxy" and p+3==8 and p(4)==8)
    mt.__index=function() error("proxy-index-error") end
    local ok,err=pcall(function() return p.foo end)
    assert(not ok and string.find(err,"proxy-index-error",1,true))
    local equality=function(left,right) return true end
    mt.__eq=equality
    other.__eq=equality
    assert(p==q and not rawequal(p,q),"custom equality does not change raw identity")
    mt.__eq=nil
    other.__eq=nil
    mt.__index=p
    assert(not pcall(function() return p.loop end),"recursive proxy index rejected")
    mt.__metatable=false
    assert(getmetatable(p)==false)
    assert(not pcall(setmetatable,p,{}))
    local tableValue=setmetatable({},{__metatable="locked"})
    assert(getmetatable(tableValue)=="locked" and getmetatable(q)==other,"ordinary behavior preserved")
    print("LUAU_NEWPROXY_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (!logs.Contains("LUAU_NEWPROXY_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_NEWPROXY_OK");

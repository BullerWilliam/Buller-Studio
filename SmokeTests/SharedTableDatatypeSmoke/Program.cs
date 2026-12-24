using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    assert(type(SharedTable)=="table","SharedTable absent")
    local st=SharedTable.new()
    assert(typeof(st)=="SharedTable" and SharedTable.size(st)==0 and not SharedTable.isFrozen(st))
    st[0]="zero"; st[4294967295]="max"; st["0"]="text"; st.name=true; st.v=vector.create(1,2,3)
    assert(st[0]=="zero" and st[4294967295]=="max" and st["0"]=="text" and st.name and st.v==vector.create(1,2,3))
    assert(SharedTable.size(st)==5)
    assert(not pcall(function() st[4294967296]=1 end) and not pcall(function() st[-1]=1 end))
    assert(not pcall(function() st[1.1]=1 end) and not pcall(function() st[true]=1 end))
    assert(not pcall(function() st.foo=function() end end) and not pcall(function() st.foo={} end))
    assert(not pcall(function() st.foo=workspace end) and not pcall(rawset,st,"x",3))
    local seen={}
    for k,v in st do seen[k]=v end
    assert(seen[0]=="zero" and seen[4294967295]=="max" and seen["0"]=="text" and seen.name and seen.v==st.v)
    st.name=nil
    assert(SharedTable.size(st)==4 and st.name==nil)
    local inner={x=1}; local source={a=inner,b=inner,count=3}; source.self=source
    local graph=SharedTable.new(source)
    assert(graph.a==graph.b and graph.self==graph and graph.a.x==1)
    inner.x=50
    assert(graph.a.x==1)
    assert(SharedTable.increment(graph,"count",4)==3 and graph.count==7)
    assert(not pcall(SharedTable.increment,graph,"absent",3))
    SharedTable.update(graph,"count",function(value) return value+1 end)
    SharedTable.update(graph,"new",function(value) assert(value==nil);return true end)
    assert(graph.count==8 and graph.new)
    assert(not pcall(SharedTable.update,graph,"count",function(value) graph.count=100;return value end))
    assert(graph.count==8)
    assert(not pcall(SharedTable.update,graph,"count",function() error("test") end) and graph.count==8)
    assert(not pcall(SharedTable.update,graph,"count",function() return {} end) and graph.count==8)
    assert(not pcall(SharedTable.update,graph,"count",function() coroutine.yield("cannot yield") end),"yielding update rejected")
    assert(graph.count==8)
    SharedTable.update(graph,"new",function() return nil end)
    assert(graph.new==nil)
    local shallow=SharedTable.clone(graph,false)
    assert(shallow~=graph and shallow.a==graph.a and shallow.self==graph)
    local deep=SharedTable.clone(graph,true)
    assert(deep~=graph and deep.a~=graph.a and deep.a==deep.b and deep.self==deep)
    deep.a.x=99
    assert(graph.a.x==1)
    local frozen=SharedTable.cloneAndFreeze(graph,true)
    assert(SharedTable.isFrozen(frozen) and SharedTable.isFrozen(frozen.a) and frozen.self==frozen)
    assert(not pcall(function() frozen.count=9 end) and not pcall(SharedTable.clear,frozen))
    assert(not pcall(SharedTable.increment,frozen,"count",1) and not pcall(SharedTable.update,frozen,"count",function() return 0 end))
    local thaw=SharedTable.clone(frozen,true)
    assert(not SharedTable.isFrozen(thaw) and not SharedTable.isFrozen(thaw.a))
    local frozenShallow=SharedTable.cloneAndFreeze(graph)
    assert(SharedTable.isFrozen(frozenShallow) and not SharedTable.isFrozen(frozenShallow.a))
    SharedTable.clear(st)
    assert(SharedTable.size(st)==0 and st[0]==nil)
    assert(not pcall(SharedTable.new,{bad=function() end}) and not pcall(SharedTable.new,{[false]=1}))
    assert(not pcall(SharedTable.size,{}) and not pcall(SharedTable.clone,graph,1))
    local limit=SharedTable.new()
    for i=1,16384 do limit[i]=i end
    assert(not pcall(function() limit[16385]=1 end) and SharedTable.size(limit)==16384)
    limit[1]=0
    assert(limit[1]==0)
    local deeply={}
    local current=deeply
    for i=1,66 do current.child={}; current=current.child end
    assert(not pcall(SharedTable.new,deeply),"graph depth bounded")
    print("SHARED_TABLE_DATATYPE_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (!logs.Contains("SHARED_TABLE_DATATYPE_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("SHARED_TABLE_DATATYPE_OK");

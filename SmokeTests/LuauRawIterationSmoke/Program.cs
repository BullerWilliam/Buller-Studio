using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local calls=0
    local t=setmetatable({[1]=false,[3]='third',name='x'}, {
        __index=function() calls=calls+1; return 42 end,
        __pairs=function() calls=calls+1; error('pairs metamethod') end,
        __ipairs=function() calls=calls+1; error('ipairs metamethod') end,
        __len=function() calls=calls+1; return 55 end})
    local iterator,state,control=pairs(t)
    assert(type(iterator)=='function' and state==t and control==nil and select('#',pairs(t))==3,'pairs tuple')
    local visited={}
    for key,value in pairs(t) do visited[key]=value end
    assert(visited[1]==false and visited[3]=='third' and visited.name=='x' and calls==0,'pairs raw')
    iterator,state,control=ipairs(t)
    assert(type(iterator)=='function' and state==t and control==0 and select('#',ipairs(t))==3,'ipairs tuple')
    local k,v=iterator(state,control)
    assert(k==1 and v==false,'ipairs false')
    assert(select('#',iterator(state,1))==0,'ipairs end zero results')
    local count=0
    for key,value in ipairs(t) do assert(key==1 and value==false);count=count+1 end
    assert(count==1 and calls==0,'ipairs raw')
    assert(select('#',next({}))==1 and next({})==nil,'next end one nil')
    local state={a=1}
    assert(next(state,'a')==nil and select('#',next(state,'a'))==1,'next last one nil')
    local oldNext=next
    next=function() error('global next should not run') end
    for k,v in pairs(state) do assert(k=='a' and v==1) end
    next=oldNext
    assert(not pcall(pairs,vector.create(1,2,3)) and not pcall(ipairs,vector.zero),'vector guards')
    assert(not pcall(next,vector.zero) and not pcall(iterator,vector.zero,0),'held iterator vector guard')
    local f=table.freeze({1,2})
    local total=0
    for k,v in ipairs(f) do total=total+v end
    assert(total==3,'frozen raw iteration')
    local st=SharedTable.new({1,2})
    total=0
    for k,v in st do total=total+v end
    assert(total==3,'generalized SharedTable unaffected')
    print('LUAU_RAW_ITERATION_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_RAW_ITERATION_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("LUAU_RAW_ITERATION_OK");

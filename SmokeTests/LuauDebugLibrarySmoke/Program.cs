using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Name="DebugSmoke",Source="""
    assert(type(debug)=="table" and type(debug.info)=="function" and type(debug.traceback)=="function","debug library absent")
    local function outer()
        local function nested()
            local s,l,n=debug.info(1,"sln")
            assert(s=="DebugSmoke" and l==4 and n=="nested","current frame "..tostring(s).." "..tostring(l).." "..tostring(n))
            local parent=debug.info(2,"n")
            assert(parent=="outer","parent frame "..tostring(parent))
            local trace=debug.traceback("hello",1)
            assert(type(trace)=="string" and string.sub(trace,1,6)=="hello\n")
            assert(string.find(trace,"DebugSmoke",1,true) and string.find(trace,"nested",1,true) and string.find(trace,"outer",1,true),"trace frames")
            local shifted=debug.traceback(nil,2)
            assert(not string.find(shifted,"nested",1,true) and string.find(shifted,"outer",1,true),"trace level")
            assert(select("#",debug.info(1000,"sln"))==0,"missing stack frame")
            local cs,cl,cn=debug.info(0,"sln")
            assert(cs=="[C]" and cl==-1 and cn=="info","native current frame")
        end
        nested()
    end
    outer()
    local s,n,f=debug.info(outer,"snf")
    assert(s=="DebugSmoke" and n=="outer" and f==outer,"function metadata")
    assert(not pcall(debug.info,outer,"l"),"function declaration line unavailable")
    local anon=function() return 1 end
    assert(debug.info(anon,"n")=="" and debug.info(anon,"f")==anon)
    assert(debug.info(print,"s")=="[C]" and debug.info(print,"l")==-1)
    assert(debug.info(print,"f")==print)
    local function worker()
        coroutine.yield()
    end
    local thread=coroutine.create(worker)
    assert(coroutine.resume(thread))
    local trace=debug.traceback(thread,"other")
    assert(string.sub(trace,1,6)=="other\n" and string.find(trace,"worker",1,true),"suspended thread trace")
    assert(debug.info(thread,0,"n")=="worker","suspended thread frame name")
    local known,source=pcall(debug.info,thread,0,"s")
    assert(not known or source=="DebugSmoke","no fabricated suspended source")
    assert(coroutine.resume(thread) and coroutine.status(thread)=="dead")
    assert(select("#",debug.info(thread,0,"n"))==0)
    local pending=coroutine.create(worker)
    assert(select("#",debug.info(pending,0,"n"))==0 and type(debug.traceback(pending))=="string")

    assert(not pcall(debug.info,1,"f") and not pcall(debug.info,outer,"a"),"unsupported metadata explicit")
    assert(not pcall(debug.info,1,"nn") and not pcall(debug.info,1,"x") and not pcall(debug.info,-1,"s") and not pcall(debug.info,{}, "n"))
    assert(not pcall(debug.traceback,"x",-1) and not pcall(debug.traceback,{}))
    assert(debug.getregistry==nil and debug.getupvalue==nil and debug.setmetatable==nil,"no unsafe debug access")
    print("LUAU_DEBUG_LIBRARY_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
new LuaXRuntime(scene, output:logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_DEBUG_LIBRARY_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_DEBUG_LIBRARY_OK");

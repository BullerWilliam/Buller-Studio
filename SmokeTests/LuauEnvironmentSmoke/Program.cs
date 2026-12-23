using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var node=new SceneNode {Type="ModuleScript", Name="EnvModule"};
scene.ReplicatedStorage.Children.Add(node);
scene.Scripts.Add(new GameScript {Id=node.Id,Name=node.Name,Source="""
    local env=getfenv()
    env.moduleMarker="module"
    return {env=env, fn=function() return moduleMarker,getfenv(),script end}
    """});
var first=new GameScript {Name="EnvFirst",Source="""
    assert(type(getfenv)=="function","getfenv absent")
    local env=getfenv()
    assert(type(env)=="table" and env==getfenv(1) and env==getfenv(nil),"current env")
    assert(getmetatable(env)==false and not pcall(setmetatable,env,{}),"host fallback metatable protected")
    assert(env.game==game and env.print==print,"normal global resolution")
    env.marker=41
    assert(marker==41)
    local function f() return marker end
    local function constant() return 7 end
    assert(getfenv(f)==env and getfenv(constant)==env and f()==41,"explicit closure environment")
    marker=42
    assert(env.marker==42 and f()==42)
    local m=require(game.ReplicatedStorage.EnvModule)
    assert(m.env~=env and m.env.moduleMarker=="module" and env.moduleMarker==nil)
    local moduleValue,moduleEnv,moduleScript=m.fn()
    assert(moduleValue=="module" and moduleEnv==m.env and moduleScript==game.ReplicatedStorage.EnvModule,"module context")
    assert(getfenv(m.fn)==m.env and getmetatable(m.env)==false,"explicit cross-module closure environment")
    local co=coroutine.create(function() assert(getfenv()==env and marker==42) end)
    assert(coroutine.resume(co))
    assert(not pcall(getfenv,print) and not pcall(getfenv,type),"host builtin environments inaccessible")
    assert(not pcall(getfenv,0) and not pcall(getfenv,2) and not pcall(getfenv,-1) and not pcall(getfenv,{}),"unavailable numeric/invalid forms")
    print("LUAU_ENV_FIRST_OK")
    """};
var second=new GameScript {Name="EnvSecond",Source="""
    assert(marker==nil and getfenv().marker==nil,"script env isolation")
    local m=require(game.ReplicatedStorage.EnvModule)
    assert(getfenv(m.fn)==m.env and m.env.moduleMarker=="module")
    getfenv().marker=17
    assert(marker==17 and m.env.marker==nil)
    print("LUAU_ENV_SECOND_OK")
    """};
scene.Scripts.Add(first);
scene.Scripts.Add(second);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output:logs.Add);
runtime.Run(first.Id);
runtime.Run(second.Id);
if (!logs.Contains("LUAU_ENV_FIRST_OK") || !logs.Contains("LUAU_ENV_SECOND_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_ENVIRONMENT_OK");

using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
local g=game:GetService("GuiService")
assert(g.ReducedMotionEnabled==true,"missing host reduced-motion preference")
assert(not pcall(function() g.ReducedMotionEnabled=false end))
local signal=g:GetPropertyChangedSignal("ReducedMotionEnabled")
assert(signal==g:GetPropertyChangedSignal("ReducedMotionEnabled"))
local dead=signal:Connect(function() error("STALE_REDUCED_MOTION_LISTENER") end)
dead:Disconnect()
signal:Connect(function(...)
    assert(select("#",...)==0)
    print("MOTION",g.ReducedMotionEnabled)
end)
g.Changed:Connect(function(name,...)
    assert(select("#",...)==0)
    if name=="ReducedMotionEnabled" then print("MOTION_CHANGED") end
end)
print("LOCAL_REDUCED_MOTION_READY")
"""};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
void Set(bool flag)=>typeof(LuaXRuntime).GetMethod("SetLocalReducedMotion")?.Invoke(runtime,[flag]);
void Tick()=>runtime.Update(.025f);
Set(true);
runtime.Run(lua.Id);
if(!logs.Contains("LOCAL_REDUCED_MOTION_READY"))throw new Exception(string.Join(Environment.NewLine,logs));
Set(true);Tick();
Set(false);Set(false);Tick();
Set(true);Set(true);Tick();
if(logs.Count(x=>x=="MOTION\tfalse")!=1 || logs.Count(x=>x=="MOTION\ttrue")!=1
    || logs.Count(x=>x=="MOTION_CHANGED")!=2 || logs.Any(x=>x.Contains("STALE_REDUCED_MOTION_LISTENER") || x.Contains("assertion failed")))
    throw new Exception(string.Join(Environment.NewLine,logs));
logs.Clear();
runtime.RunAll();
if(!logs.SequenceEqual(["LOCAL_REDUCED_MOTION_READY"]))throw new Exception(string.Join(Environment.NewLine,logs));
Set(false);Tick();
if(logs.Count(x=>x=="MOTION\tfalse")!=1 || logs.Count(x=>x=="MOTION_CHANGED")!=1)
    throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_REDUCED_MOTION_OK");
Console.WriteLine("LOCAL_REDUCED_MOTION_RESET_OK");

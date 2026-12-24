using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
local u=game:GetService("UserInputService")
assert(u.MouseIconEnabled==true,"missing MouseIconEnabled")
local signal=u:GetPropertyChangedSignal("MouseIconEnabled")
assert(signal==u:GetPropertyChangedSignal("MouseIconEnabled"))
local changes=0
local named=0
signal:Connect(function(...)
    assert(select("#",...)==0)
    changes=changes+1
end)
u.Changed:Connect(function(name)
    if name=="MouseIconEnabled" then named=named+1 end
end)
assert(not pcall(function() u.MouseIconEnabled="false" end))
u.MouseIconEnabled=false
u.MouseIconEnabled=false
assert(not u.MouseIconEnabled)
task.wait()
assert(changes==1 and named==1)
u.MouseIconEnabled=true
assert(u.MouseIconEnabled)
task.wait()
assert(changes==2 and named==2)
u.MouseIconEnabled=false
task.wait()
assert(changes==3 and named==3)
assert(u:GetMouseLocation()==Vector2.new(25,40))
print("LOCAL_MOUSE_ICON_OK")
"""};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene,output:logs.Add);
var visibility=new List<bool>();
Action<bool> host=visibility.Add;
typeof(LuaXRuntime).GetMethod("SetLocalMouseIconHost")?.Invoke(runtime,[host]);
runtime.FireMouseMovement(25,40);
runtime.Run(lua.Id);
for(int i=0;i<30;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_MOUSE_ICON_OK") || !visibility.SequenceEqual([true,false,true,false]))
    throw new Exception(string.Join(Environment.NewLine,logs)+" host: "+string.Join(",",visibility));
logs.Clear();
lua.Source="""
local u=game:GetService("UserInputService")
assert(u.MouseIconEnabled)
u.MouseIconEnabled=false
print("LOCAL_MOUSE_ICON_RESET_OK")
""";
runtime.RunAll();
if(!logs.Contains("LOCAL_MOUSE_ICON_RESET_OK") || !visibility.SequenceEqual([true,false,true,false,true,false]))
    throw new Exception(string.Join(Environment.NewLine,logs)+" host: "+string.Join(",",visibility));
Console.WriteLine("LOCAL_MOUSE_ICON_OK");
Console.WriteLine("LOCAL_MOUSE_ICON_RESET_OK");

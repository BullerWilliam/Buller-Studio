using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var client=new SceneNode{Type="Script",Name="PointerClient",RunContext="Client"};
var server=new SceneNode{Type="Script",Name="PointerServer"};
var module=new SceneNode{Type="ModuleScript",Name="PointerState"};
scene.Workspace.Children.Add(client);
scene.ServerScriptService.Children.Add(server);
scene.ReplicatedStorage.Children.Add(module);
scene.Scripts.Add(new GameScript{Id=module.Id,Name=module.Name,Source="return {}"});
scene.Scripts.Add(new GameScript{Id=client.Id,Name=client.Name,Source="""
local input=game:GetService("UserInputService")
local state=require(game.ReplicatedStorage.PointerState)
assert(typeof(input.PointerAction)=="RBXScriptSignal","PointerAction signal missing")
local stale
state.connection=input.PointerAction:Connect(function(...)
    assert(select("#",...)==4)
    local wheel,pan,pinch,processed=...
    assert(type(wheel)=="number" and typeof(pan)=="Vector2" and pan.X==0 and pan.Y==0 and pinch==0)
    assert(type(processed)=="boolean")
    if wheel==1 and processed then print("WHEEL_UP_USED")
    elseif wheel==-2 and not processed then print("WHEEL_DOWN_FREE")
    elseif wheel==0.5 and not processed then print("WHEEL_HALF_FREE")
    else error("unexpected wheel sample") end
    stale:Disconnect()
end)
stale=input.PointerAction:Connect(function() print("STALE_WHEEL") end)
assert(typeof(state.connection)=="RBXScriptConnection" and state.connection.Connected)
print("CLIENT_READY")
"""});
scene.Scripts.Add(new GameScript{Id=server.Id,Name=server.Name,Source="""
game:GetService("UserInputService").PointerAction:Connect(function() print("SERVER_WRONG") end)
print("SERVER_READY")
"""});
var logs=new List<string>();
var runtime=new LuaXRuntime(scene,output:logs.Add);
runtime.Run(client.Id);
runtime.Run(server.Id);
var host=typeof(LuaXRuntime).GetMethod("NotifyLocalPointerWheel");
if(!logs.Contains("CLIENT_READY")||!logs.Contains("SERVER_READY")||host is null)throw new Exception("PointerAction missing: "+string.Join(" | ",logs));
void Wheel(int delta,bool processed)=>host.Invoke(runtime,[delta,processed]);
void Run(string source)
{
    var lua=new GameScript{Source=source};scene.Scripts.Add(lua);runtime.Run(lua.Id);
}
void Check(string[] expected)
{
    var actual=logs.Where(s=>s.StartsWith("WHEEL_")).ToArray();
    if(!actual.SequenceEqual(expected))throw new Exception("Unexpected wheel sequence: "+string.Join(" | ",logs));
}
Wheel(0,true);
runtime.FireMouseMovement(20,30);
runtime.FireUserInput("A",true,false);
runtime.Update(.02f);
Check([]);
Wheel(120,true);
Wheel(-240,false);
Wheel(60,false);
Wheel(60,false);
Wheel(0,false);
Check(["WHEEL_UP_USED","WHEEL_DOWN_FREE","WHEEL_HALF_FREE","WHEEL_HALF_FREE"]);
runtime.RunAll();
Wheel(120,true);
Check(["WHEEL_UP_USED","WHEEL_DOWN_FREE","WHEEL_HALF_FREE","WHEEL_HALF_FREE","WHEEL_UP_USED"]);
Run("workspace.PointerClient:SetProperty('Enabled',false);local state=require(game.ReplicatedStorage.PointerState);assert(not state.connection.Connected);print('OWNER_CLEARED')");
Wheel(120,true);
Check(["WHEEL_UP_USED","WHEEL_DOWN_FREE","WHEEL_HALF_FREE","WHEEL_HALF_FREE","WHEEL_UP_USED"]);
if(!logs.Contains("OWNER_CLEARED")||logs.Any(s=>s.Contains("STALE_WHEEL")||s.Contains("SERVER_WRONG")||s.Contains("assertion failed")||s.Contains("callback:")||s.Contains("unexpected wheel sample")))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("USER_INPUT_POINTER_ACTION_OK");

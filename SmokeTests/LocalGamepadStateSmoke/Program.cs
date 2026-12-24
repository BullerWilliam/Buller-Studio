using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript { Source="""
local u=game:GetService("UserInputService")
local pad=Enum.UserInputType.Gamepad1
assert(type(u.GetGamepadState)=="function","missing gamepad snapshot API")
assert(#u:GetGamepadState(pad)==0)
assert(not pcall(function() u:GetGamepadState(Enum.UserInputType.Keyboard) end))
assert(not pcall(function() u:GetGamepadState(pad,1) end))
local function snapshot()
    local t={}
    for _,v in ipairs(u:GetGamepadState(pad)) do
        assert(typeof(v)=="InputObject" and v.UserInputType==pad)
        t[v.KeyCode]=v
    end
    return t
end
task.wait(0.1)
assert(#u:GetGamepadState(pad)==18 and #u:GetGamepadState(Enum.UserInputType.Gamepad2)==0)
local s=snapshot()
assert(s.ButtonA.Position.Z==1 and s.ButtonA.UserInputState==Enum.UserInputState.Begin)
assert(s.ButtonB.Position.Z==0)
assert(s.Thumbstick1.Position.X==0.5 and s.Thumbstick1.Position.Y==-0.25)
assert(s.ButtonL2.Position.Z==0.75 and s.ButtonR2.Position.Z==0.125)
assert(s.Thumbstick1.Delta.X==0.5 and s.ButtonR2.Delta.Z==0.125)
s.ButtonL2.Position=Vector3.new(0,0,0)
assert(snapshot().ButtonL2.Position.Z==0.75)
print("LOCAL_GAMEPAD_STATE_OK")
task.wait(0.1)
s=snapshot()
assert(s.ButtonA.Position.Z==0 and s.ButtonA.UserInputState==Enum.UserInputState.End)
assert(s.Thumbstick1.Position.X==0.25 and s.Thumbstick1.Delta.X==-0.25)
assert(s.ButtonL2.Position.Z==0.5 and s.ButtonL2.Delta.Z==-0.25)
print("LOCAL_GAMEPAD_SAMPLE_CHANGED_OK")
task.wait(0.1)
s=snapshot()
assert(s.Thumbstick1.Position.X==0 and s.ButtonL2.Position.Z==0)
print("LOCAL_GAMEPAD_FOCUS_CLEAR_OK")
task.wait(0.1)
assert(#u:GetGamepadState(pad)==0)
print("LOCAL_GAMEPAD_DISCONNECTED_OK")
""" };
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.SetWindowFocused(true);
runtime.Run(lua.Id);
void Sample(string[] keys, float lx,float ly,float rx,float ry,float lt,float rt)
{
    typeof(LuaXRuntime).GetMethod("SetLocalGamepadSample")?.Invoke(runtime,[keys,lx,ly,rx,ry,lt,rt]);
}
void Tick(string marker)
{
    for(int i=0;i<8 && !logs.Contains(marker);i++) runtime.Update(.025f);
    if(!logs.Contains(marker)) throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine(marker);
}
runtime.SetGamepadAvailable(true);
Sample(["ButtonA"],.5f,-.25f,0,0,.75f,.125f);
Tick("LOCAL_GAMEPAD_STATE_OK");
Sample([],.25f,-.25f,0,0,.5f,0);
Tick("LOCAL_GAMEPAD_SAMPLE_CHANGED_OK");
runtime.SetWindowFocused(false);
Tick("LOCAL_GAMEPAD_FOCUS_CLEAR_OK");
runtime.SetGamepadAvailable(false);
Tick("LOCAL_GAMEPAD_DISCONNECTED_OK");
runtime.SetGamepadAvailable(true);
Sample(["ButtonA"],.5f,-.5f,0,0,.75f,.125f);
lua.Source="""
local u=game:GetService("UserInputService")
local t=u:GetGamepadState(Enum.UserInputType.Gamepad1)
assert(#t==18)
for _,input in ipairs(t) do
    assert(input.Position==Vector3.new(0,0,0) and input.Delta==Vector3.new(0,0,0))
end
print("LOCAL_GAMEPAD_RESET_OK")
""";
runtime.RunAll();
if(!logs.Contains("LOCAL_GAMEPAD_RESET_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_GAMEPAD_RESET_OK");

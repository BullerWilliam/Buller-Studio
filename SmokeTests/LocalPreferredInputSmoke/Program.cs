using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
local u=game:GetService("UserInputService")
assert(u.PreferredInput~=nil,"missing preferred input")
assert(u.PreferredInput==Enum.PreferredInput.KeyboardAndMouse)
assert(Enum.PreferredInput.Touch and Enum.PreferredInput.MicroGamepad)
assert(u.KeyboardEnabled and u.MouseEnabled and not u.TouchEnabled and not u.GamepadEnabled)
assert(not pcall(function() u.PreferredInput=Enum.PreferredInput.Touch end))
assert(not pcall(function() u.GamepadEnabled=true end))
assert(not pcall(function() u:GetPropertyChangedSignal("Missing") end))
local signal=u:GetPropertyChangedSignal("PreferredInput")
assert(signal==u:GetPropertyChangedSignal("PreferredInput"))
signal:Connect(function(...)
    assert(select("#",...)==0)
    print("PREF",u.PreferredInput)
end)
u:GetPropertyChangedSignal("GamepadEnabled"):Connect(function(...)
    assert(select("#",...)==0)
    print("PAD",u.GamepadEnabled)
end)
u.Changed:Connect(function(property,...)
    assert(select("#",...)==0)
    print("CHANGED",property)
end)
print("LOCAL_PREFERRED_INPUT_READY")
"""};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene,output:logs.Add);
runtime.Run(lua.Id);
void Tick()=>runtime.Update(.025f);
if(!logs.Contains("LOCAL_PREFERRED_INPUT_READY")) throw new Exception(string.Join(Environment.NewLine,logs));
runtime.SetGamepadAvailable(true); Tick();
runtime.FireUserInput("ButtonA",true,false,inputType:"Gamepad1"); Tick();
runtime.FireGamepadStick("Thumbstick1",.5f,0,.5f,0); Tick();
runtime.FireUserInput("ButtonA",false,false,inputType:"Gamepad1"); Tick();
runtime.FireMouseMovement(50,60); Tick();
runtime.FireUserInput("A",true,false); Tick();
runtime.FireUserInput("ButtonA",true,false,inputType:"Gamepad1"); Tick();
runtime.SetGamepadAvailable(false); Tick();
runtime.SetGamepadAvailable(true); Tick();
runtime.FireGamepadStick("Thumbstick2",.5f,0,.5f,0); Tick();
runtime.SetGamepadAvailable(false); Tick();
var prefs=logs.Where(line=>line.StartsWith("PREF\t")).ToArray();
if (!prefs.SequenceEqual(new[]{"PREF\tGamepad","PREF\tKeyboardAndMouse","PREF\tGamepad","PREF\tKeyboardAndMouse","PREF\tGamepad","PREF\tKeyboardAndMouse"}))
    throw new Exception(string.Join(Environment.NewLine,logs));
if(logs.Count(line=>line=="CHANGED\tPreferredInput")!=6 || logs.Count(line=>line=="CHANGED\tGamepadEnabled")!=4
    || logs.Count(line=>line=="PAD\ttrue")!=2 || logs.Count(line=>line=="PAD\tfalse")!=2
    || logs.Any(line=>line.Contains("callback:") || line.Contains("assertion failed") || line.Contains("Script:")))
    throw new Exception(string.Join(Environment.NewLine,logs));
logs.Clear();
runtime.RunAll();
if(!logs.SequenceEqual(["LOCAL_PREFERRED_INPUT_READY"])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_PREFERRED_INPUT_OK");
Console.WriteLine("LOCAL_PREFERRED_INPUT_RESET_OK");

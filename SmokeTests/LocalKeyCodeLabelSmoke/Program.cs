using BullerStudio.Models;
using BullerStudio.Services;
if(LocalLogicalKeyLabels.Display("Minus",mapCharacter:vk=>vk==0xBD?'å':0u)!="å"
    || LocalLogicalKeyLabels.Display("One",mapCharacter:vk=>vk==0x31?'&':0u)!="&"
    || LocalLogicalKeyLabels.Display("Quote",mapCharacter:_=>0x800000B4u)!="´"
    || LocalLogicalKeyLabels.Display("Slash",mapCharacter:_=>0u)!="/"
    || LocalLogicalKeyLabels.Display("BackSlash",mapCharacter:_=>1u)!="\\"
    || LocalLogicalKeyLabels.Display("ButtonA",mapCharacter:_=>throw new Exception("Gamepad isn't a keyboard key"))!="ButtonA")
    throw new Exception("Local key-label mapping or safe fallback failed.");
var scene=new GameProject();
var client=new SceneNode { Type="Script", Name="KeyLabelClient", RunContext="Client" };
scene.Workspace.Children.Add(client);
var module=new SceneNode {Type="ModuleScript",Name="KeyLabelModule"};
scene.ReplicatedStorage.Children.Add(module);
scene.Scripts.Add(new GameScript {Id=module.Id,Name=module.Name,Source="return function() return game:GetService('UserInputService'):GetStringForKeyCode(Enum.KeyCode.A) end"});
var lua=new GameScript { Id=client.Id, Name=client.Name, Source="""
    local u=game:GetService("UserInputService")
    assert(type(u.GetStringForKeyCode)=="function","GetStringForKeyCode missing")
    local e=Enum.KeyCodeStringFormat
    assert(u:GetStringForKeyCode(Enum.KeyCode.A)=="A")
    assert(u.GetStringForKeyCode(Enum.KeyCode.Return)=="Return")
    assert(u:GetStringForKeyCode(Enum.KeyCode.LeftControl)=="LeftControl")
    assert(u:GetStringForKeyCode(Enum.KeyCode.LeftControl,e.Abbreviated)=="LCtrl")
    assert(u:GetStringForKeyCode(Enum.KeyCode.Backspace,e.Abbreviated)=="Bksp")
    assert(u:GetStringForKeyCode(Enum.KeyCode.Escape,e.Abbreviated)=="Esc")
    assert(u:GetStringForKeyCode(Enum.KeyCode.F6,e.Abbreviated)=="F6")
    assert(u:GetStringForKeyCode(Enum.KeyCode.ButtonA)=="ButtonA")
    assert(u:GetStringForKeyCode(Enum.KeyCode.ButtonX,e.Abbreviated)=="ButtonX")
    assert(#u:GetStringForKeyCode(Enum.KeyCode.One)>0)
    assert(#u:GetStringForKeyCode(Enum.KeyCode.Minus)>0)
    assert(not pcall(function() u:GetStringForKeyCode("not a key") end))
    assert(not pcall(function() u:GetStringForKeyCode(Enum.KeyCode.Q,"invalid") end))
    assert(not pcall(function() u:GetStringForKeyCode(Enum.KeyCode.Q,e.Default,true) end))
    assert(require(game.ReplicatedStorage.KeyLabelModule)()=="A")
    print("local-key-labels",u:GetStringForKeyCode(Enum.KeyCode.One),u:GetStringForKeyCode(Enum.KeyCode.Minus))
    print("LOCAL_KEY_CODE_LABEL_OK")
    """};
scene.Scripts.Add(lua);
var server=new GameScript {Source="""
    assert(not pcall(function() game:GetService("UserInputService"):GetStringForKeyCode(Enum.KeyCode.A) end))
    assert(not pcall(require(game.ReplicatedStorage.KeyLabelModule)))
    print("LOCAL_KEY_CODE_LABEL_SERVER_GUARD_OK")
    """};
scene.Scripts.Add(server);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene,output:logs.Add);
runtime.Run(lua.Id);
runtime.Run(server.Id);
foreach(var expected in new[]{"LOCAL_KEY_CODE_LABEL_OK","LOCAL_KEY_CODE_LABEL_SERVER_GUARD_OK"})
    if(!logs.Contains(expected)) throw new Exception(string.Join(Environment.NewLine,logs));
if(!logs.Contains("local-key-labels\t"+LocalLogicalKeyLabels.Display("One")+"\t"+LocalLogicalKeyLabels.Display("Minus")))
    throw new Exception("Runtime labels diverged from the local key mapping.");
Console.WriteLine("LOCAL_KEY_CODE_LABEL_OK");

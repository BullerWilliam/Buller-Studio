using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript { Source="""
    local label=Instance.new("InputActionLabel",game.StarterGui.ScreenGui)
    assert(label,"create InputActionLabel")
    label.Name="Prompt"
    assert(label:IsA("GuiObject") and label:IsA("GuiBase2d") and label.Parent==game.StarterGui.ScreenGui,"GUI hierarchy")
    assert(label.ResolvedText=="" and label.ResolvedImageContent==Content.none,"empty placeholder")
    local context=Instance.new("InputContext",workspace); context.Name="Controls"
    local action=Instance.new("InputAction",context)
    local keyboard=Instance.new("InputBinding",action); keyboard.Name="Key"; keyboard.KeyCode=Enum.KeyCode.E
    local gamepad=Instance.new("InputBinding",action); gamepad.Name="Pad"; gamepad.KeyCode=Enum.KeyCode.ButtonX
    assert(action.PreferredBinding==keyboard,"default desktop binding")
    label.InputAction=action
    label.Size=UDim2.fromOffset(180,40)
    assert(label.Size.X.Offset==180 and label.Size.Y.Offset==40,"inherited GUI size")
    assert(label.ResolvedText=="E" and label.ResolvedImageContent==Content.none,"key label")
    local textChanges,imageChanges=0,0
    label:GetPropertyChangedSignal("ResolvedText"):Connect(function() textChanges=textChanges+1 end)
    label:GetPropertyChangedSignal("ResolvedImageContent"):Connect(function() imageChanges=imageChanges+1 end)
    keyboard.DisplayName="Interact"
    assert(label.ResolvedText=="Interact" and textChanges==1,"custom name changes")
    keyboard.DisplayImage=Content.fromAssetId(12345)
    assert(label.ResolvedText=="" and label.ResolvedImageContent.Uri=="rbxassetid://12345" and textChanges==2 and imageChanges==1,"custom image precedence")
    keyboard.DisplayImage=Content.none
    assert(label.ResolvedText=="Interact" and label.ResolvedImageContent==Content.none and textChanges==3 and imageChanges==2,"clear image")
    label.FontFace=Font.fromName("Gotham",Enum.FontWeight.Bold,Enum.FontStyle.Italic)
    label.ImageColor3=Color3.new(.25,.5,.75); label.TextColor3=Color3.new(.5,.75,1)
    label.ImageTransparency=.25; label.TextTransparency=.5; label.TextSize=22.5; label.TextWrapped=true
    label.TextXAlignment=Enum.TextXAlignment.Right; label.TextYAlignment=Enum.TextYAlignment.Bottom
    assert(label.FontFace.Bold and label.FontFace.Style=="Italic" and label.ImageColor3.R==.25 and label.TextColor3.G==.75 and label.TextSize==22.5 and label.TextWrapped and label.TextXAlignment=="Right" and label.TextYAlignment=="Bottom","typed label fields")
    assert(not pcall(function() label.ResolvedText="fake" end) and not pcall(function() label.InputAction=workspace end) and not pcall(function() keyboard.DisplayImage={} end),"invalid values")
    local copy=label:Clone(); copy.Name="PromptCopy"; copy.Parent=label.Parent
    copy.TextSize=999
    assert(copy.InputAction==action and copy.ResolvedText=="Interact" and copy.TextSize==200 and label.TextSize==22.5,"clone and clamp")
    local deviceChanges=0
    action:GetPropertyChangedSignal("PreferredBinding"):Connect(function() deviceChanges=deviceChanges+1 end)
    game:GetService("UserInputService").LastInputTypeChanged:Connect(function(kind)
        if kind=="Gamepad1" then
            assert(action.PreferredBinding==gamepad and label.ResolvedText=="ButtonX","local gamepad match")
            print("LABEL_GAMEPAD")
        elseif kind=="Keyboard" then
            assert(action.PreferredBinding==keyboard and label.ResolvedText=="Interact" and deviceChanges==2,"local keyboard match")
            print("LABEL_KEYBOARD")
            local temporary=Instance.new("InputAction",context)
            local temporaryBinding=Instance.new("InputBinding",temporary); temporaryBinding.KeyCode=Enum.KeyCode.Q
            copy.InputAction=temporary
            temporary:Destroy()
            assert(copy.InputAction==nil and copy.ResolvedText=="","destroyed action clears label")
            print("LABEL_DESTROYED")
            gamepad.DisplayImage=Content.fromAssetId(98765)
        end
    end)
    print("INPUT_ACTION_LABEL_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (!logs.Contains("INPUT_ACTION_LABEL_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
runtime.SetGamepadAvailable(true);
runtime.FireUserInput("ButtonX",true,false,inputType:"Gamepad1"); runtime.Update(.05f);
runtime.FireUserInput("E",true,false); runtime.Update(.05f);
foreach (var sentinel in new[]{"INPUT_ACTION_LABEL_OK","LABEL_GAMEPAD","LABEL_KEYBOARD","LABEL_DESTROYED"})
    if(logs.Count(x=>x==sentinel)!=1) throw new Exception(string.Join(Environment.NewLine,logs));
if(logs.Any(x=>x.Contains("callback:") || x.Contains("assertion failed") || x.Contains("Script:"))) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("INPUT_ACTION_LABEL_OK");
Console.WriteLine("INPUT_ACTION_LABEL_DEVICE_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
restored.Scripts.Clear();
var reload=new GameScript { Source="""
    local label=game.StarterGui.ScreenGui.Prompt
    assert(label.InputAction==workspace.Controls.InputAction and label.ResolvedText=="Interact","restored binding")
    assert(label.FontFace.Bold and label.TextSize==22.5 and label.TextWrapped and label.TextColor3.G==.75,"restored style")
    assert(workspace.Controls.InputAction.Pad.DisplayImage.Uri=="rbxassetid://98765","restored binding image")
    assert(game.StarterGui.ScreenGui.PromptCopy.InputAction==nil,"restored cleared ref")
    print("INPUT_ACTION_LABEL_RELOAD_OK")
    """};
restored.Scripts.Add(reload);
logs.Clear();
new LuaXRuntime(restored,output:logs.Add).Run(reload.Id);
if(!logs.SequenceEqual(["INPUT_ACTION_LABEL_RELOAD_OK",$"{reload.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("INPUT_ACTION_LABEL_RELOAD_OK");

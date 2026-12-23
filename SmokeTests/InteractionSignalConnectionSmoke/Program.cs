using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
scene.Players.Children.Clear();
var player=new SceneNode { Type="Player",Name="LocalPlayer" };
scene.Players.Children.Add(player);
var part=new SceneNode { Type="Part",Name="InteractPart" };
var click=new SceneNode { Type="ClickDetector",Name="Click" };
var prompt=new SceneNode { Type="ProximityPrompt",Name="Prompt" };
part.Children.AddRange([click,prompt]);
scene.Workspace.Children.Add(part);
var script=new GameScript { Source="""
    local part=workspace.InteractPart
    local click,prompt=part.Click,part.Prompt
    local player=game.Players.LocalPlayer
    local service=game:GetService("ProximityPromptService")
    local function connected(signal,cb)
        assert(typeof(signal)=="RBXScriptSignal","signal")
        local c=signal:Connect(cb)
        assert(typeof(c)=="RBXScriptConnection" and c.Connected,"connection")
        return c
    end
    local later
    local clicked
    clicked=connected(click.MouseClick,function(p)
        assert(p==player)
        clicked:Disconnect()
        later:Disconnect()
        print("CLICK_OK")
    end)
    later=connected(click.MouseClick,function() print("STALE_CLICK") end)
    local hover=connected(click.MouseHoverEnter,function(p) assert(p==player); print("HOVER_OK") end)
    local triggered=connected(prompt.Triggered,function(p) assert(p==player); print("PROMPT_OK") end)
    local shown=connected(prompt.PromptShown,function(inputType) assert(inputType=="Keyboard"); print("SHOWN_OK") end)
    local hold=connected(prompt.PromptButtonHoldBegan,function(p) assert(p==player); print("HOLD_OK") end)
    local svc=connected(service.PromptTriggered,function(source,p)
        assert(source==prompt and p==player)
        print("SERVICE_OK")
    end)
    print("READY")
    task.wait(.1)
    assert(not clicked.Connected and not later.Connected)
    part:Destroy()
    assert(not hover.Connected and not triggered.Connected and not shown.Connected and not hold.Connected)
    assert(svc.Connected)
    svc:Disconnect()
    assert(not svc.Connected)
    print("CLEANUP_OK")
    """};
scene.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene,output:logs.Add);
runtime.Run(script.Id);
if (!logs.SequenceEqual(["READY"])) throw new Exception(string.Join(" | ",logs));
runtime.InvokeClickDetector(click.Id,player.Id);
runtime.InvokeClickDetector(click.Id,player.Id);
runtime.InvokeClickDetectorHover(click.Id,player.Id,true);
runtime.InvokePromptEvent(prompt.Id,"PromptShown",inputType:"Keyboard");
runtime.InvokePromptEvent(prompt.Id,"PromptButtonHoldBegan",player.Id);
runtime.InvokePromptTriggered(prompt.Id,player.Id);
runtime.Update(.1f);
runtime.InvokeClickDetectorHover(click.Id,player.Id,true);
runtime.InvokePromptEvent(prompt.Id,"PromptShown",inputType:"Keyboard");
runtime.InvokePromptTriggered(prompt.Id,player.Id);
var expected=new[]{"READY","CLICK_OK","HOVER_OK","SHOWN_OK","HOLD_OK","PROMPT_OK","SERVICE_OK","CLEANUP_OK",$"{script.Name} finished."};
if (!logs.SequenceEqual(expected)) throw new Exception(string.Join(" | ",logs));
Console.WriteLine("Simulated click and prompt connection lifecycle passed.");

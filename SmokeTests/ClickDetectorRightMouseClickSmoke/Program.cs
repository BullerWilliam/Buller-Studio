using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
scene.Players.Children.Clear();
var player = new SceneNode { Type = "Player", Name = "LocalPlayer" };
scene.Players.Children.Add(player);
var root = new SceneNode { Type = "Part", Name = "Root" };
var part = new SceneNode { Type = "Part", Name = "Target" };
var click = new SceneNode { Type = "ClickDetector", Name = "Click", Enabled = true, MaxActivationDistance = 32 };
part.Children.Add(click);
var otherPart = new SceneNode { Type = "Part", Name = "Other" };
var otherClick = new SceneNode { Type = "ClickDetector", Name = "OtherClick", Enabled = true };
otherPart.Children.Add(otherClick);
scene.Workspace.Children.AddRange([root, part, otherPart]);
var script = new GameScript { Source = """
    local click, player = workspace.Target.Click, game.Players.LocalPlayer
    assert(typeof(click.RightMouseClick)=="RBXScriptSignal","RightMouseClick missing")
    local later
    local right = click.RightMouseClick:Connect(function(...)
        assert(select("#",...)==1 and ...==player,"actual Player argument")
        print("RIGHT")
    end)
    later = click.RightMouseClick:Connect(function(p) assert(p==player); print("LATER") end)
    assert(typeof(right)=="RBXScriptConnection" and right.Connected)
    local left = click.MouseClick:Connect(function(p) assert(p==player); print("LEFT") end)
    print("READY")
    task.wait(.1)
    later:Disconnect()
    print("DISCONNECTED")
    task.wait(.1)
    click:Destroy()
    assert(not right.Connected and not left.Connected)
    print("CLEANUP")
    """ };
scene.Scripts.Add(script);
var logs = new List<string>();
var runtime = new LuaXRuntime(scene, output: logs.Add);
runtime.Run(script.Id);
if (!logs.SequenceEqual(["READY"])) throw new Exception(string.Join(" | ", logs));
void Call(string name, params object?[] args) =>
    (typeof(LuaXRuntime).GetMethod(name) ?? throw new Exception(name)).Invoke(runtime, args);
var target = ClickDetectorService.FindActive(part, root) ?? throw new Exception("in-range target");
void Down(SceneNode? detector = null, bool blocked = false) => Call("BeginRightClickDetectorPress", detector ?? target, player, 10d, 10d, blocked);
void Up(SceneNode? detector = null, bool blocked = false) => Call("CompleteRightClickDetectorPress", detector ?? target, player, 10d, 10d, blocked);
void Move(double x, double y) => Call("UpdateRightClickDetectorPointer", x, y);
Down(); Up(); Up();
runtime.InvokeClickDetector(click.Id, player.Id);
Down(); Move(30, 10); Move(10, 10); Up();
Down(blocked: true); Up();
Down(); Up(blocked: true);
Down(); Call("CancelRightClickDetectorPress"); Up();
Down(); Call("CompleteRightClickDetectorPress", null, player, 10d, 10d, false);
Down(); Call("CompleteRightClickDetectorPress", target, new SceneNode { Type = "Player", Id = player.Id }, 10d, 10d, false);
Down(); click.Enabled = false; Up(); click.Enabled = true;
Down(); Up(otherClick);
Down(); root.Position = [200, 0, 0];
if (ClickDetectorService.FindActive(part, root) is not null) throw new Exception("out of range");
Call("CompleteRightClickDetectorPress", ClickDetectorService.FindActive(part, root), player, 10d, 10d, false);
root.Position = [0, 0, 0];
Down(); runtime.SetSimulationPaused(true); runtime.SetSimulationPaused(false); Up();
Down(); runtime.ReleaseAllPressedKeys(); Up();
Down(); part.Children.Remove(click); Up(); part.Children.Add(click);
runtime.Update(.1f);
Down(); Up();
runtime.Update(.1f);
Down(); Up();
var expected = new[] { "READY","RIGHT","LATER","LEFT","DISCONNECTED","RIGHT","CLEANUP",$"{script.Name} finished." };
if (!logs.SequenceEqual(expected)) throw new Exception(string.Join(" | ", logs));
Console.WriteLine("CLICK_DETECTOR_RIGHT_MOUSE_CLICK_OK");

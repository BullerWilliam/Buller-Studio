using BullerStudio.Models;
using BullerStudio.Services;

var project = new GameProject();
var root = new SceneNode { Type = "Part", Name = "HumanoidRootPart", Position = [0, 0, 0], Anchored = true };
var character = new SceneNode { Type = "Model", Name = "Character", Children = [root] };
var target = new SceneNode { Type = "Part", Name = "Target", Position = [3, 0, 0], Anchored = true };
var prompt = new SceneNode { Type = "ProximityPrompt", Name = "Prompt", HoldDuration = .2f, MaxActivationDistance = 10, RequiresLineOfSight = false };
target.Children.Add(prompt);
var otherTarget = new SceneNode { Type = "Part", Name = "OtherTarget", Position = [30, 0, 0], Anchored = true };
var otherPrompt = new SceneNode { Type = "ProximityPrompt", Name = "Prompt", RequiresLineOfSight = false };
otherTarget.Children.Add(otherPrompt);
var player = new SceneNode { Type = "Player", Name = "LocalPlayer", Character = character.Id };
project.Players.Children.Add(player);
var clientNode = new SceneNode { Type = "Script", Name = "ClientListener", RunContext = "Client" };
var serverNode = new SceneNode { Type = "Script", Name = "ServerListener" };
project.Workspace.Children.AddRange([character, target, otherTarget, clientNode]);
project.ServerScriptService.Children.Add(serverNode);
project.Scripts.Add(new GameScript { Id = clientNode.Id, Name = clientNode.Name, Source = """
local svc = game:GetService("ProximityPromptService")
local prompt, other = workspace.Target.Prompt, workspace.OtherTarget.Prompt
local player = game.Players.LocalPlayer
local function connect(name, cb)
    assert(typeof(svc[name]) == "RBXScriptSignal", "Missing service event " .. name)
    local c = svc[name]:Connect(cb)
    assert(typeof(c) == "RBXScriptConnection" and c.Connected)
    return c
end
local skip
local show
show = connect("PromptShown", function(source, input, ...)
    assert(select("#", ...) == 0 and typeof(input) == "EnumItem")
    assert(input.EnumType == Enum.ProximityPromptInputType)
    assert(input.Value >= 0 and input.Value <= 2)
    assert(input == Enum.ProximityPromptInputType[input.Name])
    print("SHOWN", source == prompt and "A" or source == other and "B", input.Name)
    if skip then skip:Disconnect() end
end)
skip = connect("PromptShown", function() print("STALE") end)
for _,name in ipairs({"PromptHidden", "IndicatorShown", "IndicatorHidden"}) do
    connect(name, function(source, ...)
        assert(select("#", ...) == 0)
        assert(source == prompt or source == other)
        print(name, source == prompt and "A" or "B")
    end)
end
for _,name in ipairs({"PromptButtonHoldBegan", "PromptButtonHoldEnded", "PromptTriggered", "PromptTriggerEnded"}) do
    connect(name, function(source, who, ...)
        assert(select("#", ...) == 0 and source == prompt and who == player)
        print("CLIENT", name)
    end)
end
other.PromptShown:Connect(function(input)
    assert(input == "Gamepad")
    print("INDIVIDUAL")
end)
print("CLIENT_READY")
""" });
project.Scripts.Add(new GameScript { Id = serverNode.Id, Name = serverNode.Name, Source = """
local svc = game:GetService("ProximityPromptService")
local prompt = workspace.Target.Prompt
for _,name in ipairs({"PromptShown", "PromptHidden", "IndicatorShown", "IndicatorHidden"}) do
    svc[name]:Connect(function() print("SERVER_VISIBILITY_WRONG") end)
end
for _,name in ipairs({"PromptButtonHoldBegan", "PromptButtonHoldEnded", "PromptTriggered", "PromptTriggerEnded"}) do
    svc[name]:Connect(function(source, player, ...)
        assert(select("#", ...) == 0 and source == prompt and player == game.Players.LocalPlayer)
        print("SERVER", name)
    end)
end
print("SERVER_READY")
""" });
var logs = new List<string>();
var runtime = new LuaXRuntime(project, output: logs.Add);
runtime.Run(clientNode.Id);
runtime.Run(serverNode.Id);
void Run(string source)
{
    var synthetic = new GameScript { Source = source };
    project.Scripts.Add(synthetic);
    runtime.Run(synthetic.Id);
}
runtime.InvokePromptEvent(prompt.Id, "IndicatorShown");
runtime.InvokePromptEvent(prompt.Id, "IndicatorHidden");
runtime.InvokePromptEvent(prompt.Id, "PromptShown", inputType: "Keyboard");
runtime.InvokePromptEvent(prompt.Id, "PromptHidden");
runtime.InvokePromptEvent(otherPrompt.Id, "PromptShown", inputType: "Gamepad");
runtime.InvokePromptEvent(prompt.Id, "PromptShown", inputType: "Touch");
runtime.InvokePromptEvent(prompt.Id, "PromptShown", inputType: "Unknown");
runtime.InvokePromptEvent(target.Id, "PromptShown", inputType: "Keyboard");
Run("workspace.Target.Prompt:InputHoldBegin()");
runtime.Update(.1f);
Run("workspace.Target.Prompt:InputHoldEnd()");
Run("workspace.Target.Prompt:InputHoldBegin()");
runtime.Update(.125f);
runtime.Update(.125f);
Run("workspace.Target.Prompt:InputHoldEnd()");
Run("workspace.OtherTarget.Prompt:Destroy()");
runtime.InvokePromptEvent(otherPrompt.Id, "PromptShown", inputType: "Keyboard");
Run("workspace.ClientListener.Enabled = false");
runtime.InvokePromptEvent(prompt.Id, "IndicatorShown");
runtime.InvokePromptEvent(prompt.Id, "PromptButtonHoldBegan", player.Id);
var actual = logs.Where(s => !s.EndsWith(" finished.", StringComparison.Ordinal)).ToArray();
string[] expected = [
    "CLIENT_READY", "SERVER_READY", "IndicatorShown\tA", "IndicatorHidden\tA", "SHOWN\tA\tKeyboard", "PromptHidden\tA",
    "INDIVIDUAL", "SHOWN\tB\tGamepad", "SHOWN\tA\tTouch",
    "CLIENT\tPromptButtonHoldBegan", "SERVER\tPromptButtonHoldBegan", "CLIENT\tPromptButtonHoldEnded", "SERVER\tPromptButtonHoldEnded",
    "CLIENT\tPromptButtonHoldBegan", "SERVER\tPromptButtonHoldBegan", "CLIENT\tPromptTriggered", "SERVER\tPromptTriggered",
    "CLIENT\tPromptButtonHoldEnded", "SERVER\tPromptButtonHoldEnded", "CLIENT\tPromptTriggerEnded", "SERVER\tPromptTriggerEnded",
    "SERVER\tPromptButtonHoldBegan"
];
if (!actual.SequenceEqual(expected)) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("PROXIMITY_PROMPT_SERVICE_SIGNALS_OK");

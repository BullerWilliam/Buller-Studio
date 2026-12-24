using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
scene.Workspace.AutoManageCharacter = false;
var root = new SceneNode { Type = "Part", Name = "HumanoidRootPart", Anchored = true };
var humanoid = new SceneNode { Type = "Humanoid", Name = "Humanoid" };
var character = new SceneNode { Type = "Model", Name = "Character", Children = [root,humanoid] };
var player = new SceneNode { Type = "Player", Name = "LocalPlayer", Character = character.Id };
scene.Players.Children.Add(player);
var client = new SceneNode { Type = "Script", Name = "ClientJump", RunContext = "Client" };
var server = new SceneNode { Type = "Script", Name = "ServerJump" };
var module = new SceneNode { Type = "ModuleScript", Name = "JumpState" };
scene.Workspace.Children.AddRange([character,client]);
scene.ServerScriptService.Children.Add(server);
scene.ReplicatedStorage.Children.Add(module);
scene.Scripts.Add(new GameScript { Id = module.Id, Name = module.Name, Source = "return {}" });
scene.Scripts.Add(new GameScript { Id = client.Id, Name = client.Name, Source = """
local input=game:GetService("UserInputService")
local state=require(game.ReplicatedStorage.JumpState)
assert(typeof(input.JumpRequest)=="RBXScriptSignal","JumpRequest signal missing")
local stale
state.connection=input.JumpRequest:Connect(function(...)
    assert(select("#",...)==0)
    assert(input:IsKeyDown(Enum.KeyCode.Space) and game.Players.LocalPlayer.Character==workspace.Character)
    print("JUMP_REQUEST")
    stale:Disconnect()
end)
stale=input.JumpRequest:Connect(function() print("STALE_JUMP") end)
assert(typeof(state.connection)=="RBXScriptConnection" and state.connection.Connected)
print("CLIENT_READY")
""" });
scene.Scripts.Add(new GameScript { Id = server.Id, Name = server.Name, Source = """
game:GetService("UserInputService").JumpRequest:Connect(function() print("SERVER_WRONG") end)
print("SERVER_READY")
""" });
var logs = new List<string>();
var runtime = new LuaXRuntime(scene, output: logs.Add);
runtime.Run(client.Id);
runtime.Run(server.Id);
var host = typeof(LuaXRuntime).GetMethod("NotifyAcceptedKeyboardJump");
bool Notify() => host is not null && (bool)host.Invoke(runtime, null)!;
void Run(string source)
{
    var lua = new GameScript { Source = source };
    scene.Scripts.Add(lua);
    runtime.Run(lua.Id);
}
void Check(int count)
{
    if (logs.Count(s=>s=="JUMP_REQUEST")!=count) throw new Exception($"Expected {count} jump requests: "+string.Join(" | ",logs));
}
void Up() => runtime.FireUserInput("Space",false,false);
void Accept()
{
    if (runtime.FireUserInput("Space",true,false) || !Notify()) throw new Exception("Fresh accepted host Space did not notify: "+string.Join(" | ",logs));
}
if (Notify()) throw new Exception("No input accepted yet.");
Accept();
Check(1);
if (Notify()) throw new Exception("Accepted request was reused.");
runtime.FireUserInput("Space",true,false,isRepeat:true);
if (Notify()) throw new Exception("Repeated key produced request.");
runtime.FireUserInput("Space",true,false);
if (Notify()) throw new Exception("Duplicate held key produced request.");
Up();
runtime.FireUserInput("Space",true,true);
if (Notify()) throw new Exception("Processed TextBox input produced request.");
Up();
Run("game:GetService('ContextActionService'):BindAction('blockJump',function() return Enum.ContextActionResult.Sink end,false,Enum.KeyCode.Space)");
if (!runtime.FireUserInput("Space",true,false) || Notify()) throw new Exception("ContextAction sink did not block request.");
Up();
Run("game:GetService('ContextActionService'):UnbindAction('blockJump')");
runtime.FireUserInput("Space",true,false);
Check(1);
runtime.Update(.05f);
if (Notify()) throw new Exception("Raw input or elapsed frame produced a stale jump request.");
Up();
runtime.FireUserInput("Space",true,false);
runtime.ReleaseAllPressedKeys();
if (Notify()) throw new Exception("Input reset left a stale request.");
runtime.FireUserInput("A",true,false);
if (Notify()) throw new Exception("Unrelated keyboard input produced request.");
runtime.FireUserInput("A",false,false);
runtime.FireUserInput("ButtonA",true,false,inputType:"Gamepad1");
if (Notify()) throw new Exception("Unsupported gamepad jump was fabricated.");
runtime.FireUserInput("ButtonA",false,false,inputType:"Gamepad1");
Run("workspace.Character.Humanoid:SetProperty('Jump',true)");
runtime.Update(.05f);
if (Notify()) throw new Exception("Scripted Humanoid.Jump produced request.");
Check(1);
Run("game.Players.LocalPlayer:SetProperty('Character',nil)");
runtime.FireUserInput("Space",true,false);
if (Notify()) throw new Exception("Nil Player.Character produced request.");
Up();
Run("game.Players.LocalPlayer:SetProperty('Character',workspace.Character)");
Accept();
Check(2);
Up();
Run("workspace.ClientJump:SetProperty('Enabled',false);local state=require(game.ReplicatedStorage.JumpState);assert(not state.connection.Connected);print('OWNER_CLEARED')");
Accept();
Up();
Check(2);
if (logs.Count(s=>s=="OWNER_CLEARED")!=1 || logs.Any(s=>s.Contains("STALE_JUMP")||s.Contains("SERVER_WRONG")||s.Contains("assertion failed")||s.Contains("callback:")||s.Contains("missing")))
    throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("USER_INPUT_JUMP_REQUEST_OK");

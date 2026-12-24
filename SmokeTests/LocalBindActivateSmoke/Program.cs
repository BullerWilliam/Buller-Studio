using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var h=new SceneNode{Type="Humanoid",Name="Humanoid"};
var character=new SceneNode{Type="Model",Name="Character",Children=[h]};
scene.Workspace.Children.Add(character);
var player=new SceneNode{Type="Player",Name="LocalPlayer",Character=character.Id};
scene.Players.Children.Add(player);
var client=new SceneNode{Type="Script",Name="ClientBind",RunContext="Client"};
scene.Workspace.Children.Add(client);
var author=new GameScript{Id=client.Id,Name=client.Name,Source="""
local cas=game:GetService("ContextActionService")
assert(type(cas.BindActivate)=="function","BindActivate missing")
local tool=Instance.new("Tool",game.Players.LocalPlayer.Backpack)
tool.Name="Utility"
tool.RequiresHandle=false
workspace.Character.Humanoid:EquipTool(tool)
cas:BindActivate(Enum.UserInputType.Keyboard,Enum.KeyCode.F,Enum.KeyCode.G)
cas:BindActivate(Enum.UserInputType.Gamepad1,Enum.KeyCode.ButtonX)
assert(not pcall(function() cas:BindActivate(Enum.UserInputType.MouseButton1,Enum.KeyCode.F) end))
assert(not pcall(function() cas:BindActivate(Enum.UserInputType.Gamepad2,Enum.KeyCode.ButtonX) end))
assert(not pcall(function() cas:BindActivate(Enum.UserInputType.Keyboard,Enum.KeyCode.ButtonA) end))
print("BIND_READY")
"""};
scene.Scripts.Add(author);
var observer=new GameScript{Source="""
local tool=workspace.Character.Utility
tool.Activated:Connect(function() print("ACTIVATE") end)
tool.Deactivated:Connect(function() print("DEACTIVATE") end)
"""};
scene.Scripts.Add(observer);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene,output:logs.Add);
runtime.Run(author.Id);
runtime.Run(observer.Id);
var accepted=typeof(LuaXRuntime).GetMethod("NotifyAcceptedBoundToolActivation");
if(!logs.Contains("BIND_READY")||accepted is null)throw new Exception(string.Join(Environment.NewLine,logs));
bool Notify(string key,string type="Keyboard")=>(bool)accepted.Invoke(runtime,[key,type])!;
bool Down(string key,string type="Keyboard",bool processed=false,bool repeat=false)
{
    var consumed=runtime.FireUserInput(key,true,processed,repeat,inputType:type);
    return !consumed&&Notify(key,type);
}
void Up(string key,string type="Keyboard")=>runtime.FireUserInput(key,false,false,inputType:type);
void Check(int a,int d)
{
    if(logs.Count(x=>x=="ACTIVATE")!=a||logs.Count(x=>x=="DEACTIVATE")!=d)
        throw new Exception($"Expected {a}/{d}: "+string.Join(" | ",logs));
}
void Run(string source,bool local=false)
{
    var node=new SceneNode{Type="Script",Name="Control",RunContext=local?"Client":"Server"};
    scene.Workspace.Children.Add(node);
    scene.Scripts.Add(new GameScript{Id=node.Id,Name=node.Name,Source=source});
    runtime.RegisterExternalSubtree(node);
    runtime.Run(node.Id);
}
if(Notify("F"))throw new Exception("Stale accepted input");
if(!Down("F")||Notify("F")||Down("F",repeat:true))throw new Exception("Fresh/repeat activation");
Check(1,0);
if(!Down("G"))throw new Exception("Second binding");
Up("F");Check(1,0);
Up("G");Check(1,1);
if(Down("F",processed:true))throw new Exception("Processed input activated");
Up("F");Check(1,1);
Run("game:GetService('ContextActionService'):BindAction('Block',function() return Enum.ContextActionResult.Sink end,false,Enum.KeyCode.F)",true);
if(Down("F"))throw new Exception("CAS sink activated");
Up("F");Check(1,1);
Run("game:GetService('ContextActionService'):UnbindAction('Block')",true);
runtime.FireUserInput("F",true,false);
runtime.Update(.025f);
if(Notify("F"))throw new Exception("Stale host acceptance survived a frame.");
Up("F");
if(!Down("ButtonX","Gamepad1"))throw new Exception("Gamepad activation failed");
Up("ButtonX","Gamepad1");Check(2,2);
Run("workspace.Character.Utility:SetProperty('ManualActivationOnly',true)");
if(Down("F"))throw new Exception("Manual tool activated");
Up("F");Check(2,2);
Run("workspace.Character.Utility:SetProperty('ManualActivationOnly',false);workspace.Character.Utility:SetProperty('RequiresHandle',true)");
if(Down("F"))throw new Exception("Missing handle tool activated");
Up("F");
Run("workspace.Character.Utility:SetProperty('RequiresHandle',false);workspace.Character.Humanoid:EquipTool(workspace.Character.Utility)");
if(!Down("F"))throw new Exception("Re-enabled tool activation failed");
runtime.ReleaseAllPressedKeys();Check(3,3);
if(!Down("F"))throw new Exception("Activation after release failed");
Run("game:GetService('ContextActionService'):UnbindActivate(Enum.UserInputType.Keyboard,Enum.KeyCode.F)",true);
Check(4,4);
Up("F");if(Down("F"))throw new Exception("Unbound key activated");
Up("F");
if(!Down("G"))throw new Exception("Other binding removed unexpectedly");
Run("local b=Instance.new('Tool',game.Players.LocalPlayer.Backpack);b.Name='OtherUtility';b.RequiresHandle=false;b.Activated:Connect(function() print('OTHER_ACTIVATE') end);b.Deactivated:Connect(function() print('OTHER_DEACTIVATE') end);workspace.Character.Humanoid:EquipTool(b)");
Check(5,5);
if(!Down("ButtonX","Gamepad1"))throw new Exception("Replacement tool activation failed");
Up("G");
if(logs.Count(x=>x=="OTHER_ACTIVATE")!=1||logs.Contains("OTHER_DEACTIVATE"))throw new Exception("Old key release stopped replacement tool");
Up("ButtonX","Gamepad1");
if(logs.Count(x=>x=="OTHER_DEACTIVATE")!=1)throw new Exception("Replacement tool release missing");
Run("workspace.Character.Humanoid:EquipTool(game.Players.LocalPlayer.Backpack.Utility)");
Run("assert(not pcall(function() game:GetService('ContextActionService'):BindActivate(Enum.UserInputType.Keyboard,Enum.KeyCode.F) end)); print('SERVER_GUARD')");
if(!logs.Contains("SERVER_GUARD")||Down("F"))throw new Exception("Server bound key");
Up("F");
if(!Down("G"))throw new Exception("Remaining active owner bind failed");
Run("workspace.ClientBind:SetProperty('Enabled',false)");
Check(6,6);
Up("G");if(Down("G"))throw new Exception("Disabled binding owner still active");
Up("G");
Console.WriteLine("LOCAL_BIND_ACTIVATE_OK");

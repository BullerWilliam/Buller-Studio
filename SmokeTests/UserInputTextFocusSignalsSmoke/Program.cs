using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var first = new SceneNode { Type = "TextBox", Name = "First" };
var second = new SceneNode { Type = "TextBox", Name = "Second" };
var screen = scene.Gui.Children.Single();
screen.Children.AddRange([first,second]);
var client = new SceneNode { Type = "Script", Name = "ClientFocus", RunContext = "Client" };
var server = new SceneNode { Type = "Script", Name = "ServerFocus" };
scene.Workspace.Children.Add(client);
scene.ServerScriptService.Children.Add(server);
scene.Scripts.Add(new GameScript { Id = client.Id, Name = client.Name, Source = """
local input=game:GetService("UserInputService")
local first,second=game.Gui.ScreenGui.First,game.Gui.ScreenGui.Second
assert(typeof(input.TextBoxFocused)=="RBXScriptSignal" and typeof(input.TextBoxFocusReleased)=="RBXScriptSignal","service focus events missing")
local stale
local focused=input.TextBoxFocused:Connect(function(box,...)
    assert(select("#",...)==0 and (box==first or box==second) and box:IsFocused() and input:GetFocusedTextBox()==box)
    print("FOCUSED",box==first and "First" or "Second")
    stale:Disconnect()
end)
stale=input.TextBoxFocused:Connect(function() print("STALE") end)
local release=input.TextBoxFocusReleased:Connect(function(box,...)
    assert(select("#",...)==0 and (box==first or box==second) and not box:IsFocused() and input:GetFocusedTextBox()~=box)
    print("RELEASED",box==first and "First" or "Second")
end)
assert(typeof(focused)=="RBXScriptConnection" and focused.Connected and release.Connected)
first.Focused:Connect(function() print("INDIVIDUAL_FOCUSED") end)
first.FocusLost:Connect(function(entered) print("INDIVIDUAL_RELEASED",entered) end)
print("CLIENT_READY")
""" });
scene.Scripts.Add(new GameScript { Id = server.Id, Name = server.Name, Source = """
local input=game:GetService("UserInputService")
input.TextBoxFocused:Connect(function() print("SERVER_WRONG") end)
input.TextBoxFocusReleased:Connect(function() print("SERVER_WRONG") end)
print("SERVER_READY")
""" });
var logs = new List<string>();
LuaXRuntime? runtime = null;
runtime = new LuaXRuntime(scene, output: logs.Add, focusTextBox: (id,capture) => runtime!.InvokeGuiTextFocus(id,capture?"Focused":"FocusLost"));
runtime.Run(client.Id);
runtime.Run(server.Id);
void Run(string source)
{
    var lua = new GameScript { Source = source };
    scene.Scripts.Add(lua);
    runtime.Run(lua.Id);
}
Run("game.Gui.ScreenGui.First:CaptureFocus()");
runtime.InvokeGuiTextFocus(first.Id,"Focused");
Run("game.Gui.ScreenGui.Second:CaptureFocus()");
runtime.InvokeGuiTextFocus(first.Id,"FocusLost",true);
Run("game.Gui.ScreenGui.First:ReleaseFocus(); assert(game:GetService('UserInputService'):GetFocusedTextBox()==game.Gui.ScreenGui.Second)");
Run("game.Gui.ScreenGui.Second:ReleaseFocus()");
runtime.InvokeGuiTextFocus(second.Id,"FocusLost");
runtime.InvokeGuiTextFocus(screen.Id,"Focused");
runtime.InvokeGuiTextFocus(first.Id,"Unrelated");
runtime.InvokeGuiTextFocus(first.Id,"Focused");
runtime.InvokeGuiTextFocus(first.Id,"FocusLost",true);
Run("local box=game.Gui.ScreenGui.First; box:CaptureFocus(); box:SetProperty('Parent',nil); assert(game:GetService('UserInputService'):GetFocusedTextBox()==nil); box:SetProperty('Parent',game.Gui.ScreenGui)");
runtime.InvokeGuiTextFocus(first.Id,"FocusLost");
Run("local box=game.Gui.ScreenGui.First; box:CaptureFocus(); box:Destroy(); assert(game:GetService('UserInputService'):GetFocusedTextBox()==nil)");
runtime.InvokeGuiTextFocus(first.Id,"FocusLost");
Run("""
    local box=game.Gui.ScreenGui.Second
    box:CaptureFocus()
    box.Parent=nil
    task.wait(.05)
    assert(game:GetService("UserInputService"):GetFocusedTextBox()==nil and box.Parent==nil)
    box.Parent=game.Gui.ScreenGui
    task.wait(.05)
    assert(game.Gui.ScreenGui:FindFirstChild("Second")==box)
    print("RAW_PARENT_OK")
    """);
runtime.InvokeGuiTextFocus(second.Id,"FocusLost");
runtime.Update(.05f);
runtime.Update(.05f);
runtime.Update(.05f);
Run("workspace.ClientFocus.Enabled=false");
runtime.InvokeGuiTextFocus(second.Id,"Focused");
runtime.InvokeGuiTextFocus(second.Id,"FocusLost");
string[] expected = [
    "CLIENT_READY","SERVER_READY",
    "INDIVIDUAL_FOCUSED","FOCUSED\tFirst",
    "INDIVIDUAL_RELEASED\tfalse","RELEASED\tFirst","FOCUSED\tSecond","RELEASED\tSecond",
    "INDIVIDUAL_FOCUSED","FOCUSED\tFirst","INDIVIDUAL_RELEASED\ttrue","RELEASED\tFirst",
    "INDIVIDUAL_FOCUSED","FOCUSED\tFirst","INDIVIDUAL_RELEASED\tfalse","RELEASED\tFirst",
    "INDIVIDUAL_FOCUSED","FOCUSED\tFirst","RELEASED\tFirst",
    "FOCUSED\tSecond","RELEASED\tSecond","RAW_PARENT_OK"
];
var actual = logs.Where(s=>!s.EndsWith(" finished.",StringComparison.Ordinal)).ToArray();
if (!actual.SequenceEqual(expected)) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("USER_INPUT_TEXT_FOCUS_SIGNALS_OK");

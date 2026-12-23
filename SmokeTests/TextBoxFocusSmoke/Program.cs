using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var first = new SceneNode { Type = "TextBox", Name = "First" };
var second = new SceneNode { Type = "TextBox", Name = "Second" };
scene.Gui.Children.Single().Children.Add(first);
scene.Gui.Children.Single().Children.Add(second);
var driver = new GameScript { Source = """
    local screen = game.Gui.ScreenGui
    local first,second = screen.First,screen.Second
    local input = game:GetService("UserInputService")
    assert(type(first.IsFocused) == "function")
    assert(not first:IsFocused() and input:GetFocusedTextBox() == nil)
    local child = Instance.new("Folder", first)
    child:SetProperty("Name", "IsFocused")
    assert(first:FindFirstChild("IsFocused") == child and not first:IsFocused())
    first:CaptureFocus()
    assert(first:IsFocused() and not second:IsFocused() and input:GetFocusedTextBox() == first)
    second:CaptureFocus()
    assert(not first:IsFocused() and second:IsFocused() and input:GetFocusedTextBox() == second)
    first:ReleaseFocus()
    assert(second:IsFocused() and input:GetFocusedTextBox() == second)
    second:ReleaseFocus()
    assert(not second:IsFocused() and input:GetFocusedTextBox() == nil)
    first:CaptureFocus()
    assert(first:GetProperty("IsFocused") == true)
    first:SetProperty("Parent", nil)
    assert(not first:IsFocused() and input:GetFocusedTextBox() == nil)
    first:SetProperty("Parent", screen)
    assert(not first:IsFocused())
    first:CaptureFocus()
    first:Destroy()
    assert(input:GetFocusedTextBox() == nil)
    print("TEXTBOX_FOCUS_OK")
    """ };
scene.Scripts.Add(driver);
var logs = new List<string>();
LuaXRuntime? runtime = null;
runtime = new LuaXRuntime(scene, output: logs.Add, focusTextBox: (id, capture) => runtime!.InvokeGuiTextFocus(id, capture ? "Focused" : "FocusLost"));
runtime.Run(driver.Id);
if (!logs.Contains("TEXTBOX_FOCUS_OK")) throw new Exception(string.Join("\n", logs));
Console.WriteLine("TextBox focus methods passed with simulated host focus.");

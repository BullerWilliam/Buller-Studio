using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var text=new SceneNode {Type="TextButton",Name="Text"};
var image=new SceneNode {Type="ImageButton",Name="Image"};
text.Children.Add(new SceneNode {Type="Folder",Name="AutoButtonColor"});
scene.Gui.Children[0].Children.AddRange([text,image]);
var lua=new GameScript {Source="""
local g=game.StarterGui.ScreenGui
local t,i=g.Text,g.Image
assert(t.AutoButtonColor==true and i.AutoButtonColor==true,"missing AutoButtonColor")
assert(t:FindFirstChild("AutoButtonColor")~=nil)
assert(not pcall(function() t.AutoButtonColor=1 end))
local changes=0
t:GetPropertyChangedSignal("AutoButtonColor"):Connect(function(...) assert(select("#",...)==0); changes=changes+1 end)
t.Activated:Connect(function() print("BUTTON_ACTIVATED") end)
t.AutoButtonColor=false
t.AutoButtonColor=false
assert(not t.AutoButtonColor and not t:GetProperty("AutoButtonColor"))
assert(t:Clone().AutoButtonColor==false)
i:SetProperty("AutoButtonColor",false)
assert(not i.AutoButtonColor)
task.wait(.1)
assert(changes==1)
print("LOCAL_AUTO_BUTTON_COLOR_OK")
"""};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
runtime.InvokeGuiActivated(text.Id);
for(int i=0;i<20;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_AUTO_BUTTON_COLOR_OK") || !logs.Contains("BUTTON_ACTIVATED"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_AUTO_BUTTON_COLOR_OK");

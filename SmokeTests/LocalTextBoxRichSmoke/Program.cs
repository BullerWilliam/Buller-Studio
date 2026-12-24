using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();var box=new SceneNode {Type="TextBox",Name="Box",Text="<b>Hi</b>",ClearTextOnFocus=false};
box.Children.Add(new SceneNode {Type="Folder",Name="ContentText"});scene.Gui.Children[0].Children.Add(box);
var script=new GameScript {Source="""
local b=game.StarterGui.ScreenGui.Box
assert(b.RichText==false and b.ContentText==b.Text,"missing TextBox RichText defaults")
assert(b:FindFirstChild("ContentText")~=nil)
local changes=0
b:GetPropertyChangedSignal("ContentText"):Connect(function(...) assert(select("#",...)==0); changes=changes+1 end)
b.RichText=true
assert(b.ContentText=="Hi" and b.Text=="<b>Hi</b>")
assert(not pcall(function() b.ContentText="bad" end))
assert(not pcall(function() b.RichText=1 end))
local clone=b:Clone();assert(clone.RichText and clone.ContentText=="Hi")
b.Focused:Connect(function() assert(b.ContentText==b.Text and b:IsFocused());print("FOCUSED_RICH_RAW") end)
b.FocusLost:Connect(function() assert(b.ContentText=="Edited" and not b:IsFocused());print("UNFOCUSED_RICH_PARSED") end)
print("READY")
task.wait(.2)
assert(b.ContentText=="Edited" and b.Text=="<font size='30'>Edited</font>")
b:SetProperty("Text","<i>Next</i>")
assert(b.ContentText=="Next")
task.wait(.05)
assert(changes==5)
print("LOCAL_TEXTBOX_RICH_OK")
"""};scene.Scripts.Add(script);var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);runtime.Run(script.Id);
if(logs.Contains("READY"))
{
    runtime.InvokeGuiTextFocus(box.Id,"Focused");runtime.InvokeGuiTextFocus(box.Id,"Focused");
    runtime.UpdateGuiTextInput(box.Id,"<font size='30'>Edited</font>");
    runtime.InvokeGuiTextFocus(box.Id,"FocusLost");runtime.InvokeGuiTextFocus(box.Id,"FocusLost");
}
for(int i=0;i<20;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_TEXTBOX_RICH_OK")||!logs.Contains("FOCUSED_RICH_RAW")||!logs.Contains("UNFOCUSED_RICH_PARSED"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_TEXTBOX_RICH_OK");

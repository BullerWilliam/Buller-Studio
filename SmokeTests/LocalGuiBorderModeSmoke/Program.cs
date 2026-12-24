using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var frame=new SceneNode {Type="Frame",Name="Frame"};
var button=new SceneNode {Type="TextButton",Name="Button"};
frame.Children.Add(new SceneNode {Type="Folder",Name="BorderMode"});
project.Gui.Children[0].Children.AddRange([frame,button]);
var script=new GameScript {Source="""
local g=game.StarterGui.ScreenGui
local f,b=g.Frame,g.Button
assert(f.BorderMode=="Outline" and b.BorderMode=="Outline","missing BorderMode defaults")
assert(f:FindFirstChild("BorderMode")~=nil)
local count=0
f:GetPropertyChangedSignal("BorderMode"):Connect(function(...) assert(select("#",...)==0); count=count+1 end)
f.BorderMode=Enum.BorderMode.Middle
f.BorderMode=Enum.BorderMode.Middle
assert(f:GetProperty("BorderMode")=="Middle")
assert(not pcall(function() f.BorderMode="bad" end))
local clone=f:Clone()
assert(clone.BorderMode=="Middle")
f:SetProperty("BorderMode",Enum.BorderMode.Inset)
assert(f.BorderMode=="Inset")
task.wait(.05)
assert(count==2)
print("LOCAL_GUI_BORDER_MODE_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
for(int i=0;i<15;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_GUI_BORDER_MODE_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_GUI_BORDER_MODE_OK");
var resolve=typeof(LuaXRuntime).Assembly.GetType("BullerStudio.Services.LocalGuiBorderGeometry")?.GetMethod("Resolve")??throw new Exception("Missing border placement helper.");
void Check(string mode,double thickness,(double,double,double,double) expected)
{
    var actual=((double,double,double,double))resolve.Invoke(null,[100d,60d,thickness,mode])!;
    if(actual!=expected)throw new Exception("Border rectangle mismatch: "+mode);
}
Check("Outline",6,(-6,-6,112,72));
Check("Middle",5,(-2.5,-2.5,105,65));
Check("Inset",6,(0,0,100,60));
Check("Outline",0,(0,0,100,60));
Console.WriteLine("LOCAL_GUI_BORDER_GEOMETRY_OK");

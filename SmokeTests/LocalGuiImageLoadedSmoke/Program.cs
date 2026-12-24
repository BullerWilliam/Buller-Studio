using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var label=new SceneNode {Type="ImageLabel",Name="Label",Asset="missing.png"};
var button=new SceneNode {Type="ImageButton",Name="Button",Asset="good.png"};
label.Children.Add(new SceneNode {Type="Folder",Name="IsLoaded"});
project.Gui.Children[0].Children.AddRange([label,button]);
var script=new GameScript {Source="""
local g=game.StarterGui.ScreenGui
local l,b=g.Label,g.Button
assert(l.IsLoaded==false and b.IsLoaded==true,"missing actual image load property")
assert(l:FindFirstChild("IsLoaded")~=nil,"child collision")
assert(not pcall(function() l.IsLoaded=true end),"direct write accepted")
assert(not pcall(function() l:SetProperty("IsLoaded",true) end),"SetProperty write accepted")
l:GetPropertyChangedSignal("IsLoaded"):Connect(function(...) assert(select("#",...)==0); print("LOADED:"..tostring(l.IsLoaded)) end)
l.Image="good.png"
assert(l.Image=="good.png" and l.IsLoaded and l:GetProperty("IsLoaded")==true,"image alias did not load")
assert(not pcall(function() l.Image=123 end))
assert(l:Clone().Image=="good.png")
print("IMAGE_LOADED_READY")
"""};
var switchScript=new GameScript {Source="game.StarterGui.ScreenGui.Label.Image='bad.png'"};
project.Scripts.AddRange([script,switchScript]);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
Func<SceneNode,bool> loader=node=>node.Asset=="good.png";
typeof(LuaXRuntime).GetMethod("SetLocalImageLoadedProvider")?.Invoke(runtime,[loader]);
runtime.Run(script.Id);
if(!logs.Contains("IMAGE_LOADED_READY"))throw new Exception(string.Join(Environment.NewLine,logs));
void Tick(){for(int i=0;i<4;i++)runtime.Update(.025f);}
void Check(params string[] expected)
{
    if(!logs.Where(x=>x.StartsWith("LOADED:")).SequenceEqual(expected))throw new Exception(string.Join(Environment.NewLine,logs));
}
Tick();
Check("LOADED:true");
runtime.Run(switchScript.Id);
Tick();
Check("LOADED:true","LOADED:false");
Console.WriteLine("LOCAL_GUI_IMAGE_LOADED_OK");

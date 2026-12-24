using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var parent=new SceneNode {Type="Frame",Name="Container"};
var layout=new SceneNode {Type="UIListLayout",Name="List"};
layout.Children.Add(new SceneNode {Type="Folder",Name="Wraps"});
parent.Children.Add(layout);
project.Gui.Children[0].Children.Add(parent);
var script=new GameScript {Source="""
local l=game.StarterGui.ScreenGui.Container.List
assert(l.Wraps==false,"missing UIListLayout.Wraps")
assert(l:FindFirstChild("Wraps")~=nil)
local count=0
l:GetPropertyChangedSignal("Wraps"):Connect(function(...) assert(select("#",...)==0); count=count+1 end)
l.Wraps=true
l.Wraps=true
assert(l.Wraps and l:GetProperty("Wraps")==true)
assert(not pcall(function() l.Wraps="true" end))
local clone=l:Clone()
assert(clone.Wraps)
l:SetProperty("Wraps",false)
assert(l.Wraps==false)
task.wait(.05)
assert(count==2)
print("LOCAL_LIST_WRAP_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
for(int i=0;i<15;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_LIST_WRAP_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_LIST_WRAP_OK");
var splitter=typeof(LuaXRuntime).Assembly.GetType("BullerStudio.Services.LocalListWrapping")?.GetMethod("Split")??throw new Exception("Missing line splitter.");
void Check(double[] items,double capacity,double padding,(int,int)[] expected)
{
    var actual=((int,int)[])splitter.Invoke(null,[items,capacity,padding])!;
    if(!actual.SequenceEqual(expected))throw new Exception("Wrapped line grouping mismatch.");
}
Check([40,40,40],90,10,[(0,2),(2,1)]);
Check([40,40,40],89,10,[(0,1),(1,1),(2,1)]);
Check([120,30,30],90,10,[(0,1),(1,2)]);
Check([],90,10,[]);
Check([0,0,0],0,0,[(0,3)]);
Check([50,20,20,50],100,5,[(0,3),(3,1)]);
Console.WriteLine("LOCAL_LIST_WRAP_SPLIT_OK");

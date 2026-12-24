using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var parent=new SceneNode {Type="Frame",Name="Container"};
var layout=new SceneNode {Type="UIListLayout",Name="List"};
layout.Children.Add(new SceneNode {Type="Folder",Name="HorizontalFlex"});
parent.Children.Add(layout);
project.Gui.Children[0].Children.Add(parent);
var script=new GameScript {Source="""
local l=game.StarterGui.ScreenGui.Container.List
assert(l.HorizontalFlex=="None" and l.VerticalFlex=="None","missing layout flex defaults")
assert(l:FindFirstChild("HorizontalFlex")~=nil)
local count=0
l:GetPropertyChangedSignal("HorizontalFlex"):Connect(function(...) assert(select("#",...)==0); count=count+1 end)
l.HorizontalFlex=Enum.UIFlexAlignment.SpaceBetween
l.HorizontalFlex=Enum.UIFlexAlignment.SpaceBetween
l.VerticalFlex=Enum.UIFlexAlignment.Fill
assert(l:GetProperty("HorizontalFlex")=="SpaceBetween" and l.VerticalFlex=="Fill")
assert(not pcall(function() l.HorizontalFlex="bad" end))
local clone=l:Clone()
assert(clone.HorizontalFlex=="SpaceBetween" and clone.VerticalFlex=="Fill")
l:SetProperty("HorizontalFlex",Enum.UIFlexAlignment.SpaceEvenly)
assert(l.HorizontalFlex=="SpaceEvenly")
task.wait(.05)
assert(count==2)
print("LOCAL_LIST_FLEX_DISTRIBUTION_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
for(int i=0;i<15;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_LIST_FLEX_DISTRIBUTION_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_LIST_FLEX_DISTRIBUTION_OK");
var position=typeof(LuaXRuntime).Assembly.GetType("BullerStudio.Services.LocalListFlexDistribution")?.GetMethod("Position")??throw new Exception("Missing flex spacing solver.");
void Check(string mode,double capacity,double extent,int count,double padding,string alignment,(double,double,double) expected)
{
    var actual=((double,double,double))position.Invoke(null,[mode,capacity,extent,count,padding,alignment])!;
    if(actual!=expected)throw new Exception("Flex distribution mismatch "+mode+" "+actual);
}
Check("SpaceBetween",120,60,3,0,"Center",(0,30,120));
Check("SpaceAround",120,60,3,0,"Left",(10,20,100));
Check("SpaceEvenly",120,60,3,0,"Right",(15,15,90));
Check("SpaceBetween",120,40,1,5,"Center",(40,5,40));
Check("None",120,60,3,5,"Right",(50,5,70));
Check("SpaceEvenly",50,60,3,5,"Left",(0,5,70));
Check("Fill",120,120,3,0,"Left",(0,0,120));
Console.WriteLine("LOCAL_LIST_FLEX_SPACING_OK");

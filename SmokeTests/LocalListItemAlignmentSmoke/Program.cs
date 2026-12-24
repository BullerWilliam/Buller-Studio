using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var parent=new SceneNode {Type="Frame",Name="Container"};
var layout=new SceneNode {Type="UIListLayout",Name="List"};
layout.Children.Add(new SceneNode {Type="Folder",Name="ItemLineAlignment"});
parent.Children.Add(layout);
var frame=new SceneNode {Type="Frame",Name="Item"};
frame.Children.Add(new SceneNode {Type="UIFlexItem",Name="Flex"});
parent.Children.Add(frame);
project.Gui.Children[0].Children.Add(parent);
var script=new GameScript {Source="""
local p=game.StarterGui.ScreenGui.Container
local l=p.List
assert(l.ItemLineAlignment=="Automatic","missing layout ItemLineAlignment")
assert(l:FindFirstChild("ItemLineAlignment")~=nil)
local count=0
l:GetPropertyChangedSignal("ItemLineAlignment"):Connect(function(...) assert(select("#",...)==0); count=count+1 end)
l.ItemLineAlignment=Enum.ItemLineAlignment.Center
l.ItemLineAlignment=Enum.ItemLineAlignment.Center
assert(l:GetProperty("ItemLineAlignment")=="Center")
assert(not pcall(function() l.ItemLineAlignment="invalid" end))
local clone=l:Clone()
assert(clone.ItemLineAlignment=="Center")
l:SetProperty("ItemLineAlignment",Enum.ItemLineAlignment.Stretch)
assert(l.ItemLineAlignment=="Stretch")
p.Item.Flex:SetProperty("ItemLineAlignment",Enum.ItemLineAlignment.End)
assert(p.Item.Flex.ItemLineAlignment=="End")
task.wait(.05)
assert(count==2)
print("LOCAL_LIST_ITEM_ALIGNMENT_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
for(int i=0;i<15;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_LIST_ITEM_ALIGNMENT_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_LIST_ITEM_ALIGNMENT_OK");
var resolver=typeof(LuaXRuntime).Assembly.GetType("BullerStudio.Services.LocalListItemAlignment")?.GetMethod("Resolve")??throw new Exception("Missing item alignment resolver.");
void Check(string layout,string? item,string fallback,string expected)
{
    if((string?)resolver.Invoke(null,[layout,item,fallback])!=expected)throw new Exception("Item alignment precedence mismatch.");
}
Check("Automatic",null,"Bottom","Bottom");
Check("Center",null,"Top","Center");
Check("Stretch","Automatic","Left","Stretch");
Check("Stretch","End","Top","End");
Check("Start","Center","Bottom","Center");
Check("Bad","Bad","Right","Right");
Console.WriteLine("LOCAL_LIST_ITEM_ALIGNMENT_RESOLVE_OK");

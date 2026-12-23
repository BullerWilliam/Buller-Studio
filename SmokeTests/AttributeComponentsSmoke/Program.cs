using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;
var scene=new GameProject();
var part=new SceneNode{Type="Part",Name="AttributeProbe"};
scene.Workspace.Children.Add(part);
var lua=new GameScript { Source="""
local p=workspace:FindFirstChild("AttributeProbe")
p:GetAttributeChangedSignal("Layout"):Connect(function() print("layout-changed") end)
p:SetAttribute("Layout",UDim2.new(.25,40,.5,-20))
p:SetAttribute("Layout",UDim2.new(.25,40,.5,-20))
p:SetAttribute("Layout",{X=UDim.new(0,0),Y=UDim.new(0,0)})
p:SetAttribute("Offset",UDim.new(.25,40))
p:SetAttribute("Point",Vector2.new(-3,4))
p:SetAttribute("Range",NumberRange.new(-2,7))
p:SetAttribute("Frame",CFrame.new(2,4,6)*CFrame.Angles(0,math.pi/2,0))
local attrs=p:GetAttributes()
assert(typeof(attrs.Layout)=="UDim2" and attrs.Layout.X.Offset==40 and attrs.Layout.Y.Scale==.5)
assert(typeof(attrs.Offset)=="UDim" and attrs.Offset.Offset==40)
assert(typeof(attrs.Point)=="Vector2" and attrs.Point.X==-3)
assert(typeof(attrs.Range)=="NumberRange" and attrs.Range.Min==-2 and attrs.Range.Max==7)
assert(typeof(attrs.Frame)=="CFrame" and attrs.Frame.Position.Y==4)
assert(math.abs(attrs.Frame.LookVector.X+1)<.001)
attrs.Layout=UDim2.new()
assert(p:GetAttribute("Layout").X.Offset==40)
p:SetAttribute("Layout",nil)
assert(p:GetAttribute("Layout")==nil)
p:SetAttribute("Layout",UDim2.new(.25,40,.5,-20))
print("ATTRIBUTE_COMPONENTS_OK")
"""}; scene.Scripts.Add(lua);
var logs=new List<string>();
new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.Contains("ATTRIBUTE_COMPONENTS_OK")||logs.Count(line=>line=="layout-changed")!=3)throw new Exception(string.Join(Environment.NewLine,logs));
var copy=GameProjectStore.CloneSubtree(part,out _)!;
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
var loaded=restored.Workspace.Children.Single(item=>item.Id==part.Id);
foreach(var (name,value) in part.Attributes)
    if(!value.Components!.SequenceEqual(copy.Attributes[name].Components!)||!value.Components!.SequenceEqual(loaded.Attributes[name].Components!)||ReferenceEquals(value.Components,copy.Attributes[name].Components)||ReferenceEquals(value.Components,loaded.Attributes[name].Components))throw new Exception("clone/reload "+name);
part.Attributes["Invalid"]=new SceneAttributeValue{Type="UDim2",Components=[1,2]};
GameProjectStore.EnsureProject(scene);
if(part.Attributes.ContainsKey("Invalid"))throw new Exception("invalid storage retained");
Console.WriteLine("ATTRIBUTE_COMPONENTS_RELOAD_OK");

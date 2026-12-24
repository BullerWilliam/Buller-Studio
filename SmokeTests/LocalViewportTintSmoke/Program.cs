using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var viewport=new SceneNode {Type="ViewportFrame",Name="Viewport"};
viewport.Children.Add(new SceneNode {Type="Folder",Name="ImageColor3"});
project.Gui.Children[0].Children.Add(viewport);
var script=new GameScript {Source="""
local v=game.StarterGui.ScreenGui.Viewport
assert(v.ImageColor3==Color3.new(1,1,1),"missing ViewportFrame.ImageColor3")
assert(v:FindFirstChild("ImageColor3")~=nil)
local count=0
v:GetPropertyChangedSignal("ImageColor3"):Connect(function(...) assert(select("#",...)==0); count=count+1 end)
local backdrop=v.BackgroundColor3
local ambient=v.Ambient
v.ImageColor3=Color3.fromRGB(20,40,60)
v.ImageColor3=Color3.fromRGB(20,40,60)
assert(v:GetProperty("ImageColor3")==v.ImageColor3 and v.BackgroundColor3==backdrop and v.Ambient==ambient)
assert(not pcall(function() v.ImageColor3="#FF0000" end))
local clone=v:Clone()
assert(clone.ImageColor3==v.ImageColor3)
v:SetProperty("ImageColor3",Color3.fromRGB(100,120,140))
assert(v.ImageColor3==Color3.fromRGB(100,120,140))
task.wait(.05)
assert(count==2)
local tween=game:GetService("TweenService"):Create(v,TweenInfo.new(.1,Enum.EasingStyle.Linear),{ImageColor3=Color3.fromRGB(200,150,100)})
tween:Play()
task.wait(.2)
assert(v.ImageColor3==Color3.fromRGB(200,150,100))
print("LOCAL_VIEWPORT_TINT_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
for(int i=0;i<30;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_VIEWPORT_TINT_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_VIEWPORT_TINT_OK");

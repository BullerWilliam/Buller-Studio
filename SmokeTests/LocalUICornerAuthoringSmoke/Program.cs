using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;

var project = new GameProject();
var script = new GameScript { Source = """
local frame = Instance.new("Frame", game.StarterGui.ScreenGui)
frame.Name = "CornerFrame"
local c=Instance.new("UICorner",frame)
assert(c:IsA("UIComponent") and c.CornerRadius==UDim.new(0,8))
local hits={CornerRadius=0,TopLeftRadius=0,TopRightRadius=0,BottomRightRadius=0,BottomLeftRadius=0}
for name in pairs(hits) do c:GetPropertyChangedSignal(name):Connect(function() hits[name]=hits[name]+1 end) end
c.CornerRadius=UDim.new(.25,6)
for name in pairs(hits) do assert(c[name]==UDim.new(.25,6) and hits[name]==1, name) end
c.TopRightRadius=UDim.new(0,12); c.TopRightRadius=c.TopRightRadius
assert(hits.TopRightRadius==2 and hits.CornerRadius==1 and c.CornerRadius==c.TopLeftRadius)
task.wait(.01)
c.CornerRadius=UDim.new(.25,6)
assert(hits.TopRightRadius==3 and hits.CornerRadius==1 and hits.TopLeftRadius==1)
c:SetProperty("TopLeftRadius",UDim.new(.125,3)); c.TopLeftRadius=c.TopLeftRadius
assert(c.CornerRadius==UDim.new(.125,3) and c:GetProperty("CornerRadius")==c.TopLeftRadius)
assert(hits.CornerRadius==2 and hits.TopLeftRadius==2 and hits.BottomLeftRadius==1 and hits.BottomRightRadius==1)
c.BottomLeftRadius=UDim.new(0,4)
c.BottomRightRadius=UDim.new(0,15)
assert(not pcall(function() c.CornerRadius="bad" end))
assert(not pcall(function() c.TopRightRadius={Scale=0,Offset=1} end))
assert(not pcall(function() c.TopLeftRadius=12 end))
assert(c.TopLeftRadius==UDim.new(.125,3))
task.wait(.01)
assert(hits.BottomLeftRadius==2 and hits.BottomRightRadius==2 and hits.TopRightRadius==3 and hits.CornerRadius==2)
local clone=c:Clone()
assert(clone.CornerRadius==c.CornerRadius and clone.TopRightRadius==c.TopRightRadius and clone.BottomLeftRadius==c.BottomLeftRadius and clone.BottomRightRadius==c.BottomRightRadius)
print("LOCAL_UI_CORNER_AUTHORING_OK")
""" };
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
for(var i=0;i<8;i++) runtime.Update(.05f);
if (!logs.Contains("LOCAL_UI_CORNER_AUTHORING_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
var corner=GameProjectStore.Flatten(project).Single(n=>n.Type=="UICorner");
void AssertState(SceneNode n) {
    if (!UICornerRadiusService.Get(n,"TopLeftRadius").SequenceEqual(new float[]{.125f,3})
        || !UICornerRadiusService.Get(n,"TopRightRadius").SequenceEqual(new float[]{.25f,6})
        || !UICornerRadiusService.Get(n,"BottomLeftRadius").SequenceEqual(new float[]{0,4})
        || !UICornerRadiusService.Get(n,"BottomRightRadius").SequenceEqual(new float[]{0,15}))
        throw new Exception("Mixed radii lost");
    var actual=UICornerRadiusService.Render(n,80,40);
    if (actual.TopLeft!=8 || actual.TopRight!=16 || actual.BottomLeft!=4 || actual.BottomRight!=15)
        throw new Exception("Local renderer radius math changed");
}
AssertState(corner);
var folder=Path.Combine(Path.GetTempPath(),"buller-corner-"+Guid.NewGuid().ToString("N"));
project.ProjectPath=folder;
try {
    await GameProjectStore.SaveAsync(project);
    var loaded=await GameProjectStore.LoadAsync(folder);
    AssertState(GameProjectStore.Flatten(loaded).Single(n=>n.Type=="UICorner"));
} finally { if(Directory.Exists(folder)) Directory.Delete(folder,true); }
Console.WriteLine("LOCAL_UI_CORNER_AUTHORING_OK");

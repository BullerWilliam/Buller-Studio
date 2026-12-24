using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();var label=new SceneNode {Type="ImageLabel",Name="Label",Asset="assets/example.png"};var button=new SceneNode {Type="ImageButton",Name="Button"};
label.Children.Add(new SceneNode {Type="Folder",Name="ImageContent"});scene.Gui.Children[0].Children.AddRange([label,button]);
var script=new GameScript {Source="""
local g=game.StarterGui.ScreenGui;local l,b=g.Label,g.Button
assert(typeof(l.ImageContent)=="Content" and l.ImageContent.Uri=="rbxasset://assets/example.png","missing typed GUI ImageContent")
assert(b.ImageContent==Content.none and l:FindFirstChild("ImageContent")~=nil)
local count=0;l:GetPropertyChangedSignal("ImageContent"):Connect(function(...) assert(select("#",...)==0); count=count+1 end)
local a=game:GetService("AssetService");local image=a:CreateEditableImage({Size=Vector2.new(2,1)})
local content=Content.fromObject(image);l.ImageContent=content;l.ImageContent=Content.fromObject(image);b:SetProperty("ImageContent",content)
assert(l.ImageContent==content and l.ImageContent.Object==image and l.Image=="" and l.IsLoaded and b.IsLoaded)
assert(not pcall(function() l.ImageContent={SourceType="Object",Object=image} end))
local clone=l:Clone();assert(clone.ImageContent==content and clone.IsLoaded);clone:Destroy()
local pixels=buffer.create(8);buffer.writeu8(pixels,0,255);buffer.writeu8(pixels,3,255);buffer.writeu8(pixels,6,255);buffer.writeu8(pixels,7,128)
image:WritePixelsBuffer(Vector2.zero,image.Size,pixels)
print("BOUND_RED_BLUE")
task.wait(.1)
local status,opaque=a:CreateDataModelContentAsync(content);assert(status==Enum.CreateContentResult.Success)
b.ImageContent=opaque;assert(b.ImageContent.SourceType=="Opaque")
image:DrawRectangle(Vector2.zero,image.Size,Color3.new(0,1,0),0,Enum.ImageCombineType.Overwrite)
print("LIVE_GREEN_SNAPSHOT_RED_BLUE")
task.wait(.1)
image:Destroy();assert(not l.IsLoaded and b.IsLoaded)
print("DESTROYED_LIVE")
task.wait(.1)
l.Image="assets/example.png";assert(l.ImageContent.Uri=="rbxasset://assets/example.png")
b.ImageContent=Content.none;assert(b.Image=="" and b.ImageContent==Content.none and not b.IsLoaded)
task.wait(.1);assert(count==2)
print("LOCAL_GUI_IMAGE_CONTENT_OK")
"""};scene.Scripts.Add(script);var logs=new List<string>();var updates=new List<string>();var runtime=new LuaXRuntime(scene,propertyChanged:(node,property,_)=>updates.Add(property),output:logs.Add);runtime.Run(script.Id);
if(!logs.Contains("BOUND_RED_BLUE"))throw new Exception(string.Join(Environment.NewLine,logs));
var frameProperty=typeof(SceneNode).GetProperty("LocalGuiImageFrame")??throw new Exception("Missing render frame.");
void CheckFrame(SceneNode node,byte[] expected)
{
    var frame=frameProperty.GetValue(node)??throw new Exception("Missing live frame.");var data=(byte[])frame.GetType().GetMethod("ToBgra")!.Invoke(frame,null)!;
    if(!data.SequenceEqual(expected))throw new Exception("RGBA to BGRA frame mismatch.");
}
void TickUntil(string marker){for(int i=0;i<30&&!logs.Contains(marker);i++)runtime.Update(.025f);if(!logs.Contains(marker))throw new Exception(string.Join(Environment.NewLine,logs));}
var redBlue=new byte[]{0,0,255,255,255,0,0,128};var green=new byte[]{0,255,0,255,0,255,0,255};
runtime.Update(.025f);CheckFrame(label,redBlue);CheckFrame(button,redBlue);
if(updates.Count(p=>p=="LocalGuiImagePixels")!=1)throw new Exception("Shared frame update was not coalesced.");
TickUntil("LIVE_GREEN_SNAPSHOT_RED_BLUE");CheckFrame(label,green);CheckFrame(button,redBlue);
TickUntil("DESTROYED_LIVE");if(frameProperty.GetValue(label) is not null)throw new Exception("Destroyed live frame retained.");CheckFrame(button,redBlue);
TickUntil("LOCAL_GUI_IMAGE_CONTENT_OK");if(frameProperty.GetValue(button) is not null)throw new Exception("Cleared frame retained.");
Console.WriteLine("LOCAL_GUI_IMAGE_CONTENT_OK");

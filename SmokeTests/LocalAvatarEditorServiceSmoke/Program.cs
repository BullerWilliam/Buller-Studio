using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
const string body="""
local a=game:GetService("AvatarEditorService")
assert(a==game.AvatarEditorService and a==game:FindService("AvatarEditorService"))
assert(a.Name=="AvatarEditorService" and a.ClassName=="AvatarEditorService" and typeof(a)=="AvatarEditorService")
assert(a:IsA("AvatarEditorService") and a:IsA("Instance") and a:IsA("Object") and not a:IsA("Part"))
assert(game:FindFirstChild("AvatarEditorService")==a and game:FindFirstChildOfClass("AvatarEditorService")==a and game:IsAncestorOf(a))
local count=0;for _,v in ipairs(game:GetChildren()) do if v==a then count=count+1 end end;assert(count==1)
local reflected=game:GetService("ReflectionService"):GetClass("AvatarEditorService")
assert(reflected.Name=="AvatarEditorService" and reflected.Superclass=="Instance")
assert(type(rawget(a,"GetAccessoryType"))=="function" and a.SearchCatalogAsync==nil and a.GetInventoryAsync==nil)
assert(Instance.new("AvatarEditorService")==nil,"non-creatable service")
local expected={Hat="Hat",HairAccessory="Hair",FaceAccessory="Face",NeckAccessory="Neck",ShoulderAccessory="Shoulder",FrontAccessory="Front",BackAccessory="Back",WaistAccessory="Waist",TShirtAccessory="TShirt",ShirtAccessory="Shirt",PantsAccessory="Pants",JacketAccessory="Jacket",SweaterAccessory="Sweater",ShortsAccessory="Shorts",LeftShoeAccessory="LeftShoe",RightShoeAccessory="RightShoe",DressSkirtAccessory="DressSkirt",EyebrowAccessory="Eyebrow",EyelashAccessory="Eyelash"}
local total,mapped=0,0
for _,item in ipairs(Enum.AvatarAssetType:GetEnumItems()) do
 local target=expected[item.Name] or "Unknown"
 if expected[item.Name] then mapped=mapped+1 end
 local actual=a:GetAccessoryType(item)
 assert(actual==Enum.AccessoryType[target],item.Name.." conversion")
 assert(a.GetAccessoryType(Enum.AvatarAssetType:FromValue(item.Value))==actual)
 assert(a:GetAccessoryType(Enum.AvatarAssetType:FromName(item.Name))==actual)
 total=total+1
end
assert(total==45 and mapped==19,"official enum completeness")
local hair=a:GetAccessoryType(Enum.AvatarAssetType.HairAccessory)
local x=Instance.new("Accessory");x.AccessoryType=hair;assert(x.AccessoryType==Enum.AccessoryType.Hair)
local d=Instance.new("AccessoryDescription");d.AccessoryType=a:GetAccessoryType(Enum.AvatarAssetType.ShirtAccessory);assert(d.AccessoryType==Enum.AccessoryType.Shirt)
assert(not pcall(function() a:GetAccessoryType("Hat") end))
assert(not pcall(function() a:GetAccessoryType(8) end))
assert(not pcall(function() a:GetAccessoryType({Name="Hat",Value=8,EnumType=Enum.AvatarAssetType}) end))
assert(not pcall(function() a:GetAccessoryType(Enum.BundleType.BodyParts) end))
assert(not pcall(function() a:GetAccessoryType(Enum.AvatarAssetType) end))
assert(not pcall(function() a:GetAccessoryType(Enum.AccessoryType.Hat) end))
assert(not pcall(function() a:GetAccessoryType() end))
assert(not pcall(function() a:GetAccessoryType(Enum.AvatarAssetType.Hat,0) end))
assert(not pcall(function() a.GetAccessoryType=nil end))
x:Destroy();d:Destroy()
""";
var server=new GameScript{Source=body+"\nprint(\"LOCAL_AVATAR_EDITOR_SERVER_OK\")"};scene.Scripts.Add(server);
var node=new SceneNode{Type="Script",Name="AvatarEditorClient",RunContext="Client"};scene.Workspace.Children.Add(node);
var client=new GameScript{Id=node.Id,Name=node.Name,Source=body+"\nprint(\"LOCAL_AVATAR_EDITOR_CLIENT_OK\")"};scene.Scripts.Add(client);
var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);runtime.RunAll();
if(!logs.Contains("LOCAL_AVATAR_EDITOR_SERVER_OK")||!logs.Contains("LOCAL_AVATAR_EDITOR_CLIENT_OK"))throw new Exception(string.Join(" | ",logs));
logs.Clear();runtime.RunAll();if(!logs.Contains("LOCAL_AVATAR_EDITOR_SERVER_OK")||!logs.Contains("LOCAL_AVATAR_EDITOR_CLIENT_OK"))throw new Exception("restart: "+string.Join(" | ",logs));
Console.WriteLine("LOCAL_AVATAR_EDITOR_SERVICE_OK");

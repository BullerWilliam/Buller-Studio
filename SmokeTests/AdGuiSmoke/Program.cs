using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
const string authoring = """
local part=Instance.new('Part',workspace); part.Name='AdSurface'
local ad=Instance.new('AdGui',part); ad.Name='PlacementPanel'
assert(ad.ClassName=='AdGui' and ad.Parent==part and ad:IsA('SurfaceGuiBase') and ad:IsA('LayerCollector') and ad:IsA('GuiBase2d'))
assert(ad.AdShape==Enum.AdShape.HorizontalRectangle and not ad.EnableVideoAds and ad.FallbackImage=='')
local shapeChanges,videoChanges,imageChanges=0,0,0
ad:GetPropertyChangedSignal('AdShape'):Connect(function() shapeChanges=shapeChanges+1 end)
ad:GetPropertyChangedSignal('EnableVideoAds'):Connect(function() videoChanges=videoChanges+1 end)
ad:GetPropertyChangedSignal('FallbackImage'):Connect(function() imageChanges=imageChanges+1 end)
ad.EnableVideoAds=true; ad.FallbackImage='rbxassetid://424242'
task.wait(); assert(shapeChanges==0 and videoChanges==1 and imageChanges==1,'changed property signals')
-- AdShape has one documented enum value, so a valid write is necessarily equal.
ad:SetProperty('AdShape',Enum.AdShape.HorizontalRectangle)
SetProperty(ad,'EnableVideoAds',true); ad.FallbackImage='rbxassetid://424242'
task.wait(); assert(shapeChanges==0 and videoChanges==1 and imageChanges==1,'equal writes silent')
ad.EnableVideoAds=false; ad.FallbackImage='rbxassetid://515151'
task.wait(); assert(shapeChanges==0 and videoChanges==2 and imageChanges==2,'second after-frame changes')
assert(not pcall(function() ad.AdShape='Circle' end) and not pcall(function() ad.EnableVideoAds='true' end))
assert(not pcall(function() ad.FallbackImage=123 end),'ContentId is stored as a string reference')
assert(ad.Status==nil and not pcall(function() ad.Status='Active' end),'no fabricated ad-serving status')
assert(not pcall(function() ad.FallbackImageContent={Uri='rbxassetid://1'} end),'Content object not implemented')
assert(rawget(ad,'AdShape')==nil and rawget(ad,'EnableVideoAds')==nil and rawget(ad,'FallbackImage')==nil)
local copy=ad:Clone(); copy.Name='AdCopy'; copy.Parent=part
assert(copy.AdShape==ad.AdShape and copy.EnableVideoAds==ad.EnableVideoAds and copy.FallbackImage==ad.FallbackImage)
print('ADGUI_AUTHORING_OK')
""";
await Run(scene, authoring, "ADGUI_AUTHORING_OK");
var folder=Path.Combine(Path.GetTempPath(),"buller-adgui-"+Guid.NewGuid().ToString("N"));
scene.ProjectPath=folder;
try
{
    await GameProjectStore.SaveAsync(scene);
    var loaded=await GameProjectStore.LoadAsync(folder);
    await Run(loaded,"""
local part=workspace.AdSurface
local ad=part.PlacementPanel
local clone=part.AdCopy
assert(ad.ClassName=='AdGui' and ad.Parent==part)
assert(ad.AdShape==Enum.AdShape.HorizontalRectangle and not ad.EnableVideoAds and ad.FallbackImage=='rbxassetid://515151')
assert(clone.AdShape==ad.AdShape and clone.EnableVideoAds==ad.EnableVideoAds and clone.FallbackImage==ad.FallbackImage)
assert(ad.Status==nil and not pcall(function() ad.Status='Active' end),'no status after disk reload')
print('ADGUI_DISK_RELOAD_OK')
""", "ADGUI_DISK_RELOAD_OK");
}
finally { if (Directory.Exists(folder)) Directory.Delete(folder,true); }

static Task Run(GameProject project,string source,string sentinel)
{
    project.Scripts.Clear();
    var script=new GameScript { Source=source }; project.Scripts.Add(script);
    var logs=new List<string>(); var runtime=new LuaXRuntime(project,output:logs.Add);
    runtime.Run(script.Id); for(var frame=0;frame<10;frame++) runtime.Update(.1f);
    if(!logs.Contains(sentinel))throw new Exception($"Expected {sentinel}; logs: {string.Join(Environment.NewLine,logs)}");
    Console.WriteLine(sentinel); return Task.CompletedTask;
}

using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;

var project = new GameProject();
var player = new SceneNode { Type = "Player", Name = "LocalPlayer" };
var playerGui = new SceneNode { Type = "PlayerGui", Name = "PlayerGui" };
var screenGui = new SceneNode { Type = "ScreenGui", Name = "ScreenGui" };
var query = new SceneNode { Type = "StyleQuery", Name = "Query" };
query.StyleQuery = new StyleQueryData { Conditions = new Dictionary<string, SceneAttributeValue>
{
    ["PreferredTextSize"] = new() { Type = "String", StringValue = "Large" },
    ["MinSize"] = new() { Type = "String", StringValue = "not-a-vector" },
    ["MaxSize"] = null!
} };
screenGui.Children.Add(query);
playerGui.Children.Add(screenGui);
player.Children.Add(playerGui);
project.Players.Children.Add(player);
GameProjectStore.EnsureProject(project);
project = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(project))!;
GameProjectStore.EnsureProject(project);
project.Scripts.Add(new GameScript { Source = """
local q=game.Players.LocalPlayer.PlayerGui.ScreenGui.Query
local made=Instance.new("StyleQuery")
assert(made:IsA("StyleQuery") and made:IsA("Instance") and made.IsActive==false,"Instance.new detached StyleQuery")
assert(q:GetCondition("PreferredTextSize")==nil and q:GetCondition("MinSize")==nil and q:GetCondition("MaxSize")==nil,"invalid persisted conditions normalized")
assert(q:IsA("StyleQuery"),"constructor/inheritance")
assert(q.IsActive==false,"empty query inactive")
q:SetCondition("PreferredInput","KeyboardAndMouse")
q:SetConditions({ViewportDisplaySize="Medium",ReducedMotionEnabled=false})
assert(q:GetCondition("PreferredInput")=="KeyboardAndMouse")
local all=q:GetConditions()
assert(all.ViewportDisplaySize=="Medium" and all.ReducedMotionEnabled==false,"typed conditions")
q:SetCondition("PreferredTextSize","Large")
q:SetCondition("PreferredInput","Bogus")
q:SetCondition("MinSize",Vector2.new(1,1))
assert(q:GetCondition("PreferredTextSize")==nil and q:GetCondition("PreferredInput")=="KeyboardAndMouse","invalid values ignored")
assert(q.IsActive==true,"rendered geometry provider satisfies MinSize")
local detached=q:Clone()
detached.Parent=nil
assert(detached.IsActive==false,"missing rendered PlayerGui ancestry returns false")
q:SetCondition("MinSize",nil)
q:SetCondition("MinSize",Vector2.new(200,100))
assert(q.IsActive==true,"rendered geometry provider satisfies MinSize")
q:SetCondition("MaxSize",Vector2.new(200,100))
assert(q.IsActive==false,"rendered geometry provider rejects MaxSize")
q:SetCondition("MaxSize",nil)
q:SetCondition("AspectRatioRange",NumberRange.new(2,3))
assert(q.IsActive==true,"rendered geometry provider satisfies AspectRatioRange")
q:SetCondition("MinSize",nil)
q:SetCondition("AspectRatioRange",NumberRange.new(1,2))
assert(q.IsActive==false,"AspectRatioRange upper bound is exclusive")
q:SetCondition("AspectRatioRange",nil)
q:SetConditions({ViewportDisplaySize="Small"})
assert(q:GetCondition("AspectRatioRange")==nil and q:GetCondition("ViewportDisplaySize")=="Small")
local clone=q:Clone()
assert(clone:GetCondition("ViewportDisplaySize")=="Small" and clone:GetCondition("PreferredInput")=="KeyboardAndMouse","clone persistence")
assert(q:GetProperty("IsActive")==q.IsActive)
assert(not pcall(function() q.IsActive=true end),"IsActive must be read-only")
assert(not pcall(function() q:SetProperty("IsActive",true) end))
made:SetCondition("ReducedMotionEnabled",false); assert(made.IsActive==false)
print("STYLE_QUERY_OK")
"""});
var logs = new List<string>();
var runtime = new LuaXRuntime(project, output: logs.Add);
runtime.SetLocalGuiGeometryProvider(_ => [0, 0, 200, 100]);
runtime.Run(project.Scripts[0].Id);
if (!logs.Contains("STYLE_QUERY_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
var reloaded = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(project, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(reloaded);
reloaded.Scripts.Clear();
var verify = new GameScript { Source = """
local q=game.Players.LocalPlayer.PlayerGui.ScreenGui.Query
assert(q:GetCondition("PreferredInput")=="KeyboardAndMouse" and q:GetCondition("ViewportDisplaySize")=="Small")
assert(q:GetCondition("ReducedMotionEnabled")==false and q:GetCondition("AspectRatioRange")==nil)
print("STYLE_QUERY_RELOAD_OK")
""" };
reloaded.Scripts.Add(verify);
var reloadedLogs = new List<string>();
new LuaXRuntime(reloaded, output: reloadedLogs.Add).Run(verify.Id);
if (!reloadedLogs.Contains("STYLE_QUERY_RELOAD_OK")) throw new Exception(string.Join(Environment.NewLine, reloadedLogs));
Console.WriteLine("STYLE_QUERY_OK");

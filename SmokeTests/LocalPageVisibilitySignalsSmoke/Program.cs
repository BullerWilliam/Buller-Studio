using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var player=new SceneNode {Type="Player",Name="LocalPlayer"};
var pg=new SceneNode {Type="PlayerGui",Name="PlayerGui"};
var screen=new SceneNode {Type="ScreenGui",Name="Screen"};
var parent=new SceneNode {Type="Frame",Name="Panel"};
var layout=new SceneNode {Type="UIPageLayout",Name="Pages"};
var first=new SceneNode {Type="Frame",Name="First",LayoutOrder=1};
var second=new SceneNode {Type="Frame",Name="Second",LayoutOrder=2};
layout.Children.Add(new SceneNode {Type="Folder",Name="PageEnter"});
parent.Children.AddRange([layout,first,second]);
screen.Children.Add(parent);
pg.Children.Add(screen);
player.Children.Add(pg);
scene.Players.Children.Add(player);
var script=new GameScript {Source="""
local p=game.Players.LocalPlayer.PlayerGui.Screen.Panel.Pages
assert(typeof(p.PageEnter)=="RBXScriptSignal" and typeof(p.PageLeave)=="RBXScriptSignal","missing page visibility events")
assert(p:FindFirstChild("PageEnter")~=nil)
p.PageEnter:Connect(function(page,...) assert(select("#",...)==0); print("E:"..page.Name) end)
local once
once=p.PageEnter:Connect(function(page)
    print("D:"..page.Name)
    once:Disconnect()
end)
p.PageLeave:Connect(function(page,...) assert(select("#",...)==0); print("L:"..page.Name) end)
print("PAGE_EVENTS_READY")
"""};
var jump=new GameScript {Source="game.Players.LocalPlayer.PlayerGui.Screen.Panel.Pages:JumpToIndex(1)"};
scene.Scripts.AddRange([script,jump]);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene,output:logs.Add);
SceneNode? rendered=first;
Func<SceneNode,SceneNode,SceneNode?> provider=(owner,container)=>owner==layout&&container==parent?rendered:throw new Exception("Wrong renderer query.");
typeof(LuaXRuntime).GetMethod("SetLocalPageVisibilityProvider")?.Invoke(runtime,[provider]);
runtime.Run(script.Id);
if(!logs.Contains("PAGE_EVENTS_READY"))throw new Exception(string.Join(Environment.NewLine,logs));
void Tick(){for(int i=0;i<4;i++)runtime.Update(.025f);}
void Check(params string[] expected)
{
    if(!logs.Where(x=>x.StartsWith("E:")||x.StartsWith("L:")).SequenceEqual(expected))throw new Exception(string.Join(Environment.NewLine,logs));
}
Tick();
Check();
runtime.Run(jump.Id);
Tick();
Check();
rendered=second;
Tick();
Check("L:First","E:Second");
rendered=null;
Tick();
Check("L:First","E:Second","L:Second");
rendered=second;
Tick();
Check("L:First","E:Second","L:Second","E:Second");
if(logs.Count(x=>x=="D:Second")!=1)throw new Exception("Disconnected listener fired again.");
Console.WriteLine("LOCAL_PAGE_VISIBILITY_SIGNALS_OK");

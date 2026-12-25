using BullerStudio.Models; using BullerStudio.Services;
var project=new GameProject();var panel=new SceneNode{Type="Frame",Name="Panel"};var flex=new SceneNode{Type="UIFlexItem",Name="Flex"};panel.Children.Add(flex);project.Gui.Children[0].Children.Add(panel);
var script=new GameScript{Source="""
local f=game.StarterGui.ScreenGui.Panel.Flex
assert(f.FlexMode==Enum.UIFlexMode.None and f.GrowRatio==0 and f.ShrinkRatio==0,"UIFlex defaults")
f.FlexMode=Enum.UIFlexMode.Custom
f.GrowRatio=2
f.ShrinkRatio=3
assert(f.FlexMode==Enum.UIFlexMode.Custom and f.GrowRatio==2 and f.ShrinkRatio==3,"direct UIFlex assignment")
f:SetProperty("GrowRatio",4)
assert(f.GrowRatio==4 and f:GetProperty("GrowRatio")==4,"SetProperty GrowRatio")
local clone=f:Clone();assert(clone.FlexMode=="Custom" and clone.GrowRatio==4 and clone.ShrinkRatio==3,"UIFlex clone")
print("LOCAL_UI_FLEX_RUNTIME_OK")
"""};project.Scripts.Add(script);var logs=new List<string>();var runtime=new LuaXRuntime(project,output:logs.Add);runtime.Run(script.Id);runtime.Update(.05f);if(!logs.Contains("LOCAL_UI_FLEX_RUNTIME_OK"))throw new Exception(string.Join("\n",logs));
var folder=Path.Combine(Path.GetTempPath(),"buller-flex-"+Guid.NewGuid().ToString("N"));project.ProjectPath=folder;
try { await GameProjectStore.SaveAsync(project); var loaded=await GameProjectStore.LoadAsync(folder); var saved=GameProjectStore.Flatten(loaded).Single(n=>n.Id==flex.Id); if(saved.FlexMode!="Custom"||saved.GrowRatio!=4||saved.ShrinkRatio!=3)throw new Exception("UIFlex persistence lost properties"); }
finally { if(Directory.Exists(folder))Directory.Delete(folder,true); }
Console.WriteLine("LOCAL_UI_FLEX_RUNTIME_OK");

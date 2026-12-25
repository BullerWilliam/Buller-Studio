using BullerStudio.Models; using BullerStudio.Services;
var project=new GameProject();var label=new SceneNode{Type="TextLabel",Name="Label",Text="Hello",TextScaled=true};var constraint=new SceneNode{Type="UITextSizeConstraint",Name="Constraint",MinTextSize=8,MaxTextSize=24};label.Children.Add(constraint);project.Gui.Children[0].Children.Add(label);
var script=new GameScript{Source="""
local c=game.StarterGui.ScreenGui.Label.Constraint
assert(c.MinTextSize==8 and c.MaxTextSize==24,"UIText defaults")
local minChanges,maxChanges=0,0
c:GetPropertyChangedSignal("MinTextSize"):Connect(function(...) assert(select("#",...)==0);minChanges=minChanges+1 end)
c:GetPropertyChangedSignal("MaxTextSize"):Connect(function(...) assert(select("#",...)==0);maxChanges=maxChanges+1 end)
c.MinTextSize=12
c.MaxTextSize=36
assert(c.MinTextSize==12 and c.MaxTextSize==36 and c:GetProperty("MaxTextSize")==36,"direct UIText constraint assignment "..c.MinTextSize.."/"..c.MaxTextSize.."/"..c:GetProperty("MaxTextSize"))
assert(minChanges==1 and maxChanges==1)
c.MinTextSize=12;c.MaxTextSize=36;assert(minChanges==1 and maxChanges==1)
c:SetProperty("MinTextSize",40)
assert(c.MinTextSize==40 and c.MaxTextSize==40 and minChanges==2 and maxChanges==2,"min clamps max")
c:SetProperty("MaxTextSize",10)
assert(c.MaxTextSize==40 and maxChanges==2,"max clamps to min")
assert(not pcall(function() c.MinTextSize=math.huge end))
local clone=c:Clone();assert(clone.MinTextSize==40 and clone.MaxTextSize==40,"UIText clone")
print("LOCAL_UI_TEXT_SIZE_RUNTIME_OK")
"""};project.Scripts.Add(script);var logs=new List<string>();var runtime=new LuaXRuntime(project,output:logs.Add);runtime.Run(script.Id);runtime.Update(.05f);if(!logs.Contains("LOCAL_UI_TEXT_SIZE_RUNTIME_OK"))throw new Exception(string.Join("\n",logs));
var folder=Path.Combine(Path.GetTempPath(),"buller-textconstraint-"+Guid.NewGuid().ToString("N"));project.ProjectPath=folder;
try { await GameProjectStore.SaveAsync(project); var loaded=await GameProjectStore.LoadAsync(folder); var saved=GameProjectStore.Flatten(loaded).Single(n=>n.Id==constraint.Id); if(saved.MinTextSize!=40||saved.MaxTextSize!=40)throw new Exception("UIText persistence lost bounds"); }
finally { if(Directory.Exists(folder))Directory.Delete(folder,true); }
Console.WriteLine("LOCAL_UI_TEXT_SIZE_RUNTIME_OK");

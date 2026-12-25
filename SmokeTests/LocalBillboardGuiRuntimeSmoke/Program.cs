using BullerStudio.Models; using BullerStudio.Services;
var project=new GameProject();var model=new SceneNode{Type="Model",Name="Model"};var part=new SceneNode{Type="Part",Name="Part"};var billboard=new SceneNode{Type="BillboardGui",Name="Billboard",Adornee=part.Id};model.Children.AddRange([part,billboard]);project.Workspace.Children.Add(model);
var script=new GameScript{Source="""
local b=workspace.Model.Billboard
assert(b.AlwaysOnTop==false and b.MaxDistance==0,"Billboard defaults "..b.MaxDistance)
b.AlwaysOnTop=true
b.MaxDistance=250
b.StudsOffset=Vector3.new(1,2,3)
assert(b.AlwaysOnTop==true and b.MaxDistance==250 and b.StudsOffset==Vector3.new(1,2,3),"direct Billboard authoring")
assert(b.Adornee==workspace.Model.Part,"typed Adornee reference")
local changes=0;b:GetPropertyChangedSignal("Adornee"):Connect(function(...) assert(select("#",...)==0);changes=changes+1 end)
b.Adornee=nil;assert(b.Adornee==nil and b:GetProperty("Adornee")==nil and changes==1)
b.Adornee=workspace.Model.Part;assert(b.Adornee==workspace.Model.Part and changes==2)
b.Adornee=workspace.Model.Part;assert(changes==2)
assert(not pcall(function() b.Adornee=workspace.Model end))
b:SetProperty("MaxDistance",300)
assert(b:GetProperty("MaxDistance")==300,"Billboard SetProperty")
local clone=b:Clone();assert(clone.AlwaysOnTop and clone.MaxDistance==300 and clone.StudsOffset==b.StudsOffset,"Billboard clone")
print("LOCAL_BILLBOARD_GUI_RUNTIME_OK")
"""};project.Scripts.Add(script);var logs=new List<string>();var runtime=new LuaXRuntime(project,output:logs.Add);runtime.Run(script.Id);runtime.Update(.05f);if(!logs.Contains("LOCAL_BILLBOARD_GUI_RUNTIME_OK"))throw new Exception(string.Join("\n",logs));
var folder=Path.Combine(Path.GetTempPath(),"buller-billboard-"+Guid.NewGuid().ToString("N"));project.ProjectPath=folder;
try { await GameProjectStore.SaveAsync(project); var loaded=await GameProjectStore.LoadAsync(folder); var saved=GameProjectStore.Flatten(loaded).Single(n=>n.Id==billboard.Id); if(!saved.AlwaysOnTop||saved.MaxDistance!=300||saved.StudsOffset[0]!=1||saved.Adornee!=part.Id)throw new Exception("Billboard persistence lost properties"); }
finally { if(Directory.Exists(folder))Directory.Delete(folder,true); }
Console.WriteLine("LOCAL_BILLBOARD_GUI_RUNTIME_OK");

using BullerStudio.Models; using BullerStudio.Services;
var project=new GameProject();var part=new SceneNode{Type="Part",Name="Part"};var surface=new SceneNode{Type="SurfaceGui",Name="Surface"};part.Children.Add(surface);project.Workspace.Children.Add(part);
var script=new GameScript{Source="""
local s=workspace.Part.Surface
assert(s.Face=="Front" and s.PixelsPerStud==50 and s.SizingMode=="PixelsPerStud","Surface defaults")
s.Face=Enum.NormalId.Top
s.PixelsPerStud=80
s.SizingMode=Enum.SurfaceGuiSizingMode.FixedSize
s.ZOffset=2.5
assert(s.Face=="Top" and s.PixelsPerStud==80 and s.SizingMode=="FixedSize" and s.ZOffset==2.5,"direct Surface authoring")
s:SetProperty("ZOffset",4)
assert(s:GetProperty("ZOffset")==4,"Surface SetProperty")
local c=0;s:GetPropertyChangedSignal("Adornee"):Connect(function(...) assert(select("#",...)==0);c=c+1 end)
s.Adornee=workspace.Part;assert(s.Adornee==workspace.Part and s:GetProperty("Adornee")==workspace.Part and c==1)
s.Adornee=workspace.Part;assert(c==1)
s.Adornee=nil;assert(s.Adornee==nil and c==2)
s.Adornee=workspace.Part;local clone=s:Clone();assert(clone.Face=="Top" and clone.PixelsPerStud==80 and clone.SizingMode=="FixedSize" and clone.ZOffset==4,"Surface clone")
print("LOCAL_SURFACE_GUI_RUNTIME_OK")
"""};project.Scripts.Add(script);var logs=new List<string>();var runtime=new LuaXRuntime(project,output:logs.Add);runtime.Run(script.Id);runtime.Update(.05f);if(!logs.Contains("LOCAL_SURFACE_GUI_RUNTIME_OK"))throw new Exception(string.Join("\n",logs));
var folder=Path.Combine(Path.GetTempPath(),"buller-surface-"+Guid.NewGuid().ToString("N"));project.ProjectPath=folder;
try { await GameProjectStore.SaveAsync(project); var loaded=await GameProjectStore.LoadAsync(folder); var saved=GameProjectStore.Flatten(loaded).Single(n=>n.Id==surface.Id); if(saved.Face!="Top"||saved.PixelsPerStud!=80||saved.SurfaceGuiSizingMode!="FixedSize"||saved.SurfaceGuiZOffset!=4||saved.Adornee!=part.Id)throw new Exception("Surface persistence lost properties"); }
finally { if(Directory.Exists(folder))Directory.Delete(folder,true); }
Console.WriteLine("LOCAL_SURFACE_GUI_RUNTIME_OK");

using System.IO;
using BullerStudio.Models; using BullerStudio.Services;
var project=new GameProject();var part=new SceneNode{Type="Part",Name="Part",Position=[10,20,30],Rotation=[0,0,90]};var attachment=new SceneNode{Type="Attachment",Name="Point",Position=[1,0,0]};var billboard=new SceneNode{Type="BillboardGui",Name="Billboard",Adornee=attachment.Id};var surface=new SceneNode{Type="SurfaceGui",Name="Surface"};var highlight=new SceneNode{Type="Highlight",Name="Highlight"};part.Children.AddRange([attachment,billboard,surface,highlight]);project.Workspace.Children.Add(part);
var script=new GameScript{Source="""
local b=workspace.Part.Billboard
b.Adornee=workspace.Part.Point
assert(b.Adornee==workspace.Part.Point,"Attachment Adornee reference")
local clone=b:Clone();assert(clone.Adornee==workspace.Part.Point,"Attachment Adornee clone")
assert(not pcall(function() workspace.Part.Surface.Adornee=workspace.Part.Point end),"SurfaceGui accepted Attachment")
assert(not pcall(function() workspace.Part.Highlight.Adornee=workspace.Part.Point end),"Highlight accepted Attachment")
workspace.Part.Point:Destroy()
assert(b.Adornee==nil,"Destroy did not clear Billboard Attachment reference")
print("LOCAL_BILLBOARD_ATTACHMENT_OK")
"""};project.Scripts.Add(script);
var preFolder=Path.Combine(Path.GetTempPath(),"buller-billboard-attachment-pre-"+Guid.NewGuid().ToString("N"));project.ProjectPath=preFolder;try { await GameProjectStore.SaveAsync(project); var pre=await GameProjectStore.LoadAsync(preFolder); if(GameProjectStore.Flatten(pre).Single(n=>n.Id==billboard.Id).Adornee!=attachment.Id)throw new Exception("Billboard Attachment pre-save lost reference"); } finally { if(Directory.Exists(preFolder))Directory.Delete(preFolder,true); }
var logs=new List<string>();var runtime=new LuaXRuntime(project,output:logs.Add);runtime.Run(script.Id);runtime.Update(.05f);if(!logs.Contains("LOCAL_BILLBOARD_ATTACHMENT_OK"))throw new Exception(string.Join("\n",logs));
var folder=Path.Combine(Path.GetTempPath(),"buller-billboard-attachment-"+Guid.NewGuid().ToString("N"));project.ProjectPath=folder;
try { await GameProjectStore.SaveAsync(project); var loaded=await GameProjectStore.LoadAsync(folder); var saved=GameProjectStore.Flatten(loaded).Single(n=>n.Id==billboard.Id); if(saved.Adornee!=string.Empty)throw new Exception("Destroyed Billboard Attachment reference persisted"); var savedSurface=GameProjectStore.Flatten(loaded).Single(n=>n.Id==surface.Id); var savedHighlight=GameProjectStore.Flatten(loaded).Single(n=>n.Id==highlight.Id); if(savedSurface.Adornee!=string.Empty||savedHighlight.Adornee!=string.Empty)throw new Exception("Invalid Attachment persisted on SurfaceGui/Highlight");  }
finally { if(Directory.Exists(folder))Directory.Delete(folder,true); }
Console.WriteLine("LOCAL_BILLBOARD_ATTACHMENT_OK");

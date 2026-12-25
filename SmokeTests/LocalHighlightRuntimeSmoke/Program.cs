using BullerStudio.Models;
using BullerStudio.Services;
using System.IO;

var project=new GameProject();
var lua=new GameScript {Source="""
local target=Instance.new("Part",workspace);target.Name="Target"
local h=Instance.new("Highlight",workspace);h.Name="Marker"
local fill,outline,adornee=0,0,0
h:GetPropertyChangedSignal("FillColor"):Connect(function(...) assert(select("#",...)==0);fill=fill+1 end)
h:GetPropertyChangedSignal("OutlineTransparency"):Connect(function(...) assert(select("#",...)==0);outline=outline+1 end)
h:GetPropertyChangedSignal("Adornee"):Connect(function(...) assert(select("#",...)==0);adornee=adornee+1 end)
local color=Color3.fromRGB(10,20,30)
h.FillColor=color;assert(h.FillColor==color and h:GetProperty("FillColor")==color and fill==1)
h.FillColor=color;assert(fill==1)
h.OutlineTransparency=.1;assert(math.abs(h.OutlineTransparency-.1)<.00001 and outline==1)
h:SetProperty("OutlineTransparency",.1);assert(outline==1)
h.Adornee=target;assert(h.Adornee==target and h:GetProperty("Adornee")==target and adornee==1)
h.Adornee=target;assert(adornee==1)
assert(not pcall(function() h.FillColor={} end) and fill==1)
assert(not pcall(function() h.Adornee=Instance.new("Folder",workspace) end))
h.Adornee=nil;assert(h.Adornee==nil and adornee==2)
h.Adornee=target;assert(adornee==3)
local clone=h:Clone();assert(clone.FillColor==color and clone.Adornee==target);clone:Destroy()
target:Destroy();assert(h.Adornee==nil and adornee==4)
assert(not pcall(function() h.Adornee=target end))
print("LOCAL_HIGHLIGHT_RUNTIME_OK")
"""};
project.Scripts.Add(lua);
var logs=new List<string>();new LuaXRuntime(project,output:logs.Add).Run(lua.Id);
if(!logs.Contains("LOCAL_HIGHLIGHT_RUNTIME_OK"))throw new Exception(string.Join("\n",logs));
var path=Path.Combine(Path.GetTempPath(),"buller-highlight-"+Guid.NewGuid().ToString("N"));project.ProjectPath=path;
try {
 await GameProjectStore.SaveAsync(project);var loaded=await GameProjectStore.LoadAsync(path);
 var h=GameProjectStore.Flatten(loaded).Single(n=>n.Type=="Highlight");
 if(h.FillColor!="#0A141E"||Math.Abs(h.OutlineTransparency-.1f)>.0001||h.Adornee!="")throw new Exception("Highlight saved state.");
} finally {if(Directory.Exists(path))Directory.Delete(path,true);}
Console.WriteLine("LOCAL_HIGHLIGHT_RUNTIME_OK");

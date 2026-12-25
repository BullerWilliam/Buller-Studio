using BullerStudio.Models;using BullerStudio.Services;using System.IO;
var project=new GameProject();var s=new GameScript{Source="""
local p=Instance.new("Part",workspace);p.Name="Lights"
for _,class in ipairs({"PointLight","SpotLight","SurfaceLight"}) do
 local l=Instance.new(class,p);assert(l:IsA("Light"))
 local changes=0;l:GetPropertyChangedSignal("Brightness"):Connect(function(...) assert(select("#",...)==0);changes=changes+1 end)
 l.Brightness=2.5;assert(l.Brightness==2.5 and l:GetProperty("Brightness")==2.5 and changes==1)
 l.Brightness=2.5;assert(changes==1)
 l.Range=36;assert(l.Range==36 and l:GetProperty("Range")==36)
 local color=Color3.fromRGB(20,40,60);l.Color=color;assert(l.Color==color and l:GetProperty("Color")==color)
 l.Enabled=false;assert(not l.Enabled and not l:GetProperty("Enabled"))
 assert(not pcall(function() l.Color={} end))
 assert(not pcall(function() l.Range=math.huge end))
 if class~="PointLight" then
  l.Angle=75;l.Face=Enum.NormalId.Top;assert(l.Angle==75 and l:GetProperty("Angle")==75 and l.Face==Enum.NormalId.Top)
 end
 local c=l:Clone();assert(c.Color==color and c.Range==36 and c.Brightness==2.5 and not c.Enabled);c:Destroy()
end
print("LOCAL_LIGHT_RUNTIME_OK")
"""};
project.Scripts.Add(s);var logs=new List<string>();new LuaXRuntime(project,output:logs.Add).Run(s.Id);if(!logs.Contains("LOCAL_LIGHT_RUNTIME_OK"))throw new Exception(string.Join("\n",logs));
var path=Path.Combine(Path.GetTempPath(),"buller-lights-"+Guid.NewGuid().ToString("N"));project.ProjectPath=path;try{await GameProjectStore.SaveAsync(project);var loaded=await GameProjectStore.LoadAsync(path);var lights=GameProjectStore.Flatten(loaded).Where(SceneNodeTypes.IsLight).ToArray();if(lights.Length!=3||lights.Any(n=>n.Color!="#14283C"||n.Range!=36||n.Brightness!=2.5f||n.Enabled||n.Type!="PointLight"&&(n.Face!="Top"||n.Angle!=75)))throw new Exception("Light disk state.");}finally{if(Directory.Exists(path))Directory.Delete(path,true);}Console.WriteLine("LOCAL_LIGHT_RUNTIME_OK");

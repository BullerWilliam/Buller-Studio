using System.IO;using BullerStudio.Models;using BullerStudio.Services;
var scene=new GameProject();var logs=new List<string>();var script=new GameScript{Source="""
local c=Instance.new("NavigationMeshConfiguration",workspace)
assert(c.ClassName=="NavigationMeshConfiguration" and c:IsA("Instance") and c.Parent==workspace)
assert(c.AgentHeight==5 and c.AgentRadius==2 and c.AgentMaxSlopeAngle==45 and c.AgentMaxStepHeight==1 and c.SupportedMaterials=="")
local hits=0;c:GetPropertyChangedSignal("AgentRadius"):Connect(function()hits=hits+1 end)
c.AgentHeight=6;c.AgentRadius=2.5;c.AgentMaxSlopeAngle=55;c.AgentMaxStepHeight=1.2;c.SupportedMaterials="Grass,Concrete"
assert(c:GetProperty("AgentHeight")==6 and c.AgentRadius==2.5 and c.AgentMaxSlopeAngle==55 and math.abs(c.AgentMaxStepHeight-1.2)<.00001 and c.SupportedMaterials=="Grass,Concrete")
c.AgentRadius=2.5;task.wait(.01);assert(hits==1,"Navigation radius dedup")
assert(not pcall(function()c.AgentRadius=-1 end));assert(not pcall(function()c.AgentHeight=math.huge end));assert(not pcall(function()c.SupportedMaterials=3 end));assert(c.AgentRadius==2.5)
local copy=c:Clone();assert(copy.AgentRadius==2.5 and copy.SupportedMaterials=="Grass,Concrete")
print("NAV_CONFIG_OK")
"""};scene.Scripts.Add(script);var rt=new LuaXRuntime(scene,output:logs.Add);rt.Run(script.Id);for(var i=0;i<6;i++)rt.Update(.05f);if(!logs.Contains("NAV_CONFIG_OK"))throw new Exception(string.Join(" | ",logs));var n=GameProjectStore.Flatten(scene).Single(x=>x.Type=="NavigationMeshConfiguration");if(n.NavigationAgentHeight!=6||n.NavigationSupportedMaterials!="Grass,Concrete")throw new Exception("sync failed");var path=Path.Combine(Path.GetTempPath(),"navcfg-"+Guid.NewGuid().ToString("N"));scene.ProjectPath=path;try{await GameProjectStore.SaveAsync(scene);var loaded=await GameProjectStore.LoadAsync(path);var saved=GameProjectStore.Flatten(loaded).Single(x=>x.Type=="NavigationMeshConfiguration");if(saved.NavigationAgentMaxSlopeAngle!=55||saved.NavigationAgentRadius!=2.5f||saved.NavigationSupportedMaterials!="Grass,Concrete")throw new Exception("load failed");}finally{Directory.Delete(path,true);}Console.WriteLine("NAV_CONFIG_OK");

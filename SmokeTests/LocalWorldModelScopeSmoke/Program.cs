using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript { Source="""
local g=game.StarterGui.ScreenGui
local a=Instance.new("ViewportFrame",g);a.Name="ViewportA"
local b=Instance.new("ViewportFrame",g);b.Name="ViewportB"
local w1=Instance.new("WorldModel",a); w1.Name="WorldA"
local w2=Instance.new("WorldModel",b); w2.Name="WorldB"
assert(w1.Parent==a and w2.Parent==b and w1:IsA("WorldRoot") and w1:IsA("Model"),"world model hierarchy")
local function part(parent,name,x)
 local p=Instance.new("Part",parent);p.Name=name;p.Anchored=true;p.Size=Vector3.new(2,2,2);p.CFrame=CFrame.new(x,0,0);return p
end
local worldPart=part(workspace,"WorldProbe",0)
local target1=part(w1,"TargetA",0)
local target2=part(w2,"TargetB",0)
local query=part(w1,"Query",0.5)
query.CanCollide=false;query.CanQuery=false
assert(target1.Parent==w1 and target2.Parent==w2 and query.Parent==w1,"world model child hierarchy")
local origin=Vector3.new(-10,0,0);local direction=Vector3.new(20,0,0)
assert(workspace:Raycast(origin,direction).Instance==worldPart)
assert(w1:Raycast(origin,direction).Instance==target1)
assert(w2:Raycast(origin,direction).Instance==target2)
local function only(list,part) assert(#list==1 and list[1]==part,"wrong world query result") end
only(w1:GetPartBoundsInBox(CFrame.new(),Vector3.new(5,5,5)),target1)
only(w2:GetPartBoundsInRadius(Vector3.zero,3),target2)
only(w1:GetPartsInPart(query),target1)
assert(#w1:GetPartsInPart(worldPart)==0,"cross-root overlap source")
assert(#w2:GetPartsInPart(query)==0,"cross-root viewport overlap source")
local detached=Instance.new("Part");detached.Size=Vector3.new(4,4,4);detached.CFrame=CFrame.identity
assert(#w1:GetPartsInPart(detached)==0,"detached query source")
local params=RaycastParams.new();params.FilterType=Enum.RaycastFilterType.Include;params.FilterDescendantsInstances={target2}
assert(w1:Raycast(origin,direction,params)==nil,"filter cannot escape world")
local clone=w1:Clone();assert(clone:IsA("WorldModel") and clone.TargetA~=target1)
assert(clone:Raycast(origin,direction).Instance==clone.TargetA,"detached WorldModel query")
clone:Destroy()
target2:Destroy()
assert(#w2:GetPartsInPart(target2)==0,"destroyed query source")
assert(w2:Raycast(origin,direction)==nil,"destroyed part not queried")
print("LOCAL_WORLDMODEL_SCOPE_OK")
"""};
scene.Scripts.Add(lua);var logs=new List<string>();
new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.Contains("LOCAL_WORLDMODEL_SCOPE_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
var path=Path.Combine(Path.GetTempPath(),"buller-worldmodel-"+Guid.NewGuid().ToString("N"));
scene.ProjectPath=path;
try
{
  await GameProjectStore.SaveAsync(scene);
  var restored=await GameProjectStore.LoadAsync(path);
  var verify=new GameScript{Source="""
local a=game.StarterGui.ScreenGui.ViewportA.WorldA
assert(a:IsA("WorldRoot") and a:Raycast(Vector3.new(-10,0,0),Vector3.new(20,0,0)).Instance==a.TargetA)
assert(#a:GetPartsInPart(workspace.WorldProbe)==0)
print("LOCAL_WORLDMODEL_RELOAD_OK")
"""};
  restored.Scripts.Add(verify);logs.Clear();new LuaXRuntime(restored,output:logs.Add).Run(verify.Id);
  if(!logs.Contains("LOCAL_WORLDMODEL_RELOAD_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
}
finally{if(Directory.Exists(path))Directory.Delete(path,true);}
Console.WriteLine("LOCAL_WORLDMODEL_SCOPE_OK");

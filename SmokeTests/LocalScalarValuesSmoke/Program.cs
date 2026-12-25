using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
local cases={
 {"BoolValue",false,true,false,"false"},
 {"NumberValue",0,10.25,-2.5,"10"},
 {"StringValue","","hello","東京 øvelse",33}
}
for _,case in ipairs(cases) do
 local className,default,first,second,invalid=table.unpack(case)
 local v=Instance.new(className,workspace); v.Name=className.."Test"
 assert(v:IsA("ValueBase") and v.Parent==workspace and v.Value==default,"constructor "..className)
 local child=Instance.new("Folder",v); child.Name="Value"
 assert(v:FindFirstChild("Value")==child and v.Value==default,"property precedence")
 local changes, properties = {},0
 v.Changed:Connect(function(value,...) assert(select("#",...)==0);changes[#changes+1]=value end)
 v:GetPropertyChangedSignal("Value"):Connect(function(...) assert(select("#",...)==0);properties=properties+1 end)
 v.Value=first
 assert(v.Value==first and v:GetProperty("Value")==first,"immediate direct "..className)
 v.Value=first
 v:SetProperty("Value",second)
 assert(v.Value==second and v:GetProperty("Value")==second,"immediate explicit "..className)
 v:SetProperty("Value",second)
 v.Value=invalid
 assert(v.Value==second,"invalid direct "..className)
 v:SetProperty("Value",invalid)
 assert(v.Value==second,"invalid method "..className)
 if className=="NumberValue" then v.Value=math.huge;v:SetProperty("Value",0/0);assert(v.Value==second,"nonfinite") end
 assert(#changes==2 and changes[1]==first and changes[2]==second and properties==2,"exact change payload and count "..className)
 task.wait(.05)
 assert(#changes==2 and properties==2 and v.Value==second,"no frame duplicate "..className)
 local clone=v:Clone()
 assert(clone.Value==second and clone:FindFirstChild("Value")~=nil,"clone "..className)
 clone.Value=first
 assert(clone.Value==first and v.Value==second,"independent clone "..className)
 clone:Destroy()
end
print("LOCAL_SCALAR_VALUES_OK")
""" };
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene,output:logs.Add);
runtime.Run(lua.Id);
for(int i=0;i<20;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_SCALAR_VALUES_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
var path=Path.Combine(Path.GetTempPath(),"buller-scalar-"+Guid.NewGuid().ToString("N"));
scene.ProjectPath=path;
try
{
    await GameProjectStore.SaveAsync(scene);
    var restored=await GameProjectStore.LoadAsync(path);
    var b=restored.Workspace.Children.Single(n=>n.Name=="BoolValueTest");
    var n=restored.Workspace.Children.Single(n=>n.Name=="NumberValueTest");
    var t=restored.Workspace.Children.Single(n=>n.Name=="StringValueTest");
    if(b.BooleanValue||n.NumberValue!=-2.5||t.StringValueText!="東京 øvelse")throw new Exception("save/load scalar values");
    var verify=new GameScript { Source="""
assert(workspace.BoolValueTest.Value==false and workspace.NumberValueTest.Value==-2.5 and workspace.StringValueTest.Value=="東京 øvelse")
print("LOCAL_SCALAR_VALUES_RELOAD_OK")
""" };
    restored.Scripts.Add(verify);logs.Clear();new LuaXRuntime(restored,output:logs.Add).Run(verify.Id);
    if(!logs.Contains("LOCAL_SCALAR_VALUES_RELOAD_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
}
finally {if(Directory.Exists(path))Directory.Delete(path,true);}
Console.WriteLine("LOCAL_SCALAR_VALUES_OK");

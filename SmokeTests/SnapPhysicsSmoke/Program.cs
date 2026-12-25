using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;
var scene=new GameProject();var driver=new SceneNode{Type="Part",Name="Driver",Position=[0,0,0],Size=[2,2,2],Anchored=true};var follower=new SceneNode{Type="Part",Name="Follower",Position=[2,2,1],Size=[2,2,2]};var snap=new SceneNode{Type="Snap",Name="Snap",Part0=driver.Id,Part1=follower.Id,Part0OffsetPosition=[0,0,0],Part1OffsetPosition=[0,0,0],Part0OffsetRotation=[0,0,0],Part1OffsetRotation=[0,0,0]};driver.Children.Add(snap);scene.Workspace.Children.AddRange([driver,follower]);var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);var script=new GameScript{Source="""
local s=workspace.Driver.Snap
local created=Instance.new("Snap")
assert(created.ClassName=="Snap" and created.Parent==nil and created:IsA("JointInstance"))
created:Destroy()
assert(s:IsA("JointInstance"))
s.C0=CFrame.new(1,2,3);s.C1=CFrame.new(-1,0,2)
local c0,c1=s:GetProperty("C0"),s:GetProperty("C1")
assert(c0.Position.X==1 and c0.Position.Y==2 and c0.Position.Z==3)
assert(c1.Position.X==-1 and c1.Position.Y==0 and c1.Position.Z==2)
print("SNAP_FRAMES_OK")
"""};scene.Scripts.Add(script);runtime.Run(script.Id);for(var i=0;i<10;i++)runtime.Update(.05f);if(!logs.Contains("SNAP_FRAMES_OK"))throw new Exception(string.Join(" | ",logs));
if(!snap.Part0OffsetPosition.SequenceEqual(new float[]{1,2,3})||!snap.Part1OffsetPosition.SequenceEqual(new float[]{-1,0,2}))throw new Exception("Snap frames did not sync.");var physics=new PhysicsSimulationService(scene,_=>{});physics.Step(.05f);driver.Position=[5,0,0];physics.Step(.05f);if(Math.Abs(follower.Position[0]-7)>.01||Math.Abs(follower.Position[1]-2)>.01||Math.Abs(follower.Position[2]-1)>.01)throw new Exception($"Snap alignment failed [{string.Join(",",follower.Position)}]");var clone=GameProjectStore.CloneSubtree(driver,out _)!;if(clone.Children.Single(n=>n.Type=="Snap").Part0!=clone.Id)throw new Exception("Snap clone remap failed.");runtime.DestroyFromPhysics(follower);if(snap.Part1.Length!=0)throw new Exception("Snap endpoint cleanup failed.");var path=Path.Combine(Path.GetTempPath(),"buller-snap-"+Guid.NewGuid().ToString("N"));scene.ProjectPath=path;try{await GameProjectStore.SaveAsync(scene);var loaded=await GameProjectStore.LoadAsync(path);if(loaded.Workspace.Children.Single(n=>n.Name=="Driver").Children.Single(n=>n.Type=="Snap").Part1.Length!=0)throw new Exception("Snap reload retained destroyed endpoint.");}finally{if(Directory.Exists(path))Directory.Delete(path,true);}Console.WriteLine("Snap physics smoke passed.");

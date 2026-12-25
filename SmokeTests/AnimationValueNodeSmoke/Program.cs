using System.IO;
using System.Text.Json;using BullerStudio.Models;using BullerStudio.Services;
var scene=new GameProject();var script=new GameScript{Source="""
local n=Instance.new("AnimationValueNodeDefinition",workspace)
assert(n.ClassName=="AnimationValueNodeDefinition" and n:IsA("Instance") and not n:IsA("AnimationNodeDefinition"))
assert(n.NodeId=="" and n.NodeType==Enum.AnimationValueNodeType.Invalid)
local hits=0;n:GetPropertyChangedSignal("NodeType"):Connect(function() hits=hits+1 end)
n.NodeId="LocalValue";n.NodeType=Enum.AnimationValueNodeType.Expression
assert(n.NodeId=="LocalValue" and n:GetProperty("NodeType")==Enum.AnimationValueNodeType.Expression)
n.NodeType=Enum.AnimationValueNodeType.Expression
assert(not pcall(function() n.NodeType=Enum.AnimationNodeType.ClipNode end))
assert(n.NodeType==Enum.AnimationValueNodeType.Expression and n.AddInputPin==nil)
task.wait(.01);assert(hits==1,"NodeType signal dedup")
print("ANIMATION_VALUE_NODE_OK")
"""};scene.Scripts.Add(script);var logs=new List<string>();var rt=new LuaXRuntime(scene,output:logs.Add);rt.Run(script.Id);for(var i=0;i<5;i++)rt.Update(.05f);if(!logs.Contains("ANIMATION_VALUE_NODE_OK"))throw new Exception(string.Join(" | ",logs));var node=GameProjectStore.Flatten(scene).Single(n=>n.Type=="AnimationValueNodeDefinition");if(node.AnimationNodeId!="LocalValue"||node.AnimationNodeType!="Expression")throw new Exception("value node typed state failed id="+node.AnimationNodeId+" type="+node.AnimationNodeType);var clone=GameProjectStore.CloneSubtree(node,out _)!;if(clone.AnimationNodeId!="LocalValue"||clone.AnimationNodeType!="Expression")throw new Exception("clone failed");var path=Path.Combine(Path.GetTempPath(),"anim-value-"+Guid.NewGuid().ToString("N"));scene.ProjectPath=path;await GameProjectStore.SaveAsync(scene);var loaded=await GameProjectStore.LoadAsync(path);if(GameProjectStore.Flatten(loaded).Single(n=>n.Type=="AnimationValueNodeDefinition").AnimationNodeType!="Expression")throw new Exception("load failed");Directory.Delete(path,true);Console.WriteLine("AnimationValueNode smoke passed.");

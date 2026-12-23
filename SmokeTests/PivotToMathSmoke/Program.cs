using BullerStudio.Models;
using BullerStudio.Services;
var model = new SceneNode { Type="Model", Position=[10,20,30], Rotation=[25,40,65], HasModelPivot=true };
var part = new SceneNode { Type="Part", Position=[13,24,25], Rotation=[15,-20,45] };
var attachment = new SceneNode { Type="Attachment", Position=[1,2,3], Rotation=[4,5,6] };
part.Children.Add(attachment);
model.Children.Add(part);
InstancePivotMath.TryFrame(model.Position,model.Rotation,out var start);
InstancePivotMath.TryFrame(part.Position,part.Rotation,out var original);
InstancePivotMath.TryFrame([30,-5,2],[-29,78,43],out var goal);
if(!CFrameDirection.TryCompose(start,original,true,out var relative) || !CFrameDirection.TryCompose(goal,relative,false,out var expected)) throw new Exception("compose");
bool Frame(SceneNode n,out float[] f)=> SceneModelService.TryGetPivotFrame(n,out f);
if(!PivotToMath.TryMove(model,goal,Frame))throw new Exception("move");
Check(model,goal); Check(part,expected);
if(!attachment.Position.SequenceEqual(new float[]{1,2,3})||!attachment.Rotation.SequenceEqual(new float[]{4,5,6}))throw new Exception("attachment");
if(!PivotToMath.TryMove(model,start,Frame))throw new Exception("return");
Check(part,original);
var invalid=(float[])goal.Clone();invalid[3]=3;
if(PivotToMath.TryMove(model,invalid,Frame))throw new Exception("nonrigid");
Check(model,start);
InstancePivotMath.TryFrame([1000001,0,0],[0,0,0],out var beyond);
if(PivotToMath.TryMove(model,beyond,Frame))throw new Exception("bounds");
Check(part,original);
foreach (var rotation in new float[][] {[90,25,40],[-90,25,40],[89.99f,25,40],[10,70,-55]})
{
    InstancePivotMath.TryFrame([3,5,8],rotation,out var desired);
    if (!PivotToMath.TryMove(part,desired,Frame))throw new Exception("part pivot");
    Check(part,desired);
}
var primaryModel=new SceneNode{Type="Model"};
var primary=new SceneNode{Type="Part",Position=[12,13,14],Rotation=[16,23,71]};
primaryModel.Children.Add(primary);primaryModel.PrimaryPart=primary.Id;
var nested=new SceneNode{Type="Model"};
var nestedPart=new SceneNode{Type="Part",Position=[25,17,13],Rotation=[11,22,33],Size=[2,3,4]};
nested.Children.Add(nestedPart);primaryModel.Children.Add(nested);
Frame(primaryModel,out var oldPrimary);Frame(nested,out var oldNested);Frame(nestedPart,out var oldNestedPart);
CFrameDirection.TryCompose(oldPrimary,oldNested,true,out var nestedRelative);
CFrameDirection.TryCompose(oldPrimary,oldNestedPart,true,out var nestedPartRelative);
CFrameDirection.TryCompose(goal,nestedRelative,false,out var nextNested);
CFrameDirection.TryCompose(goal,nestedPartRelative,false,out var nextNestedPart);
if(!PivotToMath.TryMove(primaryModel,goal,Frame)||!nested.HasModelPivot)throw new Exception("primary nested");
Check(primaryModel,goal);Check(primary,goal);Check(nested,nextNested);Check(nestedPart,nextNestedPart);
var beforePrimary=(float[])primary.Position.Clone();
nestedPart.Position=[float.NaN,0,0];
if(PivotToMath.TryMove(primaryModel,start,Frame)||!primary.Position.SequenceEqual(beforePrimary))throw new Exception("atomic reject");
Console.WriteLine("PIVOT_TO_MATH_OK");
void Check(SceneNode n,float[] expect){Frame(n,out var f);if(!f.Zip(expect).All(pair=>Math.Abs(pair.First-pair.Second)<.002f))throw new Exception(string.Join(",",f)+" != "+string.Join(",",expect));}

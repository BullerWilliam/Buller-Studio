using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();var lua=new GameScript{Source="""
local function v(x,y,z) return Vector3.new(x,y,z) end
local function same(a,b,label)
    assert(typeof(a)=="CFrame" and (a.Position-b.Position).Magnitude<.001 and (a.RightVector-b.RightVector).Magnitude<.001 and (a.UpVector-b.UpVector).Magnitude<.001 and (a.LookVector-b.LookVector).Magnitude<.001,label)
end
local p=Instance.new("Part",workspace);p.Name="OffsetPart";p.Size=v(4,6,8);p.Anchored=true
assert(typeof(p.PivotOffset)=="CFrame","PivotOffset missing")
same(p.PivotOffset,CFrame.new(),"default identity")
local base=CFrame.new(12,-7,4)*CFrame.Angles(.3,.4,-.7);p.CFrame=base
local offset=CFrame.new(2,-1,3)*CFrame.Angles(-.2,.15,.6);local changes,frameChanges=0,0
p:GetPropertyChangedSignal("PivotOffset"):Connect(function() changes=changes+1 end);p:GetPropertyChangedSignal("CFrame"):Connect(function() frameChanges=frameChanges+1 end)
p.PivotOffset=offset;same(p:GetProperty("PivotOffset"),offset,"typed property");same(p.CFrame,base,"offset must not move body");same(p:GetPivot(),base*offset,"composed pivot")
p.PivotOffset=offset;assert(changes==1 and frameChanges==0)
local goal=CFrame.new(-9,18,31)*CFrame.Angles(.9,-.6,.2);p:PivotTo(goal);same(p:GetPivot(),goal,"move pivot")
same(p.CFrame,goal*offset:Inverse(),"physical body moved using inverse offset");assert(frameChanges==1)
local attach=Instance.new("Attachment",p);attach.Position=v(1,2,3)
assert((attach.WorldPosition-p.CFrame:PointToWorldSpace(v(1,2,3))).Magnitude<.001)
local worldBefore=p.CFrame;p:SetProperty("PivotOffset",CFrame.new());same(p.CFrame,worldBefore,"clearing offset keeps body");same(p:GetPivot(),worldBefore,"identity cleared")
assert(not pcall(function() p.PivotOffset={} end));assert(not pcall(function() p.PivotOffset=CFrame.new(10000000,0,0) end));same(p.PivotOffset,CFrame.new(),"invalid atomic")
p.PivotOffset=offset
local copy=p:Clone();same(copy.PivotOffset,offset,"clone offset");copy.PivotOffset=CFrame.new();same(p.PivotOffset,offset,"independent");copy:Destroy()
local model=Instance.new("Model",workspace);model.Name="PivotModel";p:SetProperty("Parent",model);model:SetProperty("PrimaryPart",p)
local other=Instance.new("Part",model);other.Name="Second";other.Size=v(2,2,2);other.CFrame=CFrame.new(8,5,0)*CFrame.Angles(.1,.2,.3)
same(model:GetPivot(),p:GetPivot(),"primary pivot");same(model.WorldPivot,p:GetPivot(),"world pivot")
local relative=model:GetPivot():ToObjectSpace(other.CFrame);local newGoal=CFrame.new(21,9,-12)*CFrame.Angles(.8,.3,-.4)
model:PivotTo(newGoal);same(model:GetPivot(),newGoal,"model moved pivot");same(p.CFrame,newGoal*offset:Inverse(),"primary body");same(other.CFrame,newGoal*relative,"other body")
local boxFrame,boxSize=model:GetBoundingBox();assert((boxFrame.RightVector-newGoal.RightVector).Magnitude<.001 and boxSize.X>0,"bounds orientation")
local oldPivot=model:GetPivot();model:ScaleTo(2);same(model:GetPivot(),oldPivot,"scale preserves primary pivot")
assert((p.PivotOffset.Position-offset.Position*2).Magnitude<.001 and model:GetScale()==2)
local newOffset=CFrame.new(3,0,0);p.PivotOffset=newOffset;same(model:GetPivot(),p.CFrame*newOffset,"live primary pivot update")
local named=Instance.new("Folder",p);named.Name="PivotOffset";same(p.PivotOffset,newOffset,"reserved property")
print("LOCAL_PART_PIVOT_OFFSET_OK")
"""};scene.Scripts.Add(lua);var logs=new List<string>();new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.Contains("LOCAL_PART_PIVOT_OFFSET_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;GameProjectStore.EnsureProject(restored);restored.Scripts.Clear();
var reload=new GameScript{Source="""
local m=workspace.PivotModel;local p=m.OffsetPart
assert(p.PivotOffset.Position==Vector3.new(3,0,0) and m.PrimaryPart==p)
local goal=CFrame.new(4,5,6)*CFrame.Angles(.2,.3,.4);m:PivotTo(goal);assert((m:GetPivot().Position-goal.Position).Magnitude<.001 and (p.CFrame.Position-(goal*p.PivotOffset:Inverse()).Position).Magnitude<.001)
print("LOCAL_PART_PIVOT_OFFSET_RELOAD_OK")
"""};restored.Scripts.Add(reload);logs.Clear();new LuaXRuntime(restored,output:logs.Add).Run(reload.Id);if(!logs.Contains("LOCAL_PART_PIVOT_OFFSET_RELOAD_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_PART_PIVOT_OFFSET_OK");Console.WriteLine("LOCAL_PART_PIVOT_OFFSET_RELOAD_OK");

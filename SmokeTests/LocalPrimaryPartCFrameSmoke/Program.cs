using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;

var project=new GameProject();var test=new GameScript{Source="""
local function near(v,w) assert(typeof(v)=="Vector3" and (v-w).Magnitude<.001,tostring(v).." vs "..tostring(w)) end
local function frame(a,b)
    assert(typeof(a)=="CFrame")
    near(a.Position,b.Position);near(a.RightVector,b.RightVector);near(a.UpVector,b.UpVector);near(a.LookVector,b.LookVector)
end
local m=Instance.new("Model",workspace);m.Name="LegacyFrameModel"
local p=Instance.new("Part",m);p.Name="PrimaryBody";p.Anchored=true;p.CFrame=CFrame.new(12,-5,9)*CFrame.Angles(.3,.4,-.7)
local nested=Instance.new("Model",m);nested.Name="Nested"
local q=Instance.new("Part",nested);q.Name="Secondary";q.Anchored=true;q.CFrame=CFrame.new(8,3,-12)*CFrame.Angles(.8,.5,-.4)
q.PivotOffset=CFrame.new(1,2,-3)*CFrame.Angles(.3,-.6,.4)
assert(type(m.GetPrimaryPartCFrame)=="function" and type(m.SetPrimaryPartCFrame)=="function","legacy primary frame methods missing")
assert(not pcall(function() m:GetPrimaryPartCFrame() end));assert(not pcall(function() m:SetPrimaryPartCFrame(CFrame.new()) end))
m.PrimaryPart=p;nested.PrimaryPart=q
frame(m:GetPrimaryPartCFrame(),p.CFrame)
local offset=CFrame.new(2,-3,4)*CFrame.Angles(.4,-.2,.7);p.PivotOffset=offset
frame(m:GetPrimaryPartCFrame(),p.CFrame);frame(m:GetPivot(),p.CFrame*offset)
p.Position=Vector3.new(-5,9,13);p.Rotation=Vector3.new(35,-25,19)
frame(m:GetPrimaryPartCFrame(),p.CFrame)
local relative=p.CFrame:ToObjectSpace(q.CFrame)
local changed=0;p:GetPropertyChangedSignal("CFrame"):Connect(function() changed=changed+1 end)
local target=CFrame.new(-15,8,20)*CFrame.Angles(.5,.4,-.7)
m:SetPrimaryPartCFrame(target)
frame(p.CFrame,target);frame(m:GetPrimaryPartCFrame(),target);frame(m:GetPivot(),target*offset);frame(q.CFrame,target*relative);frame(nested:GetPivot(),q.CFrame*q.PivotOffset);assert(changed==1)
local target2=CFrame.new(24,-9,30)*CFrame.Angles(-.9,.2,.3)
m:SetPrimaryPartCFrame(target2);frame(p.CFrame,target2);frame(q.CFrame,target2*relative);assert(changed==2)
for _,bad in ipairs({{},Vector3.zero,CFrame.new(2000000,0,0)}) do assert(not pcall(function() m:SetPrimaryPartCFrame(bad) end)) end
assert(not pcall(function() m:GetPrimaryPartCFrame(1) end));assert(not pcall(function() m:SetPrimaryPartCFrame() end))
frame(p.CFrame,target2);frame(q.CFrame,target2*relative);assert(changed==2)
m:SetPrimaryPartCFrame(m:GetPrimaryPartCFrame());frame(p.CFrame,target2);assert(changed==2,"idempotence")
local clone=m:Clone();assert(clone.PrimaryPart==clone.PrimaryBody);frame(clone:GetPrimaryPartCFrame(),target2)
clone:SetPrimaryPartCFrame(CFrame.new(100,50,20));frame(clone.PrimaryBody.CFrame,CFrame.new(100,50,20));frame(p.CFrame,target2);clone:Destroy()
q.Parent=workspace;m.PrimaryPart=q
assert(not pcall(function() m:GetPrimaryPartCFrame() end))
q.Parent=nested;m.PrimaryPart=p;nested.PrimaryPart=q;frame(m:GetPrimaryPartCFrame(),p.CFrame)
local named=Instance.new("Folder",m);named.Name="GetPrimaryPartCFrame";frame(m:GetPrimaryPartCFrame(),p.CFrame)
local limit=Instance.new("Model",workspace);local first=Instance.new("Part",limit);local second=Instance.new("Part",limit)
first.CFrame=CFrame.new(0,0,0);second.CFrame=CFrame.new(10,0,0);limit.PrimaryPart=first
assert(not pcall(function() limit:SetPrimaryPartCFrame(CFrame.new(999999,0,0)) end));frame(first.CFrame,CFrame.new(0,0,0));frame(second.CFrame,CFrame.new(10,0,0));limit:Destroy()

print("LOCAL_PRIMARY_PART_CFRAME_OK")
"""};project.Scripts.Add(test);var logs=new List<string>();new LuaXRuntime(project,output:logs.Add).Run(test.Id);
if(!logs.Contains("LOCAL_PRIMARY_PART_CFRAME_OK"))throw new Exception(string.Join(Environment.NewLine,logs));Console.WriteLine("LOCAL_PRIMARY_PART_CFRAME_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(project,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;GameProjectStore.EnsureProject(restored);restored.Scripts.Clear();
var reload=new GameScript{Source="""
local m=workspace.LegacyFrameModel;local p=m.PrimaryBody;local q=m.Nested.Secondary
assert(m.PrimaryPart==p and m.Nested.PrimaryPart==q,"reload primary references")
local relative=p.CFrame:ToObjectSpace(q.CFrame);local goal=CFrame.new(6,7,8)*CFrame.Angles(.5,-.3,.2)
m:SetPrimaryPartCFrame(goal)
assert((m:GetPrimaryPartCFrame().Position-goal.Position).Magnitude<.001,"reload primary frame")
assert((m:GetPivot().Position-(goal*p.PivotOffset).Position).Magnitude<.001,"reload pivot frame")
assert((q.CFrame.Position-(goal*relative).Position).Magnitude<.001,"reload secondary frame")
p:Destroy();assert(not pcall(function() m:GetPrimaryPartCFrame() end))
print("LOCAL_PRIMARY_PART_CFRAME_RELOAD_OK")
"""};restored.Scripts.Add(reload);logs.Clear();new LuaXRuntime(restored,output:logs.Add).Run(reload.Id);
if(!logs.Contains("LOCAL_PRIMARY_PART_CFRAME_RELOAD_OK"))throw new Exception(string.Join(Environment.NewLine,logs));Console.WriteLine("LOCAL_PRIMARY_PART_CFRAME_RELOAD_OK");

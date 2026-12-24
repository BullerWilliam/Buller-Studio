using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();var lua=new GameScript{Source="""
local function v(x,y,z) return Vector3.new(x,y,z) end
local function near(a,b) assert((a-b).Magnitude<.0005,"unexpected geometry "..tostring(a).." vs "..tostring(b)) end
local m=Instance.new("Model",workspace);m.Name="ResizeModel"
local p=Instance.new("Part",m);p.Name="ResizePart";p:SetProperty("Size",v(4,6,8));p.Anchored=true;m.PrimaryPart=p
assert(type(p.Resize)=="function","BasePart Resize missing")
assert(p.ResizeIncrement==1 and p:GetProperty("ResizeIncrement")==1 and typeof(p.ResizeableFaces)=="Faces")
assert(p.ResizeableFaces==Faces.new(Enum.NormalId.Right,Enum.NormalId.Top,Enum.NormalId.Back,Enum.NormalId.Left,Enum.NormalId.Bottom,Enum.NormalId.Front))
assert(not pcall(function() p.ResizeableFaces=Faces.new() end));assert(not pcall(function() p:SetProperty("ResizeIncrement",2) end))
local f=CFrame.new(12,-7,4)*CFrame.Angles(.3,.4,-.7);p.CFrame=f
local normals={Right=v(1,0,0),Left=v(-1,0,0),Top=v(0,1,0),Bottom=v(0,-1,0),Back=v(0,0,1),Front=v(0,0,-1)}
local counts={Size=0,Position=0,CFrame=0}
for name,_ in pairs(counts) do p:GetPropertyChangedSignal(name):Connect(function() counts[name]=counts[name]+1 end) end
for name,n in pairs(normals) do
    local before=p.CFrame;local old=p.Size;local width=math.abs(old:Dot(n));local opposite=before:PointToWorldSpace(n*(-width/2))
    assert(p:Resize(Enum.NormalId[name],2));local after=p.CFrame;local new=old+v(math.abs(n.X)*2,math.abs(n.Y)*2,math.abs(n.Z)*2)
    near(p.Size,new);near(after.Position,before:PointToWorldSpace(n));near(after:PointToWorldSpace(n*(-(width+2)/2)),opposite)
    near(after.RightVector,before.RightVector);near(after.UpVector,before.UpVector);near(after.LookVector,before.LookVector)
    near(m:GetPivot().Position,after.Position)
    assert(p:Resize(Enum.NormalId[name],-2));near(p.Size,old);near(p.CFrame.Position,before.Position)
end
assert(counts.Size==12 and counts.Position==12 and counts.CFrame==12)
local before=p.CFrame;local size=p.Size
assert(not p:Resize(Enum.NormalId.Right,0));assert(not p:Resize(Enum.NormalId.Right,.5));assert(not p:Resize(Enum.NormalId.Left,-size.X));assert(not p:Resize(Enum.NormalId.Left,10000000));assert(not p:Resize("Unknown",1))
assert(p.Size==size and p.CFrame==before and counts.Size==12)
assert(not pcall(function() p:Resize(Enum.NormalId.Top) end));assert(not pcall(function() p:Resize(Enum.NormalId.Top,"2") end))
local other=Instance.new("Part",m);other.Name="Other";other.CFrame=CFrame.new(100,0,0);other.Anchored=true
local joint=Instance.new("WeldConstraint",p);joint.Part0=p;joint.Part1=other;assert(not p:Resize(Enum.NormalId.Top,2));joint:Destroy()
local truss=Instance.new("TrussPart",workspace);assert(not truss:Resize(Enum.NormalId.Top,2));truss:Destroy()
local clone=p:Clone();assert(clone:Resize(Enum.NormalId.Top,1));assert(p.Size==size);clone:Destroy();assert(not pcall(function() clone:Resize(Enum.NormalId.Top,1) end))
local attach=Instance.new("Attachment",p);attach.Position=v(1,2,3)
local saved=attach.WorldPosition
assert(p:Resize(Enum.NormalId.Top,2));near(attach.WorldPosition,saved+f.UpVector)
near(p.Size,v(4,8,8));near(p.CFrame.Position,f:PointToWorldSpace(v(0,1,0)))
local hit=workspace:Raycast(p.CFrame:PointToWorldSpace(v(0,10,0)),p.CFrame.UpVector*-20);assert(hit and hit.Instance==p);near(hit.Position,p.CFrame:PointToWorldSpace(v(0,4,0)))
local w=Instance.new("WedgePart",workspace);w.Name="ResizeWedge";w.Size=v(4,4,4);w.CFrame=CFrame.new(0,0,0);assert(w:Resize(Enum.NormalId.Top,2));near(w.Size,v(4,6,4));near(w.Position,v(0,1,0))
local cw=Instance.new("CornerWedgePart",workspace);cw.Name="ResizeCorner";cw:SetProperty("Size",v(4,4,4));cw.CFrame=CFrame.new(30,0,0)
local nestedCalled=0;cw:GetPropertyChangedSignal("Size"):Connect(function() nestedCalled=nestedCalled+1;assert(not cw:resize(Enum.NormalId.Top,2)) end)
assert(cw:resize(Enum.NormalId.Left,2));near(cw.Size,v(6,4,4));near(cw.Position,v(29,0,0));assert(nestedCalled==1)
local terrain=workspace.Terrain;terrain:FillRegion(Region3.new(v(80,0,0),v(84,4,4)),4,Enum.Material.Grass)
local cell=terrain:GetChildren()[1];assert(cell and not cell:Resize(Enum.NormalId.Top,1));assert(terrain:CountCells()==1)
local named=Instance.new("Folder",p);named.Name="Resize";assert(type(p.Resize)=="function")
print("LOCAL_PART_RESIZE_OK")
"""};
scene.Scripts.Add(lua);var logs=new List<string>();new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.Contains("LOCAL_PART_RESIZE_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;GameProjectStore.EnsureProject(restored);
var reload=new GameScript{Source="""
local p=workspace.ResizeModel.ResizePart;assert(p.Size==Vector3.new(4,8,8));assert(p.ResizeIncrement==1);assert(workspace.ResizeWedge.Size==Vector3.new(4,6,4));assert(p:Resize(Enum.NormalId.Top,-2));assert(p.Size==Vector3.new(4,6,8))
print("LOCAL_PART_RESIZE_RELOAD_OK")
"""};
restored.Scripts.Clear();restored.Scripts.Add(reload);logs.Clear();new LuaXRuntime(restored,output:logs.Add).Run(reload.Id);
if(!logs.Contains("LOCAL_PART_RESIZE_RELOAD_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_PART_RESIZE_OK");Console.WriteLine("LOCAL_PART_RESIZE_RELOAD_OK");

using System.Numerics;
using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();var lua=new GameScript{Source="""
assert(Enum.PartType and Enum.PartType.Wedge and Enum.PartType.CornerWedge,"PartType enum missing")
local function v(x,y,z) return Vector3.new(x,y,z) end
local p=Instance.new("Part",workspace);p.Name="ShapePart";p.Size=v(4,4,4);p.Position=v(0,0,0);p.Anchored=true
assert(p.Shape==Enum.PartType.Block and p:GetProperty("Shape")==Enum.PartType.Block)
local calls=0;p:GetPropertyChangedSignal("Shape"):Connect(function() calls=calls+1 end)
local function shape(value) p.Shape=value;assert(p.Shape==value and p:GetProperty("Shape")==value and p.ClassName=="Part" and p:IsA("Part") and not p:IsA("WedgePart")) end
local function hit(x,z,y)
    local h=workspace:Raycast(v(x,10,z),v(0,-20,0));assert(h and h.Instance==p and math.abs(h.Position.Y-y)<.0001,"wrong ray geometry")
end
hit(0,0,2)
shape(Enum.PartType.Wedge);assert(calls==1);shape(Enum.PartType.Wedge);assert(calls==1);hit(0,-1,-1);hit(0,1,1)
assert((p:GetClosestPointOnSurface(v(0,2,-2))-v(0,0,0)).Magnitude<.0001)
shape(Enum.PartType.CornerWedge);assert(calls==2);hit(1,1,-1);hit(-1,1,1)
assert((p:GetClosestPointOnSurface(v(2,2,0))-v(0,0,0)).Magnitude<.0001)
shape(Enum.PartType.Ball);hit(0,0,2);hit(1,0,math.sqrt(3))
shape(Enum.PartType.Cylinder);hit(1,0,2)
shape(Enum.PartType.Block);hit(1,0,2);assert(calls==5)
p:SetProperty("Shape",Enum.PartType.Wedge);assert(calls==6 and p.Shape==Enum.PartType.Wedge);hit(0,-1,-1)
assert(not pcall(function() p.Shape="Fake" end));assert(not pcall(function() p.Shape=3 end));assert(p.Shape==Enum.PartType.Wedge and calls==6)
assert(not pcall(function() p:SetProperty("Shape",false) end));assert(calls==6)
local named=Instance.new("Folder",p);named.Name="Shape";assert(p.Shape==Enum.PartType.Wedge)
local copy=p:Clone();assert(copy.Shape==Enum.PartType.Wedge and copy.ClassName=="Part");copy.Shape=Enum.PartType.CornerWedge;assert(p.Shape==Enum.PartType.Wedge);copy:Destroy()
local f=CFrame.new(12,-7,4)*CFrame.Angles(.3,.4,-.7);p.CFrame=f
assert((p:GetClosestPointOnSurface(f:PointToWorldSpace(v(0,2,-2)))-f:PointToWorldSpace(v(0,0,0))).Magnitude<.0005)
print("LOCAL_PART_SHAPE_OK")
"""};
scene.Scripts.Add(lua);var logs=new List<string>();new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.Contains("LOCAL_PART_SHAPE_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
var part=scene.Workspace.Children.Single(n=>n.Name=="ShapePart");if(part.Type!="Part"||part.Shape!="Wedge")throw new Exception("Wrong persisted shape or class.");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;GameProjectStore.EnsureProject(restored);
var reload=new GameScript{Source="""
local p=workspace.ShapePart;assert(p.Shape==Enum.PartType.Wedge and p.ClassName=="Part")
local f=p.CFrame;local q=p:GetClosestPointOnSurface(f:PointToWorldSpace(Vector3.new(0,2,-2)))
assert((q-f.Position).Magnitude<.0005)
print("LOCAL_PART_SHAPE_RELOAD_OK")
"""};
restored.Scripts.Clear();restored.Scripts.Add(reload);logs.Clear();new LuaXRuntime(restored,output:logs.Add).Run(reload.Id);
if(!logs.Contains("LOCAL_PART_SHAPE_RELOAD_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
var geometry=typeof(LuaXRuntime).Assembly.GetType("BullerStudio.Services.CollisionGeometry")!;
object? Query(string method,params object[] args)=>geometry.GetMethod(method)!.Invoke(null,args);
foreach(var (type,shape) in new[]{("WedgePart","Wedge"),("CornerWedgePart","CornerWedge")})
{
    var legacy=new SceneNode{Type=type,Size=[4,6,8],Position=[3,5,-2],Rotation=[14,31,-50]};
    var canonical=new SceneNode{Type="Part",Shape=shape,Size=(float[])legacy.Size.Clone(),Position=(float[])legacy.Position.Clone(),Rotation=(float[])legacy.Rotation.Clone()};
    var random=new Random(31);for(int i=0;i<50;i++)
    {
        var probe=new Vector3((float)(random.NextDouble()*18-6),(float)(random.NextDouble()*18-4),(float)(random.NextDouble()*18-12));
        if(Vector3.Distance((Vector3)Query("ClosestPointOnSurface",legacy,probe)!,(Vector3)Query("ClosestPointOnSurface",canonical,probe)!)>1e-5)
            throw new Exception("Canonical wedge closest point disagrees with legacy geometry.");
        if(!Equals(Query("TopYAt",legacy,probe.X,probe.Z),Query("TopYAt",canonical,probe.X,probe.Z)))throw new Exception("Height query mismatch.");
        var sample=new SceneNode{Type="Part",Size=[1,1,1],Position=[probe.X,probe.Y,probe.Z]};
        if(!Equals(Query("Intersects",legacy,sample),Query("Intersects",canonical,sample))||!Equals(Query("SweepFraction",sample,legacy,1,-5f),Query("SweepFraction",sample,canonical,1,-5f)))throw new Exception("Collision/sweep mismatch.");
    }
}
Console.WriteLine("LOCAL_PART_SHAPE_OK");Console.WriteLine("LOCAL_PART_SHAPE_RELOAD_OK");Console.WriteLine("LOCAL_PART_SHAPE_LEGACY_GEOMETRY_OK");

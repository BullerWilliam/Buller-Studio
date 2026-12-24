using System.Numerics;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var camera=new SceneNode{Type="Camera",Name="Camera",Position=[100,100,100]};
camera.Children.Add(new SceneNode{Type="Folder",Name="GetPartsObscuringTarget"});
scene.Workspace.Children.Add(camera);
SceneNode Part(string name,float x,float z,float size=2,string shape="Block")=>new(){Type="Part",Name=name,Position=[x,0,z],Size=[size,size,size],Shape=shape,Anchored=true};
var first=Part("Near",10,-2);var sphere=Part("Ball",10,-5,2,"Ball");var side=Part("Side",14,-8,1.5f);var far=Part("Beyond",10,-15);
var partial=Part("Partial",10,-7);partial.Transparency=.6f;partial.CanCollide=false;
var invisible=Part("Invisible",10,-9);invisible.Transparency=1;
var noquery=Part("NoQuery",10,-9);noquery.CanCollide=false;noquery.CanQuery=false;
var ignored=new SceneNode{Type="Model",Name="Ignored"};var nested=new SceneNode{Type="Folder",Name="Nested"};nested.Children.Add(Part("Descendant",10,-10));ignored.Children.Add(nested);
var other=new SceneNode{Type="Camera",Name="OtherCamera"};scene.ReplicatedStorage.Children.Add(other);scene.ReplicatedStorage.Children.Add(Part("Storage",10,-4));
scene.Workspace.Children.AddRange([first,sphere,side,far,partial,invisible,noquery,ignored]);
var test=new GameScript{Source="""
local c=workspace.CurrentCamera
assert(type(c.GetPartsObscuringTarget)=="function","GetPartsObscuringTarget missing")
assert(c:FindFirstChild("GetPartsObscuringTarget").ClassName=="Folder")
local function check(result, expected)
    assert(#result==#expected,"count "..#result.." expected "..#expected)
    local seen={}
    for _,v in ipairs(result) do assert(v:IsA("BasePart") and not seen[v]);seen[v]=true end
    for _,v in ipairs(expected) do assert(seen[v],"missing "..v.Name) end
end
local a,b=Vector3.new(10,0,-12),Vector3.new(16,0,-12)
local hits=c:GetPartsObscuringTarget({a,b,a},{workspace.Ignored})
check(hits,{workspace.Near,workspace.Ball,workspace.Side,workspace.Partial})
check(c:GetPartsObscuringTarget({a},{workspace.Ignored,workspace.Near,workspace.Partial}),{workspace.Ball})
check(c.GetPartsObscuringTarget({a},{}),{workspace.Near,workspace.Ball,workspace.Partial,workspace.Ignored.Nested.Descendant})
check(c:GetPartsObscuringTarget({b},{workspace.Near,workspace.Ignored}),{workspace.Side})
check(c:GetPartsObscuringTarget({Vector3.new(12.5,2.4,-12)},{workspace.Ignored}),{workspace.Near})
check(c:GetPartsObscuringTarget({Vector3.new(10,0,0)},{}),{})
check(c:GetPartsObscuringTarget({},{}),{})
check(c:GetPartsObscuringTarget({a},{workspace}),{})
hits[1]=nil
check(c:GetPartsObscuringTarget({a,b},{workspace.Ignored}),{workspace.Near,workspace.Ball,workspace.Partial,workspace.Side})
workspace.Ball.Position=Vector3.new(50,0,-5)
workspace.Invisible.Transparency=0
check(c:GetPartsObscuringTarget({a},{workspace.Ignored}),{workspace.Near,workspace.Partial,workspace.Invisible})
workspace.Near.Parent=game.ReplicatedStorage
check(c:GetPartsObscuringTarget({a},{workspace.Ignored}),{workspace.Partial,workspace.Invisible})
local stale=workspace.Partial;stale:Destroy()
check(c:GetPartsObscuringTarget({a},{workspace.Ignored}),{workspace.Invisible})
for _,bad in ipairs({{[2]=a},{a,extra=a},{Vector3.new(0/0,0,0)},{1},{Vector3.new(1e38,0,0)}}) do assert(not pcall(function() c:GetPartsObscuringTarget(bad,{}) end)) end
assert(not pcall(function() c:GetPartsObscuringTarget({a},{stale}) end))
assert(not pcall(function() c:GetPartsObscuringTarget({a},{"Ignored"}) end))
assert(not pcall(function() c:GetPartsObscuringTarget({a}) end))
assert(not pcall(function() game.ReplicatedStorage.OtherCamera:GetPartsObscuringTarget({a},{}) end))
local enclosing=Instance.new("Part",workspace);enclosing.Position=Vector3.new(10,0,0);enclosing.Size=Vector3.new(2,2,2)
check(c:GetPartsObscuringTarget({Vector3.new(10,0,-.25)},{}),{enclosing})
enclosing:Destroy()
local tooMany={};for i=1,257 do tooMany[i]=a end
assert(not pcall(function() c:GetPartsObscuringTarget(tooMany,{}) end))
print("LOCAL_CAMERA_OBSCURING_OK")
"""};scene.Scripts.Add(test);
var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);
int reads=0;
Func<SceneNode,(Vector3 Position,Vector3 LookDirection,Vector3 UpDirection)?> provider=n=>{reads++;return ReferenceEquals(n,camera)?(new Vector3(10,0,0),-Vector3.UnitZ,Vector3.UnitY):null;};
runtime.SetLocalRenderedCameraPose(provider);runtime.Run(test.Id);
if(!logs.Contains("LOCAL_CAMERA_OBSCURING_OK"))throw new Exception(string.Join(" | ",logs));
runtime.SetLocalRenderedCameraPose(n=>ReferenceEquals(n,camera)?(new Vector3(100,0,0),-Vector3.UnitZ,Vector3.UnitY):null);
var moved=new GameScript{Source="""
assert(#workspace.CurrentCamera:GetPartsObscuringTarget({Vector3.new(100,0,-12)},{})==0)
print("LOCAL_CAMERA_ORIGIN_MOVED_OK")
"""};scene.Scripts.Add(moved);logs.Clear();runtime.Run(moved.Id);
if(!logs.Contains("LOCAL_CAMERA_ORIGIN_MOVED_OK"))throw new Exception(string.Join(" | ",logs));
runtime.SetLocalRenderedCameraPose(null);
var unavailable=new GameScript{Source="""
assert(not pcall(function() workspace.CurrentCamera:GetPartsObscuringTarget({Vector3.zero},{}) end))
print("LOCAL_CAMERA_OBSCURING_NO_RENDER_OK")
"""};scene.Scripts.Add(unavailable);logs.Clear();runtime.Run(unavailable.Id);
if(!logs.Contains("LOCAL_CAMERA_OBSCURING_NO_RENDER_OK"))throw new Exception(string.Join(" | ",logs));
Console.WriteLine("LOCAL_CAMERA_OBSCURING_OK");

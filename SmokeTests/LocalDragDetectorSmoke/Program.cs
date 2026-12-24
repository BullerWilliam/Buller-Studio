using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
Run(scene,"""
    local m=Instance.new("Model",workspace); m.Name="DragModel"
    local p=Instance.new("Part",m); p.Name="Base"; p.Position=Vector3.new(10,20,30)
    local a=Instance.new("Attachment",p); a.Name="Reference"; a.Position=Vector3.new(1,2,3); a.Orientation=Vector3.new(0,0,90)
    local d=Instance.new("DragDetector",p); assert(d,"create DragDetector"); d.Name="Drag"
    assert(d:IsA("ClickDetector") and d:IsA("Instance"),"inheritance")
    assert(d:GetReferenceFrame().Position==p.Position,"parent frame")
    d.ReferenceInstance=a
    assert(d:GetReferenceFrame().Position==Vector3.new(11,22,33),"attachment reference frame")
    local function near(x,y) return (x-y).Magnitude<.001 end
    d.Orientation=Vector3.new(0,0,90)
    assert(near(d.Axis,Vector3.new(-1,0,0)) and near(d.WorldAxis,Vector3.new(0,-1,0)),"orientation/world")
    d.Axis=Vector3.new(0,5,0)
    assert(near(d.Axis,Vector3.new(0,1,0)) and near(d.WorldAxis,Vector3.new(-1,0,0)),"normalized axis")
    d.SecondaryAxis=Vector3.new(1,0,0)
    assert(near(d.SecondaryAxis,Vector3.new(1,0,0)) and near(d.WorldSecondaryAxis,Vector3.new(0,1,0)),"secondary axis")
    local axisChanges=0; d:GetPropertyChangedSignal("Axis"):Connect(function() axisChanges=axisChanges+1 end)
    d.WorldAxis=Vector3.new(-1,0,0); assert(axisChanges==0,"world axis dedupe")
    d.WorldAxis=Vector3.new(0,-1,0); assert(near(d.Axis,Vector3.new(-1,0,0)) and axisChanges==1,"world primary setter")
    d.WorldSecondaryAxis=Vector3.new(-1,0,0); assert(near(d.SecondaryAxis,Vector3.new(0,1,0)),"world secondary setter")
    d.Axis=Vector3.new(0,1,0)
    d.SecondaryAxis=Vector3.new(1,0,0)
    d.DragFrame=CFrame.new(2,0,1)
    d.DragStyle=Enum.DragDetectorDragStyle.TranslateLine; d.ResponseStyle=Enum.DragDetectorResponseStyle.Custom
    d.PermissionPolicy=Enum.DragDetectorPermissionPolicy.Nobody
    d.Enabled=false; d.ApplyAtCenterOfMass=true; d.RunLocally=true
    d.MaxDragTranslation=Vector3.new(1,2,3); d.MinDragTranslation=Vector3.new(-1,-2,-3)
    d.MaxDragAngle=90; d.MinDragAngle=-45; d.TrackballRollFactor=2; d.TrackballRadialPullFactor=.5
    d.MaxForce=400; d.MaxTorque=500; d.Responsiveness=20; d.MaxActivationDistance=25
    d.KeyboardModeSwitchKeyCode=Enum.KeyCode.LeftShift
    d.ActivatedCursorIconContent=Content.fromAssetId(123); d.CursorIcon="rbxassetid://456"
    assert(d.DragFrame.Position==Vector3.new(2,0,1) and not d.Enabled and d.ApplyAtCenterOfMass and d.RunLocally and d.ResponseStyle=="Custom" and d.PermissionPolicy=="Nobody","typed settings")
    assert(d.MaxForce==400 and d.MaxTorque==500 and d.Responsiveness==20 and d.MaxActivationDistance==25 and d.TrackballRollFactor==1 and d.TrackballRadialPullFactor==.5,"numeric settings")
    assert(d.MaxDragTranslation.Y==2 and d.MinDragAngle==-45 and d.KeyboardModeSwitchKeyCode=="LeftShift" and d.ActivatedCursorIcon=="rbxassetid://123" and d.CursorIcon=="rbxassetid://456","other settings")
    assert(not pcall(function() d.Axis=Vector3.new() end) and not pcall(function() d.DragFrame=Vector3.new() end) and not pcall(function() d.DragStyle="bad" end),"typed rejects")
    local count=0; d:GetPropertyChangedSignal("MaxForce"):Connect(function() count=count+1 end)
    d.MaxForce=401; d.MaxForce=401; assert(count==1,"signal dedup")
    local c=m:Clone(); c.Name="DragCopy"; c:SetProperty("Parent",workspace)
    assert(c.Base.Drag.ReferenceInstance==c.Base.Reference,"clone remap")
    c.Base.Reference:Destroy(); assert(c.Base.Drag.ReferenceInstance==nil and c.Base.Drag:GetReferenceFrame().Position==c.Base.Position,"reference cleanup")
    p.Position=Vector3.new(12,20,30); assert(d:GetReferenceFrame().Position.X==13,"live reference")
    print("LOCAL_DRAG_DETECTOR_OK")
    ""","LOCAL_DRAG_DETECTOR_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local d=workspace.DragModel.Base.Drag
    assert(d.ReferenceInstance==workspace.DragModel.Base.Reference and d:GetReferenceFrame().Position.X==13 and d.MaxForce==401 and not d.Enabled and d.ActivatedCursorIconContent==Content.fromAssetId(123),"reload")
    assert(workspace.DragCopy.Base.Drag.ReferenceInstance==nil,"reload cleanup")
    print("LOCAL_DRAG_DETECTOR_RELOAD_OK")
    ""","LOCAL_DRAG_DETECTOR_RELOAD_OK");
static void Run(GameProject scene,string source,string sentinel)
{
    scene.Scripts.Clear();
    var script=new GameScript { Source=source };
    scene.Scripts.Add(script);
    var logs=new List<string>();
    new LuaXRuntime(scene, output: logs.Add).Run(script.Id);
    if (!logs.SequenceEqual([sentinel,$"{script.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine(sentinel);
}

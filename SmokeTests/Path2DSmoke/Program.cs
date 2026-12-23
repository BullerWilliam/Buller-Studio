using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local gui=Instance.new("ScreenGui",game:GetService("StarterGui"))
    gui.Name="PathGui"
    local frame=Instance.new("Frame",gui); frame.Name="Frame"
    frame.Size=UDim2.fromOffset(200,100)
    local p=Instance.new("Path2D",frame)
    assert(p and p.Parent==frame,"create Path2D")
    assert(p:IsA("GuiBase"),"GuiBase inheritance")
    local a=Path2DControlPoint.new(UDim2.fromOffset(0,0),UDim2.fromOffset(0,0),UDim2.fromOffset(0,100))
    local b=Path2DControlPoint.new(UDim2.fromOffset(100,0),UDim2.fromOffset(0,100),UDim2.fromOffset(0,0))
    assert(typeof(a)=="Path2DControlPoint" and a.RightTangent.Y.Offset==100,"typed control points")
    local changes=0
    p.ControlPointChanged:Connect(function() changes=changes+1 end)
    p:SetControlPoints({a,b})
    assert(#p:GetControlPoints()==2 and changes==1,"set points event")
    local at=p:GetPositionOnCurve(.5)
    assert(math.abs(at.X.Offset-50)<.001 and math.abs(at.Y.Offset-75)<.001,"cubic Bezier midpoint")
    assert(p:GetPositionOnCurve(0).X.Offset==0 and p:GetPositionOnCurve(1).X.Offset==100,"endpoints")
    p:InsertControlPoint(2,Path2DControlPoint.new(UDim2.fromOffset(25,40)))
    assert(#p:GetControlPoints()==3 and p:GetControlPoint(2).Position.Y.Offset==40,"insert")
    p:UpdateControlPoint(2,Path2DControlPoint.new(UDim2.fromOffset(30,45)))
    assert(p:GetControlPoint(2).Position.X.Offset==30,"update")
    p:RemoveControlPoint(2)
    assert(#p:GetControlPoints()==2 and changes==4,"remove")
    assert(not pcall(function() p:SetControlPoints({a,{}}) end) and #p:GetControlPoints()==2,"atomic validation")
    assert(not pcall(function() p:GetControlPoint(0) end),"index validation")
    p.Closed=true; p.Thickness=3; p.Color3=Color3.fromRGB(20,40,60); p.Visible=false; p.ZIndex=4
    assert(p.Closed and p.Thickness==3 and not p.Visible and p.ZIndex==4,"typed properties")
    assert(p:GetPositionOnCurve(1).X.Offset==100,"two points cannot close")
    p:InsertControlPoint(3,Path2DControlPoint.new(UDim2.fromOffset(150,0)))
    assert(p:GetPositionOnCurve(1).X.Offset==0,"closed endpoint")
    p:RemoveControlPoint(3)
    assert(p:GetMaxControlPoints()==100,"max control points")
    local c=p:Clone(); c.Name="Clone"; c.Parent=frame; c:RemoveControlPoint(2)
    assert(#c:GetControlPoints()==1 and #p:GetControlPoints()==2,"clone independence")
    print("PATH2D_OK")
    """, "PATH2D_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored, """
    local p=game:GetService("StarterGui").PathGui.Frame.Path2D
    assert(p.Closed and p.Thickness==3 and not p.Visible and p.ZIndex==4 and math.abs(p.Color3.B-60/255)<.0001,"restored visual props")
    assert(#p:GetControlPoints()==2 and p:GetControlPoint(1).RightTangent.Y.Offset==100,"restored points")
    assert(#p.Parent.Clone:GetControlPoints()==1,"restored clone")
    print("PATH2D_RELOAD_OK")
    """, "PATH2D_RELOAD_OK");

static void Run(GameProject scene, string source, string sentinel)
{
    scene.Scripts.Clear();
    var script = new GameScript { Source = source };
    scene.Scripts.Add(script);
    var logs = new List<string>();
    new LuaXRuntime(scene, output: logs.Add).Run(script.Id);
    if (!logs.SequenceEqual([sentinel, $"{script.Name} finished."]))
        throw new Exception(string.Join(Environment.NewLine, logs));
    Console.WriteLine(sentinel);
}

using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var part = new SceneNode { Type="MeshPart", Name="TweenPart", Position=[0,20,0], Anchored=true, Size=[2,2,2] };
scene.Workspace.Children.Add(part);
var module = new SceneNode { Type="ModuleScript", Name="TweenState" };
scene.ReplicatedStorage.Children.Add(module);
scene.Scripts.Add(new GameScript { Id=module.Id, Name=module.Name, Source="return {}" });
var logs = new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
void Run(string source)
{
    var lua = new GameScript { Source="local state=require(game.ReplicatedStorage.TweenState); local p=workspace.TweenPart; local ts=game:GetService('TweenService'); "+source };
    scene.Scripts.Add(lua); runtime.Run(lua.Id);
    if (!logs.Any(line=>line==lua.Name+" finished.")) throw new Exception(string.Join(Environment.NewLine,logs));
    if (logs.Any(line=>line.Contains("Script:",StringComparison.Ordinal))) throw new Exception(string.Join(Environment.NewLine,logs));
}
void Near(float x, float yaw)
{
    if (Math.Abs(part.Position[0]-x)>.001f || Math.Abs(part.Rotation[1]-yaw)>.005f)
        throw new Exception($"Expected physical position/yaw {x}/{yaw}; got {part.Position[0]}/{part.Rotation[1]}: {string.Join(" | ",logs)}");
}
Run("""
    local goal=CFrame.new(12,20,0)*CFrame.Angles(0,math.rad(120),0)
    local t=ts:Create(p,TweenInfo.new(.5,Enum.EasingStyle.Linear,Enum.EasingDirection.In),{CFrame=goal})
    assert(typeof(t)=='Tween','CFrame tween absent')
    state.t=t
    t.Completed:Connect(function(status) print('CFRAME_TWEEN_END',status) end)
    t:Play(); assert(t.PlaybackState=='Playing')
    print('CFRAME_TWEEN_READY')
    """);
runtime.Update(.125f); Near(3,30);
Run("assert(p.CFrame:FuzzyEq(CFrame.new(3,20,0)*CFrame.Angles(0,math.rad(30),0))); state.t:Pause(); assert(state.t.PlaybackState=='Paused')");
runtime.Update(.125f); Near(3,30);
Run("state.t:Play()"); runtime.Update(.125f); Near(6,60);
Run("state.t:Cancel(); assert(state.t.PlaybackState=='Cancelled')"); runtime.Update(.125f); Near(6,60);
if (logs.Count(line=>line=="CFRAME_TWEEN_END\tCancelled")!=1) throw new Exception(string.Join(Environment.NewLine,logs));
Run("state.t:Play()"); runtime.Update(.25f); Near(9,90); runtime.Update(.25f); Near(12,120);
if (logs.Count(line=>line=="CFRAME_TWEEN_END\tCompleted")!=1) throw new Exception(string.Join(Environment.NewLine,logs));
Run("""
    local a=ts:Create(p,TweenInfo.new(.5,Enum.EasingStyle.Linear),{CFrame=CFrame.new(0,20,0)})
    local b=ts:Create(p,TweenInfo.new(.25,Enum.EasingStyle.Linear),{CFrame=CFrame.new(20,20,0)*CFrame.Angles(0,math.rad(150),0)})
    a.Completed:Connect(function(status) print('CFRAME_REPLACED',status) end)
    a:Play(); b:Play(); assert(a.PlaybackState=='Cancelled' and b.PlaybackState=='Playing')
    local invalid=CFrame.new(0,0,0,2,0,0,0,1,0,0,0,1)
    assert(ts:Create(p,TweenInfo.new(.5),{CFrame=invalid})==nil)
    assert(ts:Create(p,TweenInfo.new(.5),{CFrame=CFrame.new(9999999,0,0)})==nil)
    local holder=Instance.new('CFrameValue',workspace); holder.Name='TweenFrameValue'; holder.Value=CFrame.identity
    local attachment=Instance.new('Attachment',p); attachment.Name='TweenAttachment'; attachment.CFrame=CFrame.identity
    ts:Create(holder,TweenInfo.new(.25,Enum.EasingStyle.Linear),{Value=CFrame.new(4,0,0)}):Play()
    ts:Create(attachment,TweenInfo.new(.25,Enum.EasingStyle.Linear),{CFrame=CFrame.new(0,4,0)}):Play()
    """);
runtime.Update(.125f); Near(16,135);
Run("assert(workspace.TweenFrameValue.Value.Position==Vector3.new(2,0,0)); assert(p.TweenAttachment.CFrame.Position==Vector3.new(0,2,0))");
runtime.Update(.125f); Near(20,150);
Run("assert(p.CFrame:FuzzyEq(CFrame.new(20,20,0)*CFrame.Angles(0,math.rad(150),0))); assert(p.TweenAttachment.CFrame.Position==Vector3.new(0,4,0)); print('CFRAME_TWEEN_TRANSFORM_OK')");
if (!logs.Contains("CFRAME_TWEEN_TRANSFORM_OK") || logs.Count(line=>line=="CFRAME_REPLACED\tCancelled")!=1) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("CFRAME_TWEEN_TRANSFORM_OK");

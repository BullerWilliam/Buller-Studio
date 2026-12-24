using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local function near(actual, expected) assert(math.abs(actual-expected)<.0001,tostring(actual)..' ~= '..tostring(expected)) end
    local function vec(actual,x,y,z) assert(typeof(actual)=='Vector3','expected vector');near(actual.X,x);near(actual.Y,y);near(actual.Z,z) end
    local model=Instance.new('Model',workspace)
    local m=Instance.new('MeshPart',model); m.Name='TransformMesh'; m.Anchored=true; m.Size=Vector3.new(2,2,2)
    local target=CFrame.new(10,20,30)*CFrame.Angles(0,math.rad(90),0)
    m.CFrame=target
    assert(m.Position==Vector3.new(10,20,30),'physical direct CFrame position')
    near(m.Rotation.Y,90)
    assert(m.CFrame:FuzzyEq(target) and m:GetProperty('CFrame'):FuzzyEq(target) and m:GetPivot():FuzzyEq(target),'getter/pivot')
    local a=Instance.new('Attachment',m); a.Position=Vector3.new(1,2,3)
    vec(a.WorldCFrame.Position,13,22,29)
    local ray=workspace:Raycast(Vector3.new(10,20,20),Vector3.new(0,0,20))
    assert(ray and ray.Instance==m,'physical raycast position')
    model:SetProperty('PrimaryPart',m)
    assert(model:GetPivot():FuzzyEq(target),'model primary pivot')
    local positionChanges,rotationChanges,cframeChanges=0,0,0
    m:GetPropertyChangedSignal('Position'):Connect(function() positionChanges=positionChanges+1 end)
    m:GetPropertyChangedSignal('Rotation'):Connect(function() rotationChanges=rotationChanges+1 end)
    m:GetPropertyChangedSignal('CFrame'):Connect(function() cframeChanges=cframeChanges+1 end)
    local next=CFrame.new(11,21,31)*CFrame.Angles(.2,.3,.4)
    m.CFrame=next
    assert(m.CFrame:FuzzyEq(next) and positionChanges==1 and rotationChanges==1 and cframeChanges==1,'one coherent direct signal per property')
    m.CFrame=next
    assert(positionChanges==1 and rotationChanges==1 and cframeChanges==1,'no-op assignment')
    m:SetProperty('CFrame',CFrame.new(12,22,32)*CFrame.Angles(0,math.pi/2,0))
    assert(positionChanges==2 and rotationChanges==2 and cframeChanges==2,'setproperty signals: '..positionChanges..','..rotationChanges..','..cframeChanges)
    m.Position=Vector3.new(14,24,34); m.Rotation=Vector3.new(0,0,0)
    assert(m.CFrame:FuzzyEq(CFrame.new(14,24,34)),'live pending transform')
    workspace:Raycast(Vector3.new(14,24,24),Vector3.new(0,0,20))
    assert(positionChanges==3 and rotationChanges==3 and cframeChanges==3,'batched position/rotation signal')
    m.CFrame=Vector3.zero; assert(m.CFrame:FuzzyEq(CFrame.new(14,24,34)),'wrong type preservation')
    m.CFrame=CFrame.new(9999999,0,0); assert(m.Position==Vector3.new(14,24,34),'range preservation')
    local child=Instance.new('Folder',m); child.Name='CFrame'
    assert(typeof(m.CFrame)=='CFrame' and m:FindFirstChild('CFrame')==child,'reserved child name')
    m.CFrame=CFrame.new(10,20,30,1.1,0,0,0,.9,0,0,0,1.02)
    assert(m.CFrame:FuzzyEq(CFrame.new(10,20,30)),'normalize drift')
    model:PivotTo(CFrame.new(40,50,60)*CFrame.Angles(0,math.pi/2,0))
    assert(m.CFrame:FuzzyEq(CFrame.new(40,50,60)*CFrame.Angles(0,math.pi/2,0)),'model PivotTo update')
    vec(a.WorldCFrame.Position,43,52,59)
    print('BASEPART_CFRAME_TRANSFORM_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add); runtime.Run(lua.Id);
if (!logs.Contains("BASEPART_CFRAME_TRANSFORM_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
var mesh=GameProjectStore.Flatten(scene.Workspace.Children).Single(n=>n.Name=="TransformMesh");
if (!mesh.Position.SequenceEqual(new float[]{40,50,60}) || Math.Abs(mesh.Rotation[1]-90)>.001) throw new Exception("Physical model transform was not committed");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
var persisted=new GameScript {Name="Reload",Source="""
    local m=workspace:FindFirstChild('TransformMesh',true)
    assert(m and m.CFrame:FuzzyEq(CFrame.new(40,50,60)*CFrame.Angles(0,math.pi/2,0)))
    assert(m.Position==Vector3.new(40,50,60))
    print('BASEPART_CFRAME_RELOAD_OK')
    """};
restored.Scripts.Add(persisted);var restoredLogs=new List<string>();new LuaXRuntime(restored,output:restoredLogs.Add).Run(persisted.Id);
if (!restoredLogs.Contains("BASEPART_CFRAME_RELOAD_OK")) throw new Exception(string.Join(Environment.NewLine,restoredLogs));
mesh.Position=[41,51,61];runtime.SynchronizeExternalProperty(mesh,"Position");
var external=new GameScript {Name="External",Source="""
    local m=workspace:FindFirstChild('TransformMesh',true)
    assert(m.CFrame.Position==Vector3.new(41,51,61))
    print('BASEPART_CFRAME_EXTERNAL_OK')
    """};scene.Scripts.Add(external);runtime.Run(external.Id);
if (!logs.Contains("BASEPART_CFRAME_EXTERNAL_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("BASEPART_CFRAME_TRANSFORM_OK BASEPART_CFRAME_RELOAD_OK BASEPART_CFRAME_EXTERNAL_OK");

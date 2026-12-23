using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local curve=Instance.new("ValueCurve", game.ReplicatedStorage)
    assert(curve and curve.Parent==game.ReplicatedStorage,"create and parent value curve")
    assert(curve:IsA("ValueCurve") and curve.Length==0 and curve.ValueType=="Nil" and curve:GetValueAtTime(1)==nil)
    local mode=Enum.KeyInterpolationMode
    local k=ValueCurveKey.new(0,0,mode.Linear)
    assert(typeof(k)=="ValueCurveKey" and k.Time==0 and k.Value==0 and k.Interpolation==mode.Linear)
    local added=curve:InsertKey(k)
    assert(added[1] and added[2]==1)
    k.Value=999
    local added2=curve:InsertKeyValue(10,20,mode.Linear)
    assert(added2[1] and added2[2]==2 and curve.Length==2 and curve.ValueType~="Nil")
    assert(curve:GetValueAtTime(5)==10 and curve:GetValueAtTime(-1)==0 and curve:GetValueAtTime(12)==20)
    local bounds=curve:GetKeyIndicesAtTime(5)
    assert(bounds[1]==1 and bounds[2]==2)
    assert(curve:GetKeyIndicesAtTime(10)[1]==2 and curve:GetKeyIndicesAtTime(10)[2]==2)
    local copied=curve:GetKeyAtIndex(1); copied.Value=99
    assert(curve:GetKeyAtIndex(1).Value==0)
    local replace=curve:InsertKeyValue(10,30,mode.Linear)
    assert(not replace[1] and replace[2]==2 and curve:GetValueAtTime(5)==15)
    local wrong=curve:InsertKeyValue(5,"wrong")
    assert(not wrong[1] and wrong[2]==-1 and curve.Length==2)
    assert(curve:SetKeys({ValueCurveKey.new(2,"wrong")})==0 and curve.Length==2)
    local a=ValueCurveKey.new(0,0,mode.Cubic)
    a.RightTangent=2
    local b=ValueCurveKey.new(2,2,mode.Constant)
    b.LeftTangent=0
    assert(curve:SetKeys({b,a,ValueCurveKey.new(2,777)})==2)
    assert(math.abs(curve:GetValueAtTime(1)-1.5)<0.0001)
    assert(not pcall(function() b.RightTangent=1 end))
    a.Interpolation=mode.Linear
    assert(a.RightTangent==nil)
    local strings=Instance.new("ValueCurve",game.ReplicatedStorage); strings.Name="Strings"
    assert(strings:InsertKeyValue(0,"one",mode.Linear)[1])
    assert(strings:InsertKeyValue(2,"two")[1])
    assert(strings:GetValueAtTime(1)=="one" and strings:GetValueAtTime(2)=="two")
    assert(strings:GetKeyAtIndex(1).Interpolation==mode.Constant)
    local flags=Instance.new("ValueCurve",game.ReplicatedStorage); flags.Name="Flags"
    assert(flags:SetKeys({ValueCurveKey.new(0,false),ValueCurveKey.new(2,true)})==2)
    assert(flags:GetValueAtTime(1)==false and flags:GetValueAtTime(2)==true)
    local vectors=Instance.new("ValueCurve",game.ReplicatedStorage); vectors.Name="Vectors"
    assert(vectors:InsertKeyValue(0,Vector3.new(0,2,4),mode.Linear)[1])
    assert(vectors:InsertKeyValue(2,Vector3.new(2,4,8))[1])
    assert(vectors:GetValueAtTime(1).X==1 and vectors:GetValueAtTime(1).Z==6)
    local v2=Instance.new("ValueCurve", game.ReplicatedStorage); v2.Name="Vectors2"
    assert(v2:SetKeys({ValueCurveKey.new(0,Vector2.new(0,4),mode.Linear),ValueCurveKey.new(2,Vector2.new(6,0))})==2)
    assert(v2:GetValueAtTime(1).X==3 and v2:GetValueAtTime(1).Y==2)
    local colors=Instance.new("ValueCurve",game.ReplicatedStorage); colors.Name="Colors"
    assert(colors:SetKeys({ValueCurveKey.new(0,Color3.new(0,0.2,0),mode.Linear),ValueCurveKey.new(2,Color3.new(1,0.6,1))})==2)
    assert(math.abs(colors:GetValueAtTime(1).G-0.4)<0.0001)
    local clip=Instance.new("CurveAnimation",game.ReplicatedStorage)
    local channel=Instance.new("Folder",clip)
    local clipCurve=Instance.new("ValueCurve",channel)
    assert(clipCurve.Parent==channel and clipCurve:InsertKeyValue(4,1)[1] and clip.Length==4)
    local clone=curve:Clone(); clone.Name="CurveClone"; clone.Parent=game.ReplicatedStorage
    assert(clone:RemoveKeyAtIndex(1,2)==2 and clone.ValueType=="Nil" and curve.Length==2)
    print("VALUE_CURVE_OK")
    """, "VALUE_CURVE_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored, """
    local curve=game.ReplicatedStorage.ValueCurve
    assert(curve.Length==2 and math.abs(curve:GetValueAtTime(1)-1.5)<0.0001)
    assert(game.ReplicatedStorage.Strings:GetValueAtTime(1)=="one")
    assert(game.ReplicatedStorage.Flags:GetValueAtTime(1)==false)
    assert(game.ReplicatedStorage.Vectors:GetValueAtTime(1).Z==6)
    assert(game.ReplicatedStorage.Vectors2:GetValueAtTime(1).X==3)
    assert(math.abs(game.ReplicatedStorage.Colors:GetValueAtTime(1).G-0.4)<0.0001)
    assert(game.ReplicatedStorage.CurveAnimation.Length==4)
    assert(game.ReplicatedStorage.CurveClone.Length==0)
    print("VALUE_CURVE_RELOAD_OK")
    """, "VALUE_CURVE_RELOAD_OK");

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

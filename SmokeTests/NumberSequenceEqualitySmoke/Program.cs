using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local k=NumberSequenceKeypoint.new
    local a=NumberSequence.new({k(0,0),k(.5,.5,.125),k(1,1)})
    local b=NumberSequence.new({k(0,0),k(.5,.5,.125),k(1,1)})
    assert(a==b and not (a~=b), "sequence equality")
    assert(k(.5,.5,.125)==k(.5,.5,.125), "keypoint equality")
    assert(a.Keypoints[2]==b.Keypoints[2])
    pcall(function() a.Keypoints[2].Value=99 end)
    pcall(function() a.Keypoints[2]=k(.5,99) end)
    pcall(function() a.Keypoints={} end)
    assert(a.Keypoints[2].Value==.5 and a==b, "immutable represented keypoints")
    assert(k(.5,.5,.125)~=k(.5,.5,.25))
    assert(a~=NumberSequence.new({k(0,0),k(.5,.5,.25),k(1,1)}))
    assert(a~=NumberSequence.new({k(0,0),k(.25,.5,.125),k(1,1)}))
    assert(a~=NumberSequence.new({k(0,0),k(.5,.75,.125),k(1,1)}))
    assert(NumberSequence.new(0,1)~=NumberSequence.new({k(0,0),k(.5,.5),k(1,1)}))
    assert(NumberSequence.new(3)==NumberSequence.new(3,3))
    assert(a~={Keypoints=a.Keypoints} and {Keypoints=a.Keypoints}~=a)
    assert(a.Keypoints[2]~={Time=.5,Value=.5,Envelope=.125})
    assert(a~=ColorSequence.new(Color3.new()))
    local p=Instance.new("Part", workspace)
    local f=Instance.new("ParticleEmitter",p)
    f:SetProperty("Name","SequenceProbe")
    f:SetProperty("Size",a)
    assert(f:GetProperty("Size")==a)
    assert(f:Clone():GetProperty("Size")==a)
    print("NUMBER_SEQUENCE_EQUALITY_OK")
    """ }; scene.Scripts.Add(lua);
Run(scene,lua,"NUMBER_SEQUENCE_EQUALITY_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
restored.Scripts.Clear();
var read=new GameScript{Source="""
    local f=workspace:FindFirstDescendant("SequenceProbe")
    local k=NumberSequenceKeypoint.new
    assert(f and f:GetProperty("Size")==NumberSequence.new({k(0,0),k(.5,.5,.125),k(1,1)}))
    print("NUMBER_SEQUENCE_RELOAD_OK")
    """};
restored.Scripts.Add(read);
Run(restored,read,"NUMBER_SEQUENCE_RELOAD_OK");

static void Run(GameProject scene, GameScript lua,string marker)
{
    var logs=new List<string>();
    new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
    if(!logs.SequenceEqual([marker,$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine(marker);
}

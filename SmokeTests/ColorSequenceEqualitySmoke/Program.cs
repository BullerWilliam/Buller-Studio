using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;

var scene=new GameProject();
var lua=new GameScript { Source="""
    local k=ColorSequenceKeypoint.new
    local c=Color3.fromRGB
    local a=ColorSequence.new({k(0,c(0,0,0)),k(.5,c(18,52,86)),k(1,c(255,255,255))})
    local b=ColorSequence.new({k(0,c(0,0,0)),k(.5,c(18,52,86)),k(1,c(255,255,255))})
    assert(a==b and not (a~=b), "sequence equality")
    assert(k(.5,c(18,52,86))==k(.5,c(18,52,86)))
    assert(a.Keypoints[2]==b.Keypoints[2] and a.Keypoints[2].Value==c(18,52,86))
    assert(k(.25,c(18,52,86))~=k(.5,c(18,52,86)))
    assert(k(.5,c(19,52,86))~=k(.5,c(18,52,86)))
    assert(k(.5,c(18,53,86))~=k(.5,c(18,52,86)))
    assert(k(.5,c(18,52,87))~=k(.5,c(18,52,86)))
    assert(a~=ColorSequence.new({k(0,c(0,0,0)),k(.25,c(18,52,86)),k(1,c(255,255,255))}))
    assert(a~=ColorSequence.new({k(0,c(0,0,0)),k(.5,c(19,52,86)),k(1,c(255,255,255))}))
    assert(ColorSequence.new(c(0,0,0),c(0,0,0))~=ColorSequence.new({k(0,c(0,0,0)),k(.5,c(0,0,0)),k(1,c(0,0,0))}))
    assert(ColorSequence.new(c(18,52,86))==ColorSequence.new(c(18,52,86),c(18,52,86)))
    assert(a~={Keypoints=a.Keypoints} and {Keypoints=a.Keypoints}~=a)
    assert(a.Keypoints[2]~={Time=.5,Value=c(18,52,86)})
    assert(a~=NumberSequence.new(1))
    pcall(function() a.Keypoints[2].Value=c(255,0,0) end)
    pcall(function() a.Keypoints[2]=k(.5,c(255,0,0)) end)
    pcall(function() a.Keypoints={} end)
    pcall(function() a.Keypoints[2].Value.R=1 end)
    assert(a.Keypoints[2].Value==c(18,52,86) and a==b)
    local p=Instance.new("Part", workspace)
    local f=Instance.new("ParticleEmitter",p)
    f:SetProperty("Name","ColorSequenceProbe")
    f:SetProperty("Color",a)
    assert(f:GetProperty("Color")==a)
    assert(f:Clone():GetProperty("Color")==a)
    local gui=Instance.new("ScreenGui", game.Gui)
    local frame=Instance.new("Frame",gui)
    local gradient=Instance.new("UIGradient", frame)
    gradient:SetProperty("Color",a)
    assert(gradient:GetProperty("Color")==a)
    print("COLOR_SEQUENCE_EQUALITY_OK")
    """}; scene.Scripts.Add(lua);
Run(scene,lua,"COLOR_SEQUENCE_EQUALITY_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
restored.Scripts.Clear();
var read=new GameScript{Source="""
    local f=workspace:FindFirstDescendant("ColorSequenceProbe")
    local k=ColorSequenceKeypoint.new
    local c=Color3.fromRGB
    assert(f and f:GetProperty("Color")==ColorSequence.new({k(0,c(0,0,0)),k(.5,c(18,52,86)),k(1,c(255,255,255))}))
    print("COLOR_SEQUENCE_RELOAD_OK")
    """};
restored.Scripts.Add(read);
Run(restored,read,"COLOR_SEQUENCE_RELOAD_OK");

static void Run(GameProject scene, GameScript lua,string marker)
{
    var logs=new List<string>();
    new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
    if(!logs.SequenceEqual([marker,$"{lua.Name} finished."]))throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine(marker);
}

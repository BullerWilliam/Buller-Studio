using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;

var scene=new GameProject();
var lua=new GameScript { Source="""
    local r=NumberRange.new(-2,4)
    assert(r==NumberRange.new(-2,4), "range equality")
    assert(NumberRange.new(2)==NumberRange.new(2,2))
    assert(r~=NumberRange.new(-1,4) and r~=NumberRange.new(-2,5))
    assert(r~={Min=-2,Max=4} and {Min=-2,Max=4}~=r)
    pcall(function() r.Min=0 end)
    assert(r.Min==-2)
    local x=UDim.new(.25,12)
    assert(x==UDim.new(.25,12) and not (x~=UDim.new(.25,12)))
    assert(UDim.new()==UDim.new(0,0))
    assert(x~=UDim.new(.5,12) and x~=UDim.new(.25,13))
    assert(x~={Scale=.25,Offset=12} and {Scale=.25,Offset=12}~=x)
    assert(x+r==nil and r~=x)
    assert(x+UDim.new(.25,8)==UDim.new(.5,20))
    assert(x-UDim.new(.25,8)==UDim.new(0,4))
    local y=UDim2.new(x,UDim.new(.5,-8))
    assert(y==UDim2.new(.25,12,.5,-8) and y.X==x and y.Width==x)
    assert(UDim2.new()==UDim2.new(0,0,0,0))
    assert(UDim2.fromScale(.25,.5)==UDim2.new(.25,0,.5,0))
    assert(UDim2.fromOffset(12,-8)==UDim2.new(0,12,0,-8))
    assert(y~=UDim2.new(.5,12,.5,-8))
    assert(y~=UDim2.new(.25,13,.5,-8))
    assert(y~=UDim2.new(.25,12,.75,-8))
    assert(y~=UDim2.new(.25,12,.5,-9))
    assert(y~={X=x,Y=y.Y} and {X=x,Y=y.Y}~=y and y~=x)
    assert(y+UDim2.new(.25,8,.25,8)==UDim2.new(.5,20,.75,0))
    assert(y-UDim2.new(.25,8,.25,8)==UDim2.new(0,4,.25,-16))
    assert(y:Lerp(UDim2.new(.75,20,1,0),.5)==UDim2.new(.5,16,.75,-4))
    pcall(function() y.X.Offset=99 end)
    pcall(function() y.Y=UDim.new() end)
    assert(y==UDim2.new(.25,12,.5,-8))
    local p=Instance.new("Part", workspace)
    local f=Instance.new("ParticleEmitter",p)
    f:SetProperty("Name","RangeProbe")
    f:SetProperty("Lifetime",NumberRange.new(.5,4))
    assert(f:GetProperty("Lifetime")==NumberRange.new(.5,4))
    assert(f:Clone():GetProperty("Lifetime")==NumberRange.new(.5,4))
    p:SetProperty("Name","ComponentProbe")
    p:SetAttribute("Range",r)
    p:SetAttribute("UDim",x)
    p:SetAttribute("UDim2",y)
    assert(p:GetAttribute("Range")==r and p:GetAttribute("UDim")==x and p:GetAttribute("UDim2")==y)
    local q=p:Clone()
    assert(q:GetAttribute("Range")==r and q:GetAttribute("UDim")==x and q:GetAttribute("UDim2")==y)
    local gui=Instance.new("ScreenGui", game.Gui)
    local frame=Instance.new("Frame",gui)
    frame:SetProperty("Position",y)
    assert(frame:GetProperty("Position")==y)
    print("COMPONENT_EQUALITY_OK")
    """}; scene.Scripts.Add(lua);
Run(scene,lua,"COMPONENT_EQUALITY_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
restored.Scripts.Clear();
var read=new GameScript{Source="""
    local p=workspace:FindFirstDescendant("ComponentProbe")
    local f=workspace:FindFirstDescendant("RangeProbe")
    assert(p and p:GetAttribute("Range")==NumberRange.new(-2,4))
    assert(p:GetAttribute("UDim")==UDim.new(.25,12))
    assert(p:GetAttribute("UDim2")==UDim2.new(.25,12,.5,-8))
    assert(f and f:GetProperty("Lifetime")==NumberRange.new(.5,4))
    print("COMPONENT_EQUALITY_RELOAD_OK")
    """};
restored.Scripts.Add(read);
Run(restored,read,"COMPONENT_EQUALITY_RELOAD_OK");

static void Run(GameProject scene, GameScript lua,string marker)
{
    var logs=new List<string>();
    new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
    if(!logs.SequenceEqual([marker,$"{lua.Name} finished."]))throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine(marker);
}

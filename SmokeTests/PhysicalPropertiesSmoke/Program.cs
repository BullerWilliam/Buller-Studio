using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;

var scene=new GameProject();
var lua=new GameScript {Source="""
    local function near(actual,expected) assert(math.abs(actual-expected)<.00001) end
    local x=PhysicalProperties.new(2,.4,.6,3,7,.25)
    assert(typeof(x)=="PhysicalProperties", "assert 9")
    assert(x==PhysicalProperties.new(2,.4,.6,3,7,.25),"physical properties equality")
    assert(x~=PhysicalProperties.new(3,.4,.6,3,7,.25), "assert 11")
    assert(x~=PhysicalProperties.new(2,.5,.6,3,7,.25), "assert 12")
    assert(x~=PhysicalProperties.new(2,.4,.7,3,7,.25), "assert 13")
    assert(x~=PhysicalProperties.new(2,.4,.6,4,7,.25), "assert 14")
    assert(x~=PhysicalProperties.new(2,.4,.6,3,8,.25), "assert 15")
    assert(x~=PhysicalProperties.new(2,.4,.6,3,7,.5), "assert 16")
    assert(x~={Density=2,Friction=.4,Elasticity=.6,FrictionWeight=3,ElasticityWeight=7,AcousticAbsorption=.25}, "assert 17")
    local defaults=PhysicalProperties.new(2,.4,.6)
    assert(defaults==PhysicalProperties.new(2,.4,.6,1,1), "assert 19")
    near(defaults.FrictionWeight,1)
    near(defaults.ElasticityWeight,1)
    local limits=PhysicalProperties.new(-1,4,3,-1,200,2)
    near(limits.Density,.0001);near(limits.Friction,2);near(limits.Elasticity,1)
    near(limits.FrictionWeight,0);near(limits.ElasticityWeight,100);near(limits.AcousticAbsorption,1)
    assert(PhysicalProperties.new(2,"bad",1)==nil, "assert 25")
    assert(PhysicalProperties.new(1,2)==nil, "assert 26")
    local metal=PhysicalProperties.new(Enum.Material.Metal)
    near(metal.Density,7.85);near(metal.Friction,.4)
    assert(metal==PhysicalProperties.new("Metal"), "assert 29")
    assert(PhysicalProperties.new("not-a-material")==nil, "assert 30")
    pcall(function() x.Density=9 end)
    assert(x.Density==2, "assert 32")
    local p=Instance.new("Part",workspace)
    p:SetProperty("Name","PhysicalProbe")
    p:SetProperty("Anchored",true)
    p:SetProperty("Material",Enum.Material.Metal)
    assert(p:GetProperty("CurrentPhysicalProperties")==metal, "assert 37")
    p:SetProperty("CustomPhysicalProperties",x)
    assert(p:GetProperty("CustomPhysicalProperties")==x and p:GetProperty("CurrentPhysicalProperties")==x, "assert 39")
    p.CustomPhysicalProperties=defaults
    task.wait()
    assert(p.CurrentPhysicalProperties==defaults and p.CustomPhysicalProperties==defaults, "assert 42")
    local c=p:Clone()
    assert(c.CustomPhysicalProperties==defaults, "assert 44")
    c.CustomPhysicalProperties=nil
    task.wait()
    assert(c:GetProperty("CurrentPhysicalProperties")==metal, "assert 47")
    assert(p.CustomPhysicalProperties==defaults, "assert 48")
    p:SetProperty("CustomPhysicalProperties",x)
    print("PHYSICAL_PROPERTIES_OK")
    """};scene.Scripts.Add(lua);
Run(scene,lua,"PHYSICAL_PROPERTIES_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);restored.Scripts.Clear();
var read=new GameScript {Source="""
    local p=workspace:FindFirstDescendant("PhysicalProbe")
    local expected=PhysicalProperties.new(2,.4,.6,3,7,.25)
    assert(p and p.CustomPhysicalProperties==expected and p.CurrentPhysicalProperties==expected, "assert 58")
    p:SetProperty("CustomPhysicalProperties",nil)
    assert(p:GetProperty("CurrentPhysicalProperties")==PhysicalProperties.new(Enum.Material.Metal), "assert 60")
    print("PHYSICAL_PROPERTIES_RELOAD_OK")
    """};restored.Scripts.Add(read);
Run(restored,read,"PHYSICAL_PROPERTIES_RELOAD_OK");
static void Run(GameProject scene, GameScript lua,string marker)
{
    var logs=new List<string>();
    var runtime=new LuaXRuntime(scene, output:logs.Add);
    runtime.Run(lua.Id);
    runtime.Update(.1f);runtime.Update(.1f);
    if(!logs.SequenceEqual([marker,$"{lua.Name} finished."]))throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine(marker);
}

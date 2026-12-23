using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;

var scene=new GameProject();
var lua=new GameScript { Source="""
    local z=Rect.new()
    assert(typeof(z)=="Rect","empty constructor")
    assert(z.Width==0 and z.Height==0 and z.Min==Vector2.zero and z.Max==Vector2.zero)
    local r=Rect.new(-12,-7,4,10)
    assert(r.Min==Vector2.new(-12,-7),"negative bounds")
    assert(r.Max==Vector2.new(4,10) and r.Width==16 and r.Height==17)
    assert(r==Rect.new(Vector2.new(-12,-7),Vector2.new(4,10)),"value equality")
    assert(r~=Rect.new(-11,-7,4,10) and r~=Rect.new(-12,-8,4,10))
    assert(r~=Rect.new(-12,-7,5,10) and r~=Rect.new(-12,-7,4,11))
    assert(r~={Min=r.Min,Max=r.Max} and {Min=r.Min,Max=r.Max}~=r)
    assert(Rect.new(1,2)==nil and Rect.new({},Vector2.zero)==nil and Rect.new(1,2,3,math.huge)==nil)
    pcall(function() r.Width=5 end)
    pcall(function() r.Min=Vector2.zero end)
    pcall(function() r.Max.X=0 end)
    assert(r.Width==16 and r.Min.X==-12 and r.Max.X==4)
    local g=Instance.new("ScreenGui",game.Gui)
    local image=Instance.new("ImageLabel",g)
    image:SetProperty("Name","RectProbe")
    image:SetProperty("SliceCenter",Rect.new(-4,-2,20,30))
    assert(image:GetProperty("SliceCenter")==Rect.new(0,0,20,30),"slice boundary")
    image.SliceCenter=Rect.new(-4,-2,20,30)
    task.wait()
    assert(image.SliceCenter==Rect.new(0,0,20,30),"direct slice normalization")
    image.SliceCenter=Rect.new(1,2,3,4)
    task.wait()
    assert(image.SliceCenter==Rect.new(1,2,3,4))
    assert(image:Clone().SliceCenter==Rect.new(1,2,3,4))
    print("RECT_OK")
    """}; scene.Scripts.Add(lua);
Run(scene,lua,"RECT_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
restored.Scripts.Clear();
var read=new GameScript {Source="""
    local probe=game.Gui:FindFirstDescendant("RectProbe")
    assert(probe and probe.SliceCenter==Rect.new(1,2,3,4))
    print("RECT_RELOAD_OK")
    """}; restored.Scripts.Add(read);
Run(restored,read,"RECT_RELOAD_OK");
static void Run(GameProject scene, GameScript lua,string marker)
{
    var logs=new List<string>();
    var runtime=new LuaXRuntime(scene,output:logs.Add);
    runtime.Run(lua.Id);
    runtime.Update(.1f);
    runtime.Update(.1f);
    if(!logs.SequenceEqual([marker,$"{lua.Name} finished."]))throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine(marker);
}

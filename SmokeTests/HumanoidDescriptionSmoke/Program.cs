using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local h=Instance.new("HumanoidDescription",workspace)
    assert(h and h.Parent==workspace,"create HumanoidDescription")
    assert(h.HeightScale==1 and h.Face==0 and h.HatAccessory=="", "assertion 9")
    local changed=0
    h:GetPropertyChangedSignal("HeadColor"):Connect(function() changed=changed+1 end)
    h.HeadColor=Color3.fromRGB(100,50,25); h.HeadColor=Color3.fromRGB(100,50,25)
    assert(changed==1, "assertion 13")
    h.Head=16777217; h.WalkAnimation=1234; h.HeightScale=1.2; h.BodyTypeScale=.5; h.HatAccessory="123,456"; h.UseAvatarSettings=true
    assert(h.Head==16777217 and h.WalkAnimation==1234 and math.abs(h.HeightScale-1.2)<.00001 and h.BodyTypeScale==.5 and h.HatAccessory=="123,456" and h.UseAvatarSettings, "assertion 15")
    assert(not pcall(function() h.Head=1.5 end), "assertion 16")
    assert(not pcall(function() h.HeightScale=0/0 end), "assertion 17")
    assert(not pcall(function() h.HeadColor={} end), "assertion 18")
    assert(not pcall(function() h.UseAvatarSettings=1 end), "assertion 19")
    local a=Instance.new("AccessoryDescription",h)
    local b=Instance.new("BodyPartDescription",h)
    assert(a.Parent==h and b.Parent==h, "assertion 22")
    a.AssetId=3456; b.AssetId=7890
    local c=h:Clone(); c.Name="Clone"; c.Parent=workspace; c.Head=55
    assert(c.Head==55 and h.Head==16777217 and c.AccessoryDescription.AssetId==3456, "assertion 25")
    print("HUMANOID_DESCRIPTION_OK")
    """, "HUMANOID_DESCRIPTION_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored, """
    local h=workspace.HumanoidDescription
    assert(h.Head==16777217 and h.WalkAnimation==1234 and math.abs(h.HeightScale-1.2)<.00001 and h.BodyTypeScale==.5 and h.HatAccessory=="123,456" and h.UseAvatarSettings, "assertion 32")
    assert(math.abs(h.HeadColor.B-25/255)<.0001 and h.BodyPartDescription.AssetId==7890, "assertion 33")
    assert(workspace.Clone.Head==55 and workspace.Clone.AccessoryDescription.AssetId==3456, "assertion 34")
    print("HUMANOID_DESCRIPTION_RELOAD_OK")
    """, "HUMANOID_DESCRIPTION_RELOAD_OK");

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

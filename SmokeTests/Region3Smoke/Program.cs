using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local r = Region3.new(Vector3.new(-3,-1,2), Vector3.new(5,6,9))
    assert(typeof(r) == "Region3")
    assert(typeof(r.CFrame) == "CFrame" and typeof(r.Size) == "Vector3")
    assert(r.CFrame.Position == Vector3.new(1,2.5,5.5))
    assert(r.CFrame.RightVector == Vector3.new(1,0,0))
    assert(r.Size == Vector3.new(8,7,7))
    local grid = r:ExpandToGrid(4)
    assert(typeof(grid) == "Region3")
    assert(grid.Size == Vector3.new(12,12,12))
    assert(grid.CFrame.Position == Vector3.new(2,2,6))
    assert(r.Size == Vector3.new(8,7,7))
    assert(Region3.new(Vector3.new(5,6,9), Vector3.new(-3,-1,2)).Size == Vector3.new(-8,-7,-7))
    assert(Region3.new().Size == Vector3.zero)
    assert(Region3.new(Vector3.new(1,2,3)).Size == Vector3.new(-1,-2,-3))
    assert(r:ExpandToGrid(0) == nil and r:ExpandToGrid(-1) == nil)
    assert(Region3.new(Vector2.new(1,2)) == nil)
    assert(Region3.new({X=1,Y=2,Z=3}, Vector3.zero) == nil)
    print("REGION3_OK")
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.SequenceEqual(["REGION3_OK", $"{lua.Name} finished."]))
    throw new Exception(string.Join(Environment.NewLine, logs));

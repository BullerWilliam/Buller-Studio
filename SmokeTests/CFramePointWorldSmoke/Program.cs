using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript
{
    Source = """
        local frame = CFrame.new(7,-11,13, 0,-1,0, 1,0,0, 0,0,1)
        local origin = Vector3.new(0,0,0)
        local first = Vector3.new(2,0,0)
        local second = Vector3.new(0,3,4)
        local function check(v,x,y,z)
            assert(typeof(v) == "Vector3")
            assert(math.abs(v.X-x) < 0.00001 and math.abs(v.Y-y) < 0.00001 and math.abs(v.Z-z) < 0.00001)
        end
        local function one(...)
            assert(select("#",...) == 1)
            local p = ...
            check(p,7,-11,13)
        end
        local function ordered(...)
            assert(select("#",...) == 3)
            local a,b,c = ...
            check(a,7,-11,13)
            check(b,7,-9,13)
            check(c,4,-11,17)
        end
        one(frame:PointToWorldSpace(origin))
        ordered(frame:PointToWorldSpace(origin,first,second))
        check(frame:VectorToWorldSpace(origin),0,0,0)
        check(frame:VectorToWorldSpace(first),0,2,0)
        local scaled = CFrame.new(0,0,0, 2,0,0, 0,1,0, 0,0,1)
        local function overflow(...)
            assert(select("#",...) == 1, "overflow produced a partial tuple")
            local result = ...
            assert(result == nil, "overflow must return nil")
        end
        overflow(scaled:PointToWorldSpace(origin, Vector3.new(3e38,0,0), first))
        print("CFRAME_POINT_WORLD_OK")
        """
};
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.SequenceEqual(["CFRAME_POINT_WORLD_OK", $"{lua.Name} finished."]))
    throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("CFrame PointToWorldSpace passed.");

using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript
{
    Source = """
        local frame = CFrame.new(7, -11, 13, 0,-1,0, 1,0,0, 0,0,1)
        local function check(v,x,y,z)
            assert(typeof(v) == "Vector3")
            assert(math.abs(v.X-x) < 0.00001 and math.abs(v.Y-y) < 0.00001 and math.abs(v.Z-z) < 0.00001)
        end
        local function single(...)
            assert(select("#",...) == 1)
            local v = ...
            check(v,0,0,0)
        end
        local function multiple(...)
            assert(select("#",...) == 3)
            local a,b,c = ...
            check(a,0,2,0)
            check(b,-3,0,4)
            check(c,2,-1,-5)
        end
        single(frame:VectorToWorldSpace(Vector3.new(0,0,0)))
        multiple(frame:VectorToWorldSpace(Vector3.new(2,0,0), Vector3.new(0,3,4), Vector3.new(-1,-2,-5)))
        local method = frame.VectorToWorldSpace
        multiple(method(frame, Vector3.new(2,0,0), Vector3.new(0,3,4), Vector3.new(-1,-2,-5)))
        local function oneNil(...)
            assert(select("#",...) == 1)
            local result = ...
            assert(result == nil)
        end
        oneNil(method(CFrame.new(), Vector3.new(2,0,0)))
        oneNil(frame:VectorToWorldSpace(Vector3.new(2,0,0), 42, Vector3.new(0,3,4)))
        print("CFRAME_VECTOR_WORLD_OK")
        """
};
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.SequenceEqual(["CFRAME_VECTOR_WORLD_OK", $"{lua.Name} finished."]))
    throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("CFrame VectorToWorldSpace passed.");

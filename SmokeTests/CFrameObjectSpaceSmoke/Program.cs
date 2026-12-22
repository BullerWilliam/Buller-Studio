using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript
{
    Source = """
        local f = CFrame.new(7,-11,13, 0,0,1, 1,0,0, 0,1,0)
        local function check(v,x,y,z)
            assert(typeof(v) == "Vector3")
            assert(math.abs(v.X-x) < 0.00001 and math.abs(v.Y-y) < 0.00001 and math.abs(v.Z-z) < 0.00001)
        end
        local function directions(...)
            assert(select("#",...) == 3)
            local a,b,c = ...
            check(a,2,3,4); check(b,0,0,0); check(c,5,8,-1)
        end
        local function points(...)
            assert(select("#",...) == 3)
            local a,b,c = ...
            check(a,0,0,0); check(b,2,3,4); check(c,11,-13,-7)
        end
        local v, p, zero = Vector3.new(4,2,3), Vector3.new(11,-9,16), Vector3.new(0,0,0)
        directions(f:VectorToObjectSpace(v,zero,Vector3.new(-1,5,8)))
        points(f:PointToObjectSpace(f.Position,p,zero))
        check(f:VectorToObjectSpace(f.Position),-11,13,7)
        check(f:VectorToWorldSpace(Vector3.new(2,3,4)),4,2,3)
        check(f:PointToWorldSpace(Vector3.new(2,3,4)),11,-9,16)
        local function oneNil(...)
            assert(select("#",...) == 1)
            local result = ...
            assert(result == nil)
        end
        oneNil(f:VectorToObjectSpace(v,42,zero))
        oneNil(f:PointToObjectSpace(p,42,zero))
        local inv = f:Inverse()
        assert(typeof(inv) == "CFrame")
        check(inv.Position,11,-13,-7)
        check(inv.RightVector,0,0,1)
        check(inv.UpVector,1,0,0)
        check(inv.LookVector,0,-1,0)
        check(inv:PointToWorldSpace(p),2,3,4)
        check(inv:VectorToWorldSpace(v),2,3,4)
        check(inv:Inverse().Position,7,-11,13)
        check(inv:Inverse().RightVector,0,1,0)
        oneNil(f.Inverse({}))
        oneNil(f:Inverse(42))
        oneNil(CFrame.new(0,0,0,-1,0,0,0,1,0,0,0,1):Inverse())
        local localFrame = CFrame.new(2,3,4,0,-1,0,1,0,0,0,0,1)
        local composed = f:ToWorldSpace(localFrame)
        assert(typeof(composed) == "CFrame")
        check(composed.Position,11,-9,16)
        check(composed.RightVector,0,0,1)
        check(composed.UpVector,0,-1,0)
        check(composed.LookVector,-1,0,0)
        local relative = f:ToObjectSpace(composed)
        check(relative.Position,2,3,4)
        check(relative.RightVector,0,1,0)
        check(relative.UpVector,-1,0,0)
        local function frames(...)
            assert(select("#",...) == 2)
            local a,b = ...
            assert(typeof(a) == "CFrame" and typeof(b) == "CFrame")
            check(a.Position,2,3,4)
            check(b.Position,0,0,0)
        end
        frames(f:ToObjectSpace(f:ToWorldSpace(localFrame,CFrame.new())))
        oneNil(f:ToWorldSpace())
        oneNil(f:ToObjectSpace(composed,{}))
        oneNil(f.ToWorldSpace({},localFrame))
        oneNil(f:ToWorldSpace(CFrame.new(0,0,0,-1,0,0,0,1,0,0,0,1)))
        print("CFRAME_OBJECT_SPACE_OK")
        """
};
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.SequenceEqual(["CFRAME_OBJECT_SPACE_OK", $"{lua.Name} finished."]))
    throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("CFrame object-space Lua passed.");

using BullerStudio.Models;
using BullerStudio.Services;
var scene = new GameProject();
var lua = new GameScript
{
    Source = """
        local p = Vector3.new(7,-11,13)
        local x,y,z = Vector3.new(0,1,0),Vector3.new(0,0,1),Vector3.new(1,0,0)
        local function vec(v,a,b,c)
            assert(typeof(v) == "Vector3" and v.X == a and v.Y == b and v.Z == c)
        end
        local function components(...)
            assert(select("#",...) == 12)
            local actual = {...}
            local expected = {7,-11,13, 0,0,1, 1,0,0, 0,1,0}
            for i = 1,12 do assert(actual[i] == expected[i]) end
        end
        local function check(f)
            assert(typeof(f) == "CFrame")
            vec(f.Position,7,-11,13)
            vec(f.RightVector,0,1,0)
            vec(f.UpVector,0,0,1)
            vec(f.LookVector,-1,0,0)
            components(f:GetComponents())
            vec(f:VectorToWorldSpace(Vector3.new(2,3,4)),4,2,3)
            vec(f:PointToWorldSpace(Vector3.new(2,3,4)),11,-9,16)
        end
        check(CFrame.fromMatrix(p,x,y,z))
        check(CFrame.fromMatrix(p,x,y))
        print("CFRAME_FROM_MATRIX_OK")
        """
};
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.SequenceEqual(["CFRAME_FROM_MATRIX_OK", $"{lua.Name} finished."]))
    throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("CFrame fromMatrix Lua passed.");

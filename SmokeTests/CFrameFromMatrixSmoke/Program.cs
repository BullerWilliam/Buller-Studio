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
        local origin = Vector3.new(3,5,7)
        local target = Vector3.new(3,5,6)
        local function look(f)
            assert(typeof(f) == "CFrame")
            vec(f.Position,3,5,7)
            vec(f.LookVector,0,0,-1)
            vec(f.UpVector,0,1,0)
        end
        look(CFrame.lookAt(origin,target))
        look(CFrame.lookAlong(origin,Vector3.new(0,0,-4)))
        look(CFrame.new(origin,target))
        vec(CFrame.lookAlong(origin,Vector3.new(0,0,-1),Vector3.new(1,0,0)).UpVector,1,0,0)
        vec(CFrame.lookAlong(origin,Vector3.new(0,1,0)).LookVector,0,1,0)
        assert(CFrame.lookAt(origin,origin) == nil)
        local function equal(a,b)
            local ca,cb = {a:GetComponents()},{b:GetComponents()}
            assert(#ca == 12 and #cb == 12)
            for i = 1,12 do assert(math.abs(ca[i] - cb[i]) < 0.00001) end
        end
        local rx,ry,rz = .23,-.54,1.17
        equal(CFrame.Angles(rx,ry,rz),CFrame.fromEulerAnglesXYZ(rx,ry,rz))
        equal(CFrame.fromOrientation(rx,ry,rz),CFrame.fromEulerAnglesYXZ(rx,ry,rz))
        equal(CFrame.fromEulerAngles(rx,ry,rz),CFrame.Angles(rx,ry,rz))
        equal(CFrame.fromEulerAngles(rx,ry,rz,Enum.RotationOrder.YXZ),CFrame.fromOrientation(rx,ry,rz))
        local q = CFrame.new(0,0,0,0,0,1,1)
        equal(q,CFrame.Angles(0,0,math.pi/2))
        vec(CFrame.new(3,4,5,0,0,0,1).Position,3,4,5)
        assert(CFrame.new(0,0,0,0,0,0,0) == nil)
        assert(CFrame.fromEulerAngles(0,0,0,{}) == nil)
        local between = CFrame.fromRotationBetweenVectors(Vector3.new(2,0,0),Vector3.new(0,3,0))
        equal(between,CFrame.Angles(0,0,math.pi/2))
        equal(CFrame.fromRotationBetweenVectors(Vector3.new(2,0,0),Vector3.new(5,0,0)),CFrame.identity)
        local reversed = CFrame.fromRotationBetweenVectors(Vector3.new(1,0,0),Vector3.new(-2,0,0)).RightVector
        assert(math.abs(reversed.X+1)<.00001 and math.abs(reversed.Y)<.00001 and math.abs(reversed.Z)<.00001)
        assert(CFrame.fromRotationBetweenVectors(Vector3.new(0,0,0),Vector3.new(1,0,0)) == nil)
        assert(CFrame.fromRotationBetweenVectors({},Vector3.new(1,0,0)) == nil)
        for _,order in ipairs({Enum.RotationOrder.XYZ,Enum.RotationOrder.XZY,Enum.RotationOrder.YXZ,Enum.RotationOrder.YZX,Enum.RotationOrder.ZXY,Enum.RotationOrder.ZYX}) do
            local frame = CFrame.fromEulerAngles(rx,ry,rz,order)
            local a,b,c = frame:ToEulerAngles(order)
            equal(CFrame.fromEulerAngles(a,b,c,order),frame)
        end
        local xyz=CFrame.Angles(rx,ry,rz)
        equal(CFrame.Angles(xyz:ToEulerAnglesXYZ()),xyz)
        equal(CFrame.Angles(xyz:ToEulerAngles()),xyz)
        local yxz=CFrame.fromOrientation(rx,ry,rz)
        equal(CFrame.fromOrientation(yxz:ToEulerAnglesYXZ()),yxz)
        equal(CFrame.fromOrientation(yxz:ToOrientation()),yxz)
        assert(xyz:ToEulerAngles({})==nil)
        local cf=CFrame.new(7,-12,13,0,0,1,1)
        vec(cf.XVector,0,1,0)
        vec(cf.YVector,-1,0,0)
        vec(cf.ZVector,0,0,1)
        equal(cf.Rotation,CFrame.Angles(0,0,math.pi/2))
        equal(cf.Rotation.Rotation,cf.Rotation)
        assert(math.abs(cf:AngleBetween(CFrame.identity)-math.pi/2)<.00001)
        assert(cf:AngleBetween(cf.Rotation)==0)
        assert(cf:AngleBetween({})==nil)
        print("CFRAME_FROM_MATRIX_OK")
        """
};
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.SequenceEqual(["CFRAME_FROM_MATRIX_OK", $"{lua.Name} finished."]))
    throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("CFrame fromMatrix Lua passed.");

using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;

var scene=new GameProject();
var lua=new GameScript { Source="""
    local function near(actual,expected,label) assert(math.abs(actual-expected)<.001,label..": "..actual.." versus "..expected) end
    local function vec(actual,expected,label)
        assert(typeof(actual)=="Vector3",label.." type")
        near(actual.X,expected.X,label); near(actual.Y,expected.Y,label); near(actual.Z,expected.Z,label)
    end
    local function orient(v) return CFrame.fromOrientation(math.rad(v.X),math.rad(v.Y),math.rad(v.Z)) end
    local function rot(actual,expected,label)
        vec(actual.RightVector,expected.RightVector,label.." right")
        vec(actual.UpVector,expected.UpVector,label.." up")
        vec(actual.LookVector,expected.LookVector,label.." look")
    end
    local p=Instance.new("Part",workspace)
    p:SetProperty("Name","LegacyParent")
    p:SetProperty("Position",Vector3.new(10,20,30))
    p:SetProperty("Rotation",Vector3.new(30,40,-20))
    local a=Instance.new("Attachment",p)
    a:SetProperty("Name","LegacyAttachment")
    a.CFrame=CFrame.new(2,3,4)*CFrame.fromOrientation(.1,.2,-.3)
    p.Position=Vector3.new(30,40,50)
    a.Position=Vector3.new(-2,3,5)
    vec(a.WorldPosition,a.WorldCFrame.Position,"pending world position")
    vec(a:GetProperty("WorldPosition"),a.WorldPosition,"explicit world position")
    a.Rotation=Vector3.new(10,35,-20)
    vec(a.Orientation,a.Rotation,"local orientation")
    vec(a:GetProperty("Orientation"),a.Rotation,"explicit local orientation")
    vec(a.Axis,a.CFrame.RightVector,"live axis")
    vec(a.SecondaryAxis,a.CFrame.UpVector,"live secondary")
    vec(a.WorldAxis,a.WorldCFrame.RightVector,"live world axis")
    vec(a.WorldSecondaryAxis,a.WorldCFrame.UpVector,"live world secondary")
    rot(orient(a.WorldRotation),a.WorldCFrame,"world rotation")
    rot(orient(a.WorldOrientation),a.WorldCFrame,"world orientation")
    local before=a.WorldCFrame
    local target=Vector3.new(-4,7,9)
    a.WorldPosition=target
    vec(a.WorldCFrame.Position,target,"world position write")
    rot(a.WorldCFrame,before,"world position preserves rotation")
    a:SetProperty("WorldPosition",Vector3.new(5,6,7))
    vec(a.WorldPosition,Vector3.new(5,6,7),"explicit world position write")
    local localPos=a.Position
    a.Orientation=Vector3.new(15,-30,10)
    rot(a.CFrame,orient(Vector3.new(15,-30,10)),"local orientation write")
    vec(a.Position,localPos,"local orientation preserves position")
    local worldPos=a.WorldPosition
    a:SetProperty("WorldOrientation",Vector3.new(-20,25,30))
    rot(a.WorldCFrame,orient(Vector3.new(-20,25,30)),"world orientation write")
    vec(a.WorldPosition,worldPos,"world orientation preserves position")
    a.WorldRotation=Vector3.new(0,0,0)
    rot(a.WorldCFrame,CFrame.new(),"deprecated world rotation alias")
    a.Orientation=Vector3.new(0,0,0)
    a:SetProperty("SecondaryAxis",Vector3.new(1,2,0))
    vec(a.Axis,Vector3.new(1,0,0),"secondary preserves primary")
    vec(a.SecondaryAxis,Vector3.new(0,1,0),"secondary projected")
    a.Axis=Vector3.new(0,0,1)
    vec(a.Axis,Vector3.new(0,0,1),"axis write")
    vec(a.SecondaryAxis,Vector3.new(0,1,0),"axis preserves projected secondary")
    p.Rotation=Vector3.new(15,35,10)
    a.WorldAxis=Vector3.new(1,1,0)
    vec(a.WorldAxis,Vector3.new(1,1,0).Unit,"world axis write")
    local oldAxis=a.WorldAxis
    local expected=Vector3.new(1,0,1)
    local projected=(expected-oldAxis*expected:Dot(oldAxis)).Unit
    a:SetProperty("WorldSecondaryAxis",expected)
    vec(a.WorldAxis,oldAxis,"world secondary preserves primary")
    vec(a.WorldSecondaryAxis,projected,"world secondary projection")
    local invalidBefore=a.WorldCFrame
    a.WorldPosition={X=1,Y=2,Z=3}
    a.SecondaryAxis=Vector3.new()
    vec(a.WorldPosition,invalidBefore.Position,"invalid position no-op")
    rot(a.WorldCFrame,invalidBefore,"invalid axis no-op")
    a.WorldOrientation=Vector3.new(10,20,30)
    a.WorldPosition=Vector3.new(5,6,7)
    local b=Instance.new("Attachment",a)
    b.CFrame=CFrame.new(2,3,4)*CFrame.fromOrientation(.2,.3,.1)
    vec(b.WorldPosition,b.WorldCFrame.Position,"nested frame")
    vec(b.WorldAxis,b.WorldCFrame.RightVector,"nested axis")
    print("ATTACHMENT_LEGACY_FRAME_OK")
    """}; scene.Scripts.Add(lua);
Run(scene,lua,"ATTACHMENT_LEGACY_FRAME_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
restored.Scripts.Clear();
var read=new GameScript{Source="""
    local a=workspace:FindFirstDescendant("LegacyAttachment")
    local p=a.WorldPosition
    assert(math.abs(p.X-5)<.001 and math.abs(p.Y-6)<.001 and math.abs(p.Z-7)<.001)
    local cf=a.WorldCFrame
    local expected=CFrame.fromOrientation(math.rad(10),math.rad(20),math.rad(30))
    assert((cf.RightVector-expected.RightVector).Magnitude<.001 and (cf.UpVector-expected.UpVector).Magnitude<.001)
    print("ATTACHMENT_LEGACY_RELOAD_OK")
    """};
restored.Scripts.Add(read);
Run(restored,read,"ATTACHMENT_LEGACY_RELOAD_OK");

static void Run(GameProject scene, GameScript lua,string marker)
{
    var logs=new List<string>();
    new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
    if(!logs.SequenceEqual([marker,$"{lua.Name} finished."]))throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine(marker);
}

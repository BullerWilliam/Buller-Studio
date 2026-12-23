using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;

var scene=new GameProject();
var lua=new GameScript { Source="""
    local stage="initial"
    local function near(x,y) assert(math.abs(x-y)<0.001, stage..": "..tostring(x).." versus "..tostring(y)) end
    local function frame(actual,expected)
        assert(typeof(actual)=="CFrame",stage..": wrong type "..typeof(actual))
        local a={actual:GetComponents()}
        local b={expected:GetComponents()}
        for i=1,12 do near(a[i],b[i]) end
    end
    local p=Instance.new("Part",workspace)
    p:SetProperty("Name","FrameParent")
    p:SetProperty("Position",Vector3.new(10,20,30))
    p:SetProperty("Rotation",Vector3.new(20,35,-15))
    local a=Instance.new("Attachment",p)
    a:SetProperty("Name","FrameProbe")
    local localFrame=CFrame.new(2,-3,4)*CFrame.Angles(.2,-.4,.15)
    stage="a.CFrame=localFrame"
    a.CFrame=localFrame
    frame(a.CFrame,localFrame)
    frame(a:GetProperty("CFrame"),localFrame)
    frame(a.WorldCFrame,p:GetPivot()*localFrame)
    frame(a:GetProperty("WorldCFrame"),p:GetPivot()*localFrame)
    near(a.Position.X,2)
    near(a.Position.Y,-3)
    near(a.Position.Z,4)
    local target=CFrame.new(-5,6,7)*CFrame.Angles(-.35,.2,.1)
    stage="a.WorldCFrame=target"
    a.WorldCFrame=target
    frame(a.WorldCFrame,target)
    frame(a.CFrame,p:GetPivot():ToObjectSpace(target))
    near(a.WorldPosition.X,-5)
    near(a.WorldPosition.Y,6)
    near(a.WorldPosition.Z,7)
    stage=[[a:SetProperty("CFrame",localFrame)]]
    a:SetProperty("CFrame",localFrame)
    frame(a.CFrame,localFrame)
    stage="a.Position=Vector3.new(1,2,3)"
    a.Position=Vector3.new(1,2,3)
    frame(a.CFrame,CFrame.new(1,2,3)*localFrame.Rotation)
    stage="p.Position=Vector3.new(15,25,35)"
    p.Position=Vector3.new(15,25,35)
    frame(a.WorldCFrame,CFrame.new(15,25,35)*p:GetPivot().Rotation*a.CFrame)
    p:SetProperty("Position",Vector3.new(10,20,30))
    a:SetProperty("CFrame",localFrame)
    stage=[[local b=Instance.new("Attachment",a)]]
    local b=Instance.new("Attachment",a)
    b:SetProperty("CFrame",CFrame.new(1,2,3))
    frame(b.WorldCFrame,a.WorldCFrame*b.CFrame)
    stage="bone reference hierarchy"
    local mesh=Instance.new("MeshPart",workspace)
    mesh:SetProperty("Position",Vector3.new(12,9,3))
    mesh:SetProperty("Rotation",Vector3.new(0,30,0))
    local bone=Instance.new("Bone",mesh)
    assert(bone.Parent==mesh,"bone parent mesh")
    bone.CFrame=CFrame.new(3,2,1)
    frame(bone.WorldCFrame,mesh:GetPivot()*bone.CFrame)
    local childBone=Instance.new("Bone",bone)
    assert(childBone.Parent==bone,"child bone parent")
    childBone.CFrame=CFrame.new(-1,2,4)
    frame(childBone.WorldCFrame,bone.WorldCFrame*childBone.CFrame)
    stage=[[a:SetProperty("WorldCFrame",target)]]
    a:SetProperty("WorldCFrame",target)
    frame(a.WorldCFrame,target)
    frame(b.WorldCFrame,target*b.CFrame)
    a:SetProperty("WorldCFrame",{x=0})
    frame(a.WorldCFrame,target)
    stage=[[local named=Instance.new("Attachment",a)]]
    local named=Instance.new("Attachment",a)
    assert(named.Parent==a,"named attachment attached")
    named:SetProperty("Name","CFrame")
    frame(a.CFrame,p:GetPivot():ToObjectSpace(target))
    assert(a:FindFirstChild("CFrame")==named,"child named CFrame")
    stage=[[local free=Instance.new("Attachment")]]
    local free=Instance.new("Attachment")
    free.CFrame=target
    frame(free.WorldCFrame,target)
    free.WorldCFrame=localFrame
    frame(free.CFrame,localFrame)
    stage="local clone=a:Clone()"
    local clone=a:Clone()
    frame(clone.CFrame,a.CFrame)
    frame(clone.WorldCFrame,clone.CFrame)
    print("ATTACHMENT_FRAME_OK")
    """}; scene.Scripts.Add(lua);
Run(scene,lua,"ATTACHMENT_FRAME_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
restored.Scripts.Clear();
var read=new GameScript{Source="""
    local a=workspace:FindFirstDescendant("FrameProbe")
    local actual=a.WorldCFrame
    local expected=CFrame.new(-5,6,7)*CFrame.Angles(-.35,.2,.1)
    local x={actual:GetComponents()}
    local y={expected:GetComponents()}
    for i=1,12 do assert(math.abs(x[i]-y[i])<0.001) end
    print("ATTACHMENT_FRAME_RELOAD_OK")
    """};
restored.Scripts.Add(read);
Run(restored,read,"ATTACHMENT_FRAME_RELOAD_OK");

static void Run(GameProject scene, GameScript lua,string marker)
{
    var logs=new List<string>();
    new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
    if(!logs.SequenceEqual([marker,$"{lua.Name} finished."]))throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine(marker);
}

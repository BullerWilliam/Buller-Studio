using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local names={"ChinRaiser","ChinRaiserUpperLip","Corrugator","EyesLookDown","EyesLookLeft","EyesLookRight","EyesLookUp","FlatPucker","Funneler","JawDrop","JawLeft","JawRight","LeftBrowLowerer","LeftCheekPuff","LeftCheekRaiser","LeftDimpler","LeftEyeClosed","LeftEyeUpperLidRaiser","LeftInnerBrowRaiser","LeftLipCornerDown","LeftLipCornerPuller","LeftLipStretcher","LeftLowerLipDepressor","LeftNoseWrinkler","LeftOuterBrowRaiser","LeftUpperLipRaiser","LipPresser","LipsTogether","LowerLipSuck","MouthLeft","MouthRight","Pucker","RightBrowLowerer","RightCheekPuff","RightCheekRaiser","RightDimpler","RightEyeClosed","RightEyeUpperLidRaiser","RightInnerBrowRaiser","RightLipCornerDown","RightLipCornerPuller","RightLipStretcher","RightLowerLipDepressor","RightNoseWrinkler","RightOuterBrowRaiser","RightUpperLipRaiser","TongueDown","TongueOut","TongueUp","UpperLipSuck"}
    local head=Instance.new("MeshPart", workspace); head.Name="Head"
    local customHead=Instance.new("MeshPart", workspace); customHead.Name="CustomHead"
    local face=Instance.new("FaceControls",head)
    local custom=Instance.new("CustomFaceControls",customHead)
    assert(face and custom and face.Parent==head and custom.Parent==customHead, "create and parent face controls")
    assert(face:IsA("FaceControls") and custom:IsA("CustomFaceControls") and custom:IsA("FaceControls") and not face:IsA("CustomFaceControls"))
    for i,name in ipairs(names) do
        assert(face[name]==0 and custom[name]==0, "neutral default "..name)
        local value=i/#names
        face[name]=value
        custom:SetProperty(name,1-value)
        assert(math.abs(face:GetProperty(name)-value)<0.0001)
        assert(math.abs(custom[name]-(1-value))<0.0001)
    end
    local changed, signal=0,0
    face.Changed:Connect(function(name) if name=="JawDrop" then changed=changed+1 end end)
    face:GetPropertyChangedSignal("JawDrop"):Connect(function() signal=signal+1 end)
    face.JawDrop=2
    face.JawDrop=2
    assert(face.JawDrop==1 and changed==1 and signal==1)
    face.LeftEyeClosed=-1
    assert(face.LeftEyeClosed==0)
    assert(not pcall(function() face.JawDrop="bad" end))
    assert(not pcall(function() face.JawDrop=math.huge end))
    assert(face.JawDrop==1)
    local clone=head:Clone()
    clone.Name="HeadClone"; clone.Parent=workspace
    assert(clone.FaceControls.JawDrop==1 and clone.FaceControls.LeftEyeClosed==0)
    clone.FaceControls.JawDrop=0.25
    assert(face.JawDrop==1)
    print("FACE_CONTROLS_OK")
    """, "FACE_CONTROLS_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
var head = restored.Workspace.Children.Single(node => node.Name == "Head");
var face = head.Children.Single(node => node.Type == "FaceControls");
var newControl = new SceneNode { Type = "CustomFaceControls" };
if (GameProjectStore.CanParentNode(restored, face, restored.Workspace) ||
    GameProjectStore.CanParentNode(restored, newControl, head) ||
    GameProjectStore.CanParentNode(restored, new SceneNode { Type = "Folder" }, face) ||
    !GameProjectStore.CanParentDetachedNode(newControl, new SceneNode { Type = "MeshPart" }) ||
    GameProjectStore.CanParentDetachedNode(newControl, new SceneNode { Type = "Part" }))
    throw new Exception("Face controls require a single MeshPart attachment.");

Run(restored, """
    local face=workspace.Head.FaceControls
    local custom=workspace.CustomHead.CustomFaceControls
    assert(face.JawDrop==1 and face.LeftEyeClosed==0 and workspace.HeadClone.FaceControls.JawDrop==0.25)
    assert(math.abs(face.ChinRaiser-1/50)<0.0001 and math.abs(custom.ChinRaiser-(1-1/50))<0.0001)
    assert(face.UpperLipSuck==1 and custom.UpperLipSuck==0)
    print("FACE_CONTROLS_RELOAD_OK")
    """, "FACE_CONTROLS_RELOAD_OK");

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

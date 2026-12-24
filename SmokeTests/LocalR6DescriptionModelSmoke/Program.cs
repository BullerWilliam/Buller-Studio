using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript{Source="""
local players=game:GetService("Players")
assert(type(players.CreateHumanoidModelFromDescriptionAsync)=="function","local model generator missing")
local d=Instance.new("HumanoidDescription")
d.HeadColor=Color3.fromRGB(255,0,0)
d.TorsoColor=Color3.fromRGB(0,255,0)
d.LeftArmColor=Color3.fromRGB(0,0,255)
d.RightArmColor=Color3.fromRGB(255,255,0)
d.LeftLegColor=Color3.fromRGB(255,0,255)
d.RightLegColor=Color3.fromRGB(0,255,255)
local before=#players:GetPlayers()
local m=players:CreateHumanoidModelFromDescriptionAsync(d,Enum.HumanoidRigType.R6,Enum.AssetTypeVerification.Always)
assert(m:IsA("Model") and m.Parent==nil and m.PrimaryPart==m.HumanoidRootPart)
assert(m.Humanoid:IsA("Humanoid") and m.Humanoid.Animator:IsA("Animator") and m.HumanoidRootPart.Transparency==1)
assert(m.Head.Color.R==1 and m.Head.Color.G==0)
assert(m.Torso.Color.G==1 and m["Left Arm"].Color.B==1 and m["Left Leg"].Color.R==1)
local body=m:FindFirstChildOfClass("BodyColors")
assert(body.LeftArmColor3.B==1 and body.RightLegColor3.G==1)
assert(m.HumanoidRootPart.RootJoint.Part0==m.HumanoidRootPart and m.HumanoidRootPart.RootJoint.Part1==m.Torso)
assert(m.Torso.Neck.Part1==m.Head and m.Torso["Left Shoulder"].Part1==m["Left Arm"])
assert(m.Torso["Right Hip"].Part1==m["Right Leg"])
local h=m.Humanoid
assert(type(h.GetAppliedDescription)=="function","R6 applied description cache missing")
local cached=h:GetAppliedDescription()
assert(cached.Parent==nil and cached:IsA("HumanoidDescription") and cached.HeadColor.R==1)
cached.HeadColor=Color3.new(0,0,0)
assert(h:GetAppliedDescription().HeadColor.R==1)
local hits=0
local expected=d
local con=h.ApplyDescriptionFinished:Connect(function(applied)
    assert(applied==expected and m.Head.Color.B==1 and body.HeadColor3.B==1)
    assert(h:GetAppliedDescription().HeadColor.B==1)
    hits=hits+1
end)
local properties=0
local propertyCon=m.Head:GetPropertyChangedSignal("Color"):Connect(function()
    assert(m.Head.Color.B==1 and body.HeadColor3.B==1 and h:GetAppliedDescription().HeadColor.B==1)
    properties=properties+1
end)
d.HeadColor=Color3.new(0,0,1)
h:ApplyDescriptionAsync(d,Enum.AssetTypeVerification.Default)
assert(hits==1 and properties==1 and m.Head.Color.B==1 and body.HeadColor3.B==1)
propertyCon:Disconnect()
m.Head.Color=Color3.new(1,0,0)
body.HeadColor3=Color3.new(0,1,0)
assert(h:GetAppliedDescription().HeadColor.B==1)
h:ApplyDescriptionResetAsync(d)
assert(hits==2 and body.HeadColor3.B==1 and m.Head.Color.B==1)
d.Shirt=123
assert(not pcall(function() h:ApplyDescriptionAsync(d) end))
assert(hits==2 and m.Head.Color.B==1 and h:GetAppliedDescription().Shirt==0)
d.Shirt=0
local duplicate=m.Head:Clone()
duplicate.Parent=m
assert(not pcall(function() h:ApplyDescriptionResetAsync(d) end))
assert(hits==2 and m.Head.Color.B==1)
duplicate:Destroy()
local left=m["Left Arm"]
left.Parent=nil
assert(not pcall(function() h:ApplyDescriptionAsync(d) end))
assert(hits==2 and body.HeadColor3.B==1 and h:GetAppliedDescription().HeadColor.B==1)
left.Parent=m
d:AddEmote("Unsupported",123)
assert(not pcall(function() h:ApplyDescriptionAsync(d) end))
d:RemoveEmote("Unsupported")
assert(hits==2 and m.Head.Color.B==1)
con:Disconnect()
d.HeadColor=Color3.new(0,0,0)
assert(m.Head.Color.B==1 and h:GetAppliedDescription().HeadColor.B==1)
assert(not pcall(function() Instance.new("Humanoid"):GetAppliedDescription() end))
local second=players:CreateHumanoidModelFromDescriptionAsync(d,Enum.HumanoidRigType.R6)
assert(second.Head.Color.R==0 and second.Head~=m.Head)
local secondCon=second.Humanoid.ApplyDescriptionFinished:Connect(function() error("unexpected second rig signal") end)
second:Destroy()
assert(not secondCon.Connected)
m.Name="LocalNPC"
m.Parent=workspace
assert(m.Parent==workspace and #players:GetPlayers()==before and players:GetPlayerFromCharacter(m)==nil)
local copy=m:Clone()
assert(copy.Parent==nil and copy.Torso.Neck.Part1==copy.Head and copy.PrimaryPart==copy.HumanoidRootPart)
assert(copy.Humanoid:GetAppliedDescription().HeadColor.B==1)
copy.Humanoid:ApplyDescriptionAsync(d)
assert(copy.Head.Color.B==0 and m.Head.Color.B==1 and hits==2)
copy:Destroy()
local function bad(fn) assert(not pcall(fn)) end
bad(function() players:CreateHumanoidModelFromDescriptionAsync({},Enum.HumanoidRigType.R6) end)
bad(function() players:CreateHumanoidModelFromDescriptionAsync(d,Enum.HumanoidRigType.R15) end)
bad(function() players:CreateHumanoidModelFromDescriptionAsync(d,"Fake") end)
d.Shirt=123
bad(function() players:CreateHumanoidModelFromDescriptionAsync(d,Enum.HumanoidRigType.R6) end)
d.Shirt=0
d.HatAccessory="123"
bad(function() players:CreateHumanoidModelFromDescriptionAsync(d,Enum.HumanoidRigType.R6) end)
d.HatAccessory=""
d.UseAvatarSettings=true
bad(function() players:CreateHumanoidModelFromDescriptionAsync(d,Enum.HumanoidRigType.R6) end)
d.UseAvatarSettings=false
d.HeightScale=2
bad(function() players:CreateHumanoidModelFromDescriptionAsync(d,Enum.HumanoidRigType.R6) end)
d.HeightScale=1
d:Destroy()
bad(function() players:CreateHumanoidModelFromDescriptionAsync(d,Enum.HumanoidRigType.R6) end)
print("LOCAL_R6_DESCRIPTION_MODEL_OK")
"""};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene,output:logs.Add);
runtime.Run(lua.Id);
if(!logs.Contains("LOCAL_R6_DESCRIPTION_MODEL_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
var model=scene.Workspace.Children.Single(n=>n.Name=="LocalNPC");
var head=model.Children.Single(n=>n.Name=="Head");
if(BodyColorsService.BuildOverrides(scene.Workspace).GetValueOrDefault(head.Id)!="#0000FF"||head.Color!="#0000FF")
    throw new Exception("Applied color is not reflected in the real renderer override data.");
var parts=GameProjectStore.Flatten(model.Children).Where(SceneNodeTypes.IsBasePart).ToDictionary(n=>n.Id);
var motors=GameProjectStore.Flatten(model.Children).Where(n=>n.Type=="Motor6D").ToArray();
if(parts.Count!=7||motors.Length!=6||motors.Any(n=>!parts.ContainsKey(n.Part0)||!parts.ContainsKey(n.Part1)))throw new Exception("Invalid generated hierarchy.");
foreach(var joint in motors)
{
    var a=parts[joint.Part0];var b=parts[joint.Part1];
    if(Enumerable.Range(0,3).Any(i=>Math.Abs(a.Position[i]+joint.Part0OffsetPosition[i]-b.Position[i]-joint.Part1OffsetPosition[i])>1e-6))
        throw new Exception("Generated joint frames do not meet: "+joint.Name);
}
var root=parts[model.PrimaryPart];
var originalPositions=parts.Values.ToDictionary(n=>n.Id,n=>(float[])n.Position.Clone());
root.Anchored=true;
root.Position=[20,15,12];
scene.Workspace.Gravity=0;
var physics=new PhysicsSimulationService(scene,_=>{});
physics.Step(.02f);
foreach(var part in parts.Values)
    if(Enumerable.Range(0,3).Any(i=>Math.Abs(part.Position[i]-originalPositions[part.Id][i]-root.Position[i])>1e-4))
        throw new Exception("Local joint solver did not preserve the rig after root translation.");
root.Anchored=false;
var saved=JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions);
var restored=JsonSerializer.Deserialize<GameProject>(saved,GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
var persisted=restored.Workspace.Children.Single(n=>n.Name=="LocalNPC");
var restoredNodes=GameProjectStore.Flatten(persisted.Children).ToDictionary(n=>n.Id);
if(!restoredNodes.ContainsKey(persisted.PrimaryPart)||restoredNodes.Values.Count(n=>n.Type=="Motor6D")!=6||
   restoredNodes.Values.Where(n=>n.Type=="Motor6D").Any(n=>!restoredNodes.ContainsKey(n.Part0)||!restoredNodes.ContainsKey(n.Part1)))
    throw new Exception("Generated rig failed persistence.");
var verify=new GameScript{Source="""
local m=workspace.LocalNPC
assert(m.Humanoid:GetAppliedDescription().HeadColor.B==1 and m.Head.Color.B==1)
local desc=m.Humanoid:GetAppliedDescription()
assert(desc.Parent==nil)
desc.HeadColor=Color3.new(1,0,0)
m.Humanoid:ApplyDescriptionAsync(desc)
assert(m.Head.Color.R==1 and m:FindFirstChildOfClass("BodyColors").HeadColor3.R==1)
print("LOCAL_R6_APPEARANCE_RELOAD_OK")
"""};
restored.Scripts.Add(verify);
var reloadLogs=new List<string>();
new LuaXRuntime(restored,output:reloadLogs.Add).Run(verify.Id);
if(!reloadLogs.Contains("LOCAL_R6_APPEARANCE_RELOAD_OK"))throw new Exception(string.Join(Environment.NewLine,reloadLogs));
Console.WriteLine("LOCAL_R6_DESCRIPTION_MODEL_OK");
Console.WriteLine("LOCAL_R6_APPEARANCE_RELOAD_OK");

using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript{Source="""
local function check(fn,label) assert(not pcall(fn),"expected rejection "..label) end
local m=Instance.new("Model",workspace); m.Name="Rigs"
local h=Instance.new("Humanoid",m)
assert(type(h.GetLimb)=="function" and type(h.GetBodyPartR15)=="function","limb query API missing")
local function part(n) local p=Instance.new("Part",m); p.Name=n; return p end
local map={ Head="Head",UpperTorso="Torso",LowerTorso="Torso",LeftFoot="LeftLeg",LeftLowerLeg="LeftLeg",LeftUpperLeg="LeftLeg",RightFoot="RightLeg",RightLowerLeg="RightLeg",RightUpperLeg="RightLeg",LeftHand="LeftArm",LeftLowerArm="LeftArm",LeftUpperArm="LeftArm",RightHand="RightArm",RightLowerArm="RightArm",RightUpperArm="RightArm",HumanoidRootPart="Unknown" }
for n,l in pairs(map) do
    local p=part(n)
    assert(h:GetLimb(p)==Enum.Limb[l],n.." limb")
    assert(h:GetBodyPartR15(p)==Enum.BodyPartR15[n=="HumanoidRootPart" and "RootPart" or n],n.." R15")
end
local r6={ ["Left Arm"]="LeftArm",["Right Arm"]="RightArm",["Left Leg"]="LeftLeg",["Right Leg"]="RightLeg",Torso="Torso" }
for n,l in pairs(r6) do local p=part(n); assert(h:GetLimb(p)==Enum.Limb[l]); assert(h:GetBodyPartR15(p)==Enum.BodyPartR15.Unknown) end
local accessory=Instance.new("Accessory",m); accessory.Name="Head"
assert(h:GetLimb(accessory)==Enum.Limb.Unknown and h:GetBodyPartR15(accessory)==Enum.BodyPartR15.Unknown)
local nested=Instance.new("Part",accessory); nested.Name="LeftFoot"
check(function() h:GetLimb(nested) end,"case 1")
assert(h:GetBodyPartR15(nested)==Enum.BodyPartR15.Unknown)
local other=Instance.new("Model",workspace); local external=Instance.new("Part",other); external.Name="Head"
check(function() h:GetLimb(external) end,"case 2")
assert(h:GetBodyPartR15(external)==Enum.BodyPartR15.Unknown)
check(function() h:GetLimb(nil) end,"case 3")
check(function() h:GetBodyPartR15({}) end,"case 4")
check(function() h:GetLimb(m.Head,1) end,"case 5")
local changing=part("Invalid"); assert(h:GetLimb(changing)==Enum.Limb.Unknown)
changing.Name="RightHand"; assert(h:GetLimb(changing)==Enum.Limb.RightArm)
changing.Parent=other; check(function() h:GetLimb(changing) end,"case 6")
changing.Parent=m; assert(h:GetBodyPartR15(changing)==Enum.BodyPartR15.RightHand)
changing:Destroy(); check(function() h:GetLimb(changing) end,"case 7")
local copy=m:Clone(); assert(copy.Humanoid:GetLimb(copy.LeftFoot)==Enum.Limb.LeftLeg)
assert(copy.Humanoid:GetBodyPartR15(copy.LeftFoot)==Enum.BodyPartR15.LeftFoot)
check(function() copy.Humanoid:GetLimb(m.LeftFoot) end,"case 8")
copy:Destroy(); h:Destroy(); check(function() h:GetLimb(m.LeftFoot) end,"case 9")
local fresh=Instance.new("Humanoid",m)
assert(fresh:GetLimb(m.LeftFoot)==Enum.Limb.LeftLeg)
print("LOCAL_HUMANOID_LIMB_OK")
"""};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene,output:logs.Add);
runtime.Run(lua.Id);
if(!logs.Contains("LOCAL_HUMANOID_LIMB_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
var saved=JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions);
var restored=JsonSerializer.Deserialize<GameProject>(saved,GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
var reload=new GameScript{Source="""
local m=workspace.Rigs;local h=m.Humanoid
assert(h:GetLimb(m.LeftFoot)==Enum.Limb.LeftLeg)
assert(h:GetBodyPartR15(m.LeftFoot)==Enum.BodyPartR15.LeftFoot)
assert(h:GetLimb(m["Right Arm"])==Enum.Limb.RightArm)
print("LOCAL_HUMANOID_LIMB_RELOAD_OK")
"""};
restored.Scripts.Clear();restored.Scripts.Add(reload);logs.Clear();new LuaXRuntime(restored,output:logs.Add).Run(reload.Id);
if(!logs.Contains("LOCAL_HUMANOID_LIMB_RELOAD_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_HUMANOID_LIMB_OK");Console.WriteLine("LOCAL_HUMANOID_LIMB_RELOAD_OK");

using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local desc=Instance.new("HumanoidDescription",workspace); desc.Name="Description"
    local rules=Instance.new("AvatarRules",desc)
    assert(rules and rules.Parent==desc,"create AvatarRules")
    local accessory=Instance.new("AvatarAccessoryRules",rules)
    local animation=Instance.new("AvatarAnimationRules",rules)
    local body=Instance.new("AvatarBodyRules",rules)
    local clothing=Instance.new("AvatarClothingRules",rules)
    local collision=Instance.new("AvatarCollisionRules",rules)
    assert(accessory.Parent==rules and animation.Parent==rules and body.Parent==rules and clothing.Parent==rules and collision.Parent==rules,"all rule categories")
    assert(accessory.EnableVFX and accessory.EnableSound and accessory.EnableEmissives and accessory.EnableSpawnEffects and accessory.HeadAccessoryOverride==-1 and accessory.LimitMethod==Enum.AvatarSettingsAccessoryLimitMethod.Remove,"accessory defaults")
    assert(animation.AnimationPacksMode==Enum.AvatarSettingsAnimationPacksMode.PlayerChoice and animation.WalkAnimationOverride==-1,"animation defaults")
    assert(body.AvatarType==Enum.GameAvatarType.R15 and body.CustomWorldHeight.Min==5.5 and body.CustomWorldHeight.Max==5.5,"body defaults")
    assert(clothing.LimitBounds==Vector3.zero and clothing.ClassicPantsOverride==-1,"clothing defaults")
    assert(collision.BodyPartsCollidableOnDeath and collision.HitboxSize==Vector3.new(2,5.5,1) and collision.SingleColliderSize==Vector3.new(2,3,1),"collision defaults")
    local changed=0
    accessory:GetPropertyChangedSignal("HeadAccessoryOverride"):Connect(function() changed=changed+1 end)
    accessory.HeadAccessoryOverride=16777217; accessory.HeadAccessoryOverride=16777217
    accessory.EnableVFX=false; accessory.LimitBounds=Vector3.new(50,20,10)
    accessory.AccessoryMode=Enum.AvatarSettingsAccessoryMode.CustomLimit; accessory.LimitMethod=Enum.AvatarSettingsAccessoryLimitMethod.Scale
    animation.AnimationPacksMode=Enum.AvatarSettingsAnimationPacksMode.StandardR6; animation.WalkAnimationOverride=12345; animation.CheerEmoteOverride=0
    body.BuildMode=Enum.AvatarSettingsBuildMode.CustomBuild; body.CustomBuildHeight=NumberRange.new(.9,1.05); body.CustomWorldHeight=NumberRange.new(4,6); body.TorsoOverride=0
    clothing.ClothingMode=Enum.AvatarSettingsClothingMode.CustomLimit; clothing.JacketAccessoryOverride=555; clothing.LimitBounds=Vector3.new(1,2,3)
    collision.CollisionMode=Enum.AvatarSettingsCollisionMode.SingleCollider; collision.TouchAndQueryDetectionMode=Enum.AvatarSettingsTouchAndQueryDetectionMode.UseHitbox
    collision.HitboxSize=Vector3.new(3,6,2); collision.BodyPartsCollidableOnDeath=false
    assert(changed==1 and accessory.HeadAccessoryOverride==16777217 and accessory.EnableVFX==false and accessory.LimitBounds.X==50,"typed values")
    assert(animation.CheerEmoteOverride==0 and body.TorsoOverride==0 and body.CustomWorldHeight.Max==6 and clothing.JacketAccessoryOverride==555 and collision.HitboxSize.Y==6,"category values")
    assert(not pcall(function() accessory.HeadAccessoryOverride=-2 end) and not pcall(function() animation.WalkAnimationOverride=1.5 end),"asset validation")
    assert(not pcall(function() accessory.LimitMethod="invalid" end) and not pcall(function() body.CustomBuildHeight={} end),"typed validation")
    local duplicate=Instance.new("AvatarAccessoryRules",rules)
    assert(duplicate.Parent==nil,"duplicate category rejected")
    local bad=Instance.new("Folder",rules); assert(bad.Parent==nil,"invalid category rejected")
    local second=Instance.new("AvatarRules",desc); assert(second.Parent==nil,"duplicate rule tree rejected")
    local clone=desc:Clone(); clone.Name="Clone"; clone.Parent=workspace
    clone.AvatarRules.AvatarAccessoryRules.HeadAccessoryOverride=9
    assert(accessory.HeadAccessoryOverride==16777217,"clone independence")
    print("AVATAR_RULES_AUTHORING_OK")
    """, "AVATAR_RULES_AUTHORING_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored, """
    local rules=workspace.Description.AvatarRules
    assert(rules.AvatarAccessoryRules.HeadAccessoryOverride==16777217 and rules.AvatarAccessoryRules.EnableVFX==false and rules.AvatarAccessoryRules.LimitBounds.X==50,"restored accessory")
    assert(rules.AvatarAnimationRules.WalkAnimationOverride==12345 and rules.AvatarAnimationRules.AnimationPacksMode==Enum.AvatarSettingsAnimationPacksMode.StandardR6,"restored animation")
    assert(rules.AvatarBodyRules.CustomWorldHeight.Max==6 and rules.AvatarClothingRules.JacketAccessoryOverride==555 and rules.AvatarCollisionRules.HitboxSize.Y==6,"restored other rules")
    assert(workspace.Clone.AvatarRules.AvatarAccessoryRules.HeadAccessoryOverride==9,"restored clone")
    print("AVATAR_RULES_AUTHORING_RELOAD_OK")
    """, "AVATAR_RULES_AUTHORING_RELOAD_OK");

Run(new GameProject(), """
    local rules=Instance.new("AvatarRules",workspace)
    local v=Instance.new("AvatarAccessoryRules",rules)
    v.AccessoryMode=Enum.AvatarSettingsAccessoryMode.PlayerChoice; assert(v.AccessoryMode==Enum.AvatarSettingsAccessoryMode.PlayerChoice,"AvatarAccessoryRules.AccessoryMode")
    v.BackAccessoryOverride=16777217; assert(v.BackAccessoryOverride==16777217,"AvatarAccessoryRules.BackAccessoryOverride")
    v.EnableEmissives=false; assert(v.EnableEmissives==false,"AvatarAccessoryRules.EnableEmissives")
    v.EnableSound=false; assert(v.EnableSound==false,"AvatarAccessoryRules.EnableSound")
    v.EnableSpawnEffects=false; assert(v.EnableSpawnEffects==false,"AvatarAccessoryRules.EnableSpawnEffects")
    v.EnableVFX=false; assert(v.EnableVFX==false,"AvatarAccessoryRules.EnableVFX")
    v.FaceAccessoryOverride=16777217; assert(v.FaceAccessoryOverride==16777217,"AvatarAccessoryRules.FaceAccessoryOverride")
    v.FrontAccessoryOverride=16777217; assert(v.FrontAccessoryOverride==16777217,"AvatarAccessoryRules.FrontAccessoryOverride")
    v.HairAccessoryOverride=16777217; assert(v.HairAccessoryOverride==16777217,"AvatarAccessoryRules.HairAccessoryOverride")
    v.HeadAccessoryOverride=16777217; assert(v.HeadAccessoryOverride==16777217,"AvatarAccessoryRules.HeadAccessoryOverride")
    v.LimitBounds=Vector3.new(2,3,4); assert(v.LimitBounds==Vector3.new(2,3,4),"AvatarAccessoryRules.LimitBounds")
    v.LimitMethod=Enum.AvatarSettingsAccessoryLimitMethod.Scale; assert(v.LimitMethod==Enum.AvatarSettingsAccessoryLimitMethod.Scale,"AvatarAccessoryRules.LimitMethod")
    v.NeckAccessoryOverride=16777217; assert(v.NeckAccessoryOverride==16777217,"AvatarAccessoryRules.NeckAccessoryOverride")
    v.ShoulderAccessoryOverride=16777217; assert(v.ShoulderAccessoryOverride==16777217,"AvatarAccessoryRules.ShoulderAccessoryOverride")
    v.WaistAccessoryOverride=16777217; assert(v.WaistAccessoryOverride==16777217,"AvatarAccessoryRules.WaistAccessoryOverride")
    local v=Instance.new("AvatarAnimationRules",rules)
    v.AnimationPacksMode=Enum.AvatarSettingsAnimationPacksMode.PlayerChoice; assert(v.AnimationPacksMode==Enum.AvatarSettingsAnimationPacksMode.PlayerChoice,"AvatarAnimationRules.AnimationPacksMode")
    v.CheerEmoteOverride=16777217; assert(v.CheerEmoteOverride==16777217,"AvatarAnimationRules.CheerEmoteOverride")
    v.ClimbAnimationOverride=16777217; assert(v.ClimbAnimationOverride==16777217,"AvatarAnimationRules.ClimbAnimationOverride")
    v.Dance2EmoteOverride=16777217; assert(v.Dance2EmoteOverride==16777217,"AvatarAnimationRules.Dance2EmoteOverride")
    v.Dance3EmoteOverride=16777217; assert(v.Dance3EmoteOverride==16777217,"AvatarAnimationRules.Dance3EmoteOverride")
    v.DanceEmoteOverride=16777217; assert(v.DanceEmoteOverride==16777217,"AvatarAnimationRules.DanceEmoteOverride")
    v.FallAnimationOverride=16777217; assert(v.FallAnimationOverride==16777217,"AvatarAnimationRules.FallAnimationOverride")
    v.IdleAltAnimationOverride=16777217; assert(v.IdleAltAnimationOverride==16777217,"AvatarAnimationRules.IdleAltAnimationOverride")
    v.IdleAnimationOverride=16777217; assert(v.IdleAnimationOverride==16777217,"AvatarAnimationRules.IdleAnimationOverride")
    v.JumpAnimationOverride=16777217; assert(v.JumpAnimationOverride==16777217,"AvatarAnimationRules.JumpAnimationOverride")
    v.LaughEmoteOverride=16777217; assert(v.LaughEmoteOverride==16777217,"AvatarAnimationRules.LaughEmoteOverride")
    v.MoodAnimationOverride=16777217; assert(v.MoodAnimationOverride==16777217,"AvatarAnimationRules.MoodAnimationOverride")
    v.PointEmoteOverride=16777217; assert(v.PointEmoteOverride==16777217,"AvatarAnimationRules.PointEmoteOverride")
    v.RunAnimationOverride=16777217; assert(v.RunAnimationOverride==16777217,"AvatarAnimationRules.RunAnimationOverride")
    v.SwimAnimationOverride=16777217; assert(v.SwimAnimationOverride==16777217,"AvatarAnimationRules.SwimAnimationOverride")
    v.SwimIdleAnimationOverride=16777217; assert(v.SwimIdleAnimationOverride==16777217,"AvatarAnimationRules.SwimIdleAnimationOverride")
    v.WalkAnimationOverride=16777217; assert(v.WalkAnimationOverride==16777217,"AvatarAnimationRules.WalkAnimationOverride")
    v.WaveEmoteOverride=16777217; assert(v.WaveEmoteOverride==16777217,"AvatarAnimationRules.WaveEmoteOverride")
    local v=Instance.new("AvatarBodyRules",rules)
    v.AvatarType=Enum.GameAvatarType.R6; assert(v.AvatarType==Enum.GameAvatarType.R6,"AvatarBodyRules.AvatarType")
    v.BuildMode=Enum.AvatarSettingsBuildMode.PlayerChoice; assert(v.BuildMode==Enum.AvatarSettingsBuildMode.PlayerChoice,"AvatarBodyRules.BuildMode")
    v.CustomBuildBodyType=NumberRange.new(2,3); assert(v.CustomBuildBodyType.Min==2 and v.CustomBuildBodyType.Max==3,"AvatarBodyRules.CustomBuildBodyType")
    v.CustomBuildHead=NumberRange.new(2,3); assert(v.CustomBuildHead.Min==2 and v.CustomBuildHead.Max==3,"AvatarBodyRules.CustomBuildHead")
    v.CustomBuildHeight=NumberRange.new(2,3); assert(v.CustomBuildHeight.Min==2 and v.CustomBuildHeight.Max==3,"AvatarBodyRules.CustomBuildHeight")
    v.CustomBuildProportions=NumberRange.new(2,3); assert(v.CustomBuildProportions.Min==2 and v.CustomBuildProportions.Max==3,"AvatarBodyRules.CustomBuildProportions")
    v.CustomBuildWidth=NumberRange.new(2,3); assert(v.CustomBuildWidth.Min==2 and v.CustomBuildWidth.Max==3,"AvatarBodyRules.CustomBuildWidth")
    v.CustomWorldHeight=NumberRange.new(2,3); assert(v.CustomWorldHeight.Min==2 and v.CustomWorldHeight.Max==3,"AvatarBodyRules.CustomWorldHeight")
    v.HeadOverride=16777217; assert(v.HeadOverride==16777217,"AvatarBodyRules.HeadOverride")
    v.LeftArmOverride=16777217; assert(v.LeftArmOverride==16777217,"AvatarBodyRules.LeftArmOverride")
    v.LeftLegOverride=16777217; assert(v.LeftLegOverride==16777217,"AvatarBodyRules.LeftLegOverride")
    v.RightArmOverride=16777217; assert(v.RightArmOverride==16777217,"AvatarBodyRules.RightArmOverride")
    v.RightLegOverride=16777217; assert(v.RightLegOverride==16777217,"AvatarBodyRules.RightLegOverride")
    v.ScaleMode=Enum.AvatarSettingsScaleMode.PlayerChoice; assert(v.ScaleMode==Enum.AvatarSettingsScaleMode.PlayerChoice,"AvatarBodyRules.ScaleMode")
    v.TorsoOverride=16777217; assert(v.TorsoOverride==16777217,"AvatarBodyRules.TorsoOverride")
    local v=Instance.new("AvatarClothingRules",rules)
    v.ClassicPantsOverride=16777217; assert(v.ClassicPantsOverride==16777217,"AvatarClothingRules.ClassicPantsOverride")
    v.ClassicShirtOverride=16777217; assert(v.ClassicShirtOverride==16777217,"AvatarClothingRules.ClassicShirtOverride")
    v.ClassicTShirtOverride=16777217; assert(v.ClassicTShirtOverride==16777217,"AvatarClothingRules.ClassicTShirtOverride")
    v.ClothingMode=Enum.AvatarSettingsClothingMode.PlayerChoice; assert(v.ClothingMode==Enum.AvatarSettingsClothingMode.PlayerChoice,"AvatarClothingRules.ClothingMode")
    v.DressSkirtAccessoryOverride=16777217; assert(v.DressSkirtAccessoryOverride==16777217,"AvatarClothingRules.DressSkirtAccessoryOverride")
    v.JacketAccessoryOverride=16777217; assert(v.JacketAccessoryOverride==16777217,"AvatarClothingRules.JacketAccessoryOverride")
    v.LeftShoeAccessoryOverride=16777217; assert(v.LeftShoeAccessoryOverride==16777217,"AvatarClothingRules.LeftShoeAccessoryOverride")
    v.LimitBounds=Vector3.new(2,3,4); assert(v.LimitBounds==Vector3.new(2,3,4),"AvatarClothingRules.LimitBounds")
    v.PantsAccessoryOverride=16777217; assert(v.PantsAccessoryOverride==16777217,"AvatarClothingRules.PantsAccessoryOverride")
    v.RightShoeAccessoryOverride=16777217; assert(v.RightShoeAccessoryOverride==16777217,"AvatarClothingRules.RightShoeAccessoryOverride")
    v.ShirtAccessoryOverride=16777217; assert(v.ShirtAccessoryOverride==16777217,"AvatarClothingRules.ShirtAccessoryOverride")
    v.ShortsAccessoryOverride=16777217; assert(v.ShortsAccessoryOverride==16777217,"AvatarClothingRules.ShortsAccessoryOverride")
    v.SweaterAccessoryOverride=16777217; assert(v.SweaterAccessoryOverride==16777217,"AvatarClothingRules.SweaterAccessoryOverride")
    v.TShirtAccessoryOverride=16777217; assert(v.TShirtAccessoryOverride==16777217,"AvatarClothingRules.TShirtAccessoryOverride")
    local v=Instance.new("AvatarCollisionRules",rules)
    v.BodyPartsCollidableOnDeath=false; assert(v.BodyPartsCollidableOnDeath==false,"AvatarCollisionRules.BodyPartsCollidableOnDeath")
    v.CollisionMode=Enum.AvatarSettingsCollisionMode.Default; assert(v.CollisionMode==Enum.AvatarSettingsCollisionMode.Default,"AvatarCollisionRules.CollisionMode")
    v.HitboxSize=Vector3.new(2,3,4); assert(v.HitboxSize==Vector3.new(2,3,4),"AvatarCollisionRules.HitboxSize")
    v.SingleColliderSize=Vector3.new(2,3,4); assert(v.SingleColliderSize==Vector3.new(2,3,4),"AvatarCollisionRules.SingleColliderSize")
    v.TouchAndQueryDetectionMode=Enum.AvatarSettingsTouchAndQueryDetectionMode.UseParts; assert(v.TouchAndQueryDetectionMode==Enum.AvatarSettingsTouchAndQueryDetectionMode.UseParts,"AvatarCollisionRules.TouchAndQueryDetectionMode")
    print("AVATAR_RULES_ALL_FIELDS_OK")
    """, "AVATAR_RULES_ALL_FIELDS_OK");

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

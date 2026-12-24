using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local frame = CFrame.new(5,-2,7)*CFrame.Angles(.7,-.4,1.3)
    local move = Vector3.new(2,10,-4)
    local shifted = frame + move
    assert(typeof(shifted)=='CFrame' and shifted.Position==Vector3.new(7,8,3),'world translation')
    assert(frame.Position==Vector3.new(5,-2,7),'source unchanged')
    local previous={frame:GetComponents()}; local next={shifted:GetComponents()}
    for i=4,12 do assert(previous[i]==next[i],'exact orientation preservation') end
    assert((shifted-move).Position==frame.Position)
    assert((frame-move).Position==Vector3.new(3,-12,11))
    local rotated = CFrame.Angles(0,math.pi/2,0)
    assert((rotated+Vector3.xAxis).Position==Vector3.xAxis)
    assert((rotated*CFrame.new(Vector3.xAxis)).Position~=Vector3.xAxis)
    local originless=frame-frame.Position
    assert(originless.Position==Vector3.zero and originless.RightVector==frame.RightVector)
    assert(frame.p==frame.Position and frame.x==frame.X and frame.y==frame.Y and frame.z==frame.Z)
    assert(frame.lookVector==frame.LookVector and frame.rightVector==frame.RightVector and frame.upVector==frame.UpVector)
    local legacy={frame:components()}
    assert(#legacy==12)
    for i=1,12 do assert(legacy[i]==previous[i]) end
    local holder=Instance.new('CFrameValue',workspace)
    holder.Value=shifted
    assert(holder.Value.Position==shifted.Position and holder.Value.RightVector==shifted.RightVector)
    local unsupported=CFrame.new(0,0,0,2,0,0,0,1,0,0,0,1)
    local moved=unsupported+Vector3.one
    assert(moved.Position==Vector3.one and moved.RightVector==unsupported.RightVector)
    assert((CFrame.new(3e38,0,0)+Vector3.new(3e38,0,0))==nil)
    assert((frame+Vector2.one)==nil and (frame-{})==nil and (frame+1)==nil)
    print('CFRAME_TRANSLATION_OPERATORS_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("CFRAME_TRANSLATION_OPERATORS_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("CFRAME_TRANSLATION_OPERATORS_OK");

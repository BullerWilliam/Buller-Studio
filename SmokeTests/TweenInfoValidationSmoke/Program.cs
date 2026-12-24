using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    assert(Enum.EasingStyle.Bezier~=nil and Enum.EasingStyle.Spring~=nil,'documented reserved easing names')
    assert(not pcall(TweenInfo.new,1,Enum.EasingStyle.Bezier) and not pcall(TweenInfo.new,1,Enum.EasingStyle.Spring),'reserved easing styles rejected')
    assert(not pcall(TweenInfo.new,1,'Unknown') and not pcall(TweenInfo.new,1,Enum.Material.Plastic),'invalid easing style rejected')
    assert(not pcall(TweenInfo.new,1,Enum.EasingStyle.Linear,'BadDirection'),'invalid easing direction rejected')
    assert(not pcall(TweenInfo.new,{},Enum.EasingStyle.Linear) and not pcall(TweenInfo.new,'1'),'invalid duration type')
    assert(not pcall(TweenInfo.new,math.huge) and not pcall(TweenInfo.new,0/0),'nonfinite duration')
    assert(not pcall(TweenInfo.new,1,nil,nil,'2') and not pcall(TweenInfo.new,1,nil,nil,math.huge),'invalid repeat count')
    assert(not pcall(TweenInfo.new,1,nil,nil,0,1) and not pcall(TweenInfo.new,1,nil,nil,0,'true'),'invalid reverses type')
    assert(not pcall(TweenInfo.new,1,nil,nil,0,false,'1') and not pcall(TweenInfo.new,1,nil,nil,0,false,0/0),'invalid delay')
    assert(TweenInfo.new()==TweenInfo.new(1,Enum.EasingStyle.Quad,Enum.EasingDirection.Out,0,false,0),'defaults')
    assert(TweenInfo.new(nil,nil,nil,nil,nil,nil)==TweenInfo.new(),'explicit nil defaults preserved')
    assert(TweenInfo:new(.5).Time==.5,'local actual library receiver preserved')
    local ts=game:GetService('TweenService')
    for _,style in ipairs({'Linear','Sine','Back','Quad','Quart','Quint','Bounce','Elastic','Exponential','Circular','Cubic'}) do
        for _,direction in ipairs({'In','Out','InOut'}) do
            local info=TweenInfo.new(.5,Enum.EasingStyle[style],Enum.EasingDirection[direction],-1,true,.25)
            assert(info.EasingStyle==Enum.EasingStyle[style] and info.EasingDirection==Enum.EasingDirection[direction] and info.RepeatCount==-1 and info.Reverses and info.DelayTime==.25,'valid enums')
            assert(math.isfinite(ts:GetValue(.5,info.EasingStyle,info.EasingDirection)),'supported easing path')
        end
    end
    assert(not pcall(function() ts:GetValue(.5,Enum.EasingStyle.Spring,Enum.EasingDirection.Out) end),'unsupported GetValue still rejects')
    assert(TweenInfo.new(99999,nil,nil,99999,false,99999).Time==86400,'local time cap unchanged')
    print('TWEEN_INFO_VALIDATION_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("TWEEN_INFO_VALIDATION_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("TWEEN_INFO_VALIDATION_OK");

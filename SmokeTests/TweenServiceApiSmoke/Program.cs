using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript
{
    Source="""
        local service=game:GetService("TweenService")
        local function near(actual,expected)
            assert(math.abs(actual-expected)<0.00001,tostring(actual).." vs "..tostring(expected))
        end
        near(service:GetValue(-2,Enum.EasingStyle.Linear,Enum.EasingDirection.In),0)
        near(service:GetValue(2,Enum.EasingStyle.Linear,Enum.EasingDirection.In),1)
        near(service:GetValue(.25,Enum.EasingStyle.Quad,Enum.EasingDirection.In),.0625)
        near(service:GetValue(.25,Enum.EasingStyle.Quad,Enum.EasingDirection.Out),.4375)
        near(service:GetValue(.25,Enum.EasingStyle.Quad,Enum.EasingDirection.InOut),.125)
        assert(service:GetValue(.25,Enum.EasingStyle.Back,Enum.EasingDirection.In)<0)
        for _,style in ipairs({"Linear","Sine","Quad","Cubic","Quart","Quint","Exponential","Circular","Back","Bounce","Elastic"}) do
            for _,dir in ipairs({"In","Out","InOut"}) do
                near(service:GetValue(0,Enum.EasingStyle[style],Enum.EasingDirection[dir]),0)
                near(service:GetValue(1,Enum.EasingStyle[style],Enum.EasingDirection[dir]),1)
            end
        end
        assert(not pcall(function() service:GetValue(0,"Spring","In") end))
        assert(not pcall(function() service:GetValue(0,"Linear","Bad") end))
        assert(not pcall(function() service:GetValue(0/0,"Linear","In") end))
        local part=Instance.new("Part",workspace)
        part:SetProperty("Anchored",true)
        part:SetProperty("Position",Vector3.zero)
        local info=TweenInfo.new(.2,Enum.EasingStyle.Linear,Enum.EasingDirection.In,0,false,.2)
        local tween=service:Create(part,info,{Position=Vector3.new(10,0,0)})
        assert(tween:IsA("Tween") and tween:IsA("TweenBase") and tween:IsA("Instance"))
        assert(tween.TweenInfo==info and tween.Instance==part and tween.PlaybackState==Enum.PlaybackState.Begin)
        assert(not pcall(function() tween.TweenInfo=TweenInfo.new() end))
        assert(not pcall(function() tween.Instance=nil end))
        assert(not pcall(function() tween.PlaybackState="Completed" end))
        local completions={}
        local states={}
        local good=tween.Completed:Connect(function(state,extra)
            assert(extra==nil)
            table.insert(completions,state)
        end)
        assert(typeof(good)=="RBXScriptConnection" and good.Connected)
        local bad=tween.Completed:Connect(function() error("STALE_TWEEN_CALLBACK") end)
        local changed=tween:GetPropertyChangedSignal("PlaybackState"):Connect(function(arg)
            assert(arg==nil)
            table.insert(states,tween.PlaybackState)
        end)
        tween:Play()
        assert(tween.PlaybackState=="Delayed")
        tween:Pause()
        assert(tween.PlaybackState=="Delayed")
        task.wait(.1)
        assert(tween.PlaybackState=="Delayed" and part.Position.X==0 and #states==1 and states[1]=="Delayed")
        task.wait(.15)
        assert(tween.PlaybackState=="Playing" and part.Position.X>0 and part.Position.X<10)
        tween:Cancel()
        assert(tween.PlaybackState=="Cancelled" and #completions==0)
        bad:Disconnect()
        assert(not bad.Connected)
        task.wait(.1)
        assert(#completions==1 and completions[1]=="Cancelled")
        tween:Play()
        task.wait(.5)
        assert(tween.PlaybackState=="Completed" and #completions==2 and completions[2]=="Completed")
        assert(states[1]=="Delayed" and states[#states]=="Completed")
        good:Disconnect()
        changed:Disconnect()
        tween:Play()
        task.wait(.5)
        assert(#completions==2 and states[#states]=="Completed")
        print("TWEEN_SERVICE_API_OK")
        """
};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
for(var i=0;i<40;i++) runtime.Update(.05f);
if (!logs.SequenceEqual(["TWEEN_SERVICE_API_OK", $"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("TWEEN_SERVICE_API_OK");

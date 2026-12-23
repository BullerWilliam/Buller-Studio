using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    local a=Axes.new(Enum.Axis.X,Enum.NormalId.Top)
    local b=Axes.new(Enum.NormalId.Bottom,Enum.NormalId.Left,Enum.Axis.X)
    assert(a==b and b==a,"axis equality")
    assert(a~=Axes.new(Enum.Axis.X,Enum.Axis.Z))
    assert(Axes.new()==Axes.new())
    local f=Faces.new(Enum.NormalId.Left,Enum.NormalId.Right)
    local g=Faces.new(Enum.NormalId.Right,Enum.NormalId.Left,Enum.NormalId.Left)
    assert(f==g and g==f)
    assert(f~=Faces.new(Enum.NormalId.Left))
    assert(Faces.new()==Faces.new())
    assert(Axes.new(Enum.Axis.X)~=f)
    assert(f~={Left=true,Right=true,Top=false,Bottom=false,Front=false,Back=false})
    assert(not pcall(function() f.Right=false end))
    local t=TweenInfo.new(.3,Enum.EasingStyle.Linear,Enum.EasingDirection.In,2,true,.1)
    local u=TweenInfo.new(.3,Enum.EasingStyle.Linear,Enum.EasingDirection.In,2,true,.1)
    assert(typeof(t)=="TweenInfo" and t==u and u==t)
    assert(TweenInfo.new()==TweenInfo.new(1,Enum.EasingStyle.Quad,Enum.EasingDirection.Out,0,false,0))
    assert(t~=TweenInfo.new(.4,Enum.EasingStyle.Linear,Enum.EasingDirection.In,2,true,.1))
    assert(t~=TweenInfo.new(.3,Enum.EasingStyle.Quad,Enum.EasingDirection.In,2,true,.1))
    assert(t~=TweenInfo.new(.3,Enum.EasingStyle.Linear,Enum.EasingDirection.Out,2,true,.1))
    assert(t~=TweenInfo.new(.3,Enum.EasingStyle.Linear,Enum.EasingDirection.In,3,true,.1))
    assert(t~=TweenInfo.new(.3,Enum.EasingStyle.Linear,Enum.EasingDirection.In,2,false,.1))
    assert(t~=TweenInfo.new(.3,Enum.EasingStyle.Linear,Enum.EasingDirection.In,2,true,.2))
    assert(t~={Time=t.Time,EasingStyle=t.EasingStyle,EasingDirection=t.EasingDirection,RepeatCount=t.RepeatCount,Reverses=t.Reverses,DelayTime=t.DelayTime})
    assert(not pcall(function() t.Time=99 end))
    print("MASK_TWEEN_INFO_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("MASK_TWEEN_INFO_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("MASK_TWEEN_INFO_OK");

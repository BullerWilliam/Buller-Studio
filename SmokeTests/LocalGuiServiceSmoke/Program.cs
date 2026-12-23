using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    local g=game:GetService("GuiService")
    assert(g==game.GuiService and g==game:FindService("GuiService"))
    assert(typeof(g)=="GuiService" and g:IsA("Instance"))
    local a,b=g:GetGuiInset()
    assert(a==Vector2.new() and b==Vector2.new())
    local area=g:GetInsetArea(Enum.ScreenInsets.CoreUISafeInsets)
    assert(typeof(area)=="Rect" and area.Min==Vector2.new() and area.Max==Vector2.new(1280,800))
    assert(g:GetInsetArea(Enum.ScreenInsets.None)==area)
    assert(g:GetInsetArea(Enum.ScreenInsets.DeviceSafeInsets)==area)
    assert(g.TopbarInset==Rect.new(0,0,1280,0))
    assert(g:GetInsetArea(Enum.ScreenInsets.TopbarSafeInsets)==g.TopbarInset)
    assert(g.ViewportDisplaySize==Enum.DisplaySize.Medium)
    assert(not pcall(function() g.TopbarInset=Rect.new() end))
    assert(not pcall(function() g.ViewportDisplaySize="Small" end))
    assert(not pcall(function() g:GetInsetArea("bad") end))
    assert(not pcall(function() g:GetPropertyChangedSignal("Unknown") end))
    print("LOCAL_GUI_SERVICE_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (!logs.SequenceEqual(["LOCAL_GUI_SERVICE_OK",$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
var observer=new GameScript {Source="""
    local g=game:GetService("GuiService")
    assert(typeof(g.Changed)=="RBXScriptSignal")
    local once
    once=g:GetPropertyChangedSignal("TopbarInset"):Connect(function(...)
        assert(select("#",...)==0)
        assert(g.TopbarInset==Rect.new(0,0,500,0))
        once:Disconnect()
        print("LOCAL_GUI_TOPBAR_CHANGED")
    end)
    g:GetPropertyChangedSignal("ViewportDisplaySize"):Connect(function(...)
        assert(select("#",...)==0)
        print("LOCAL_GUI_DISPLAY_"..g.ViewportDisplaySize)
    end)
    g.Changed:Connect(function(name)
        print("LOCAL_GUI_CHANGED_"..name)
    end)
    local stale=g.Changed:Connect(function() error("disconnected callback ran") end)
    stale:Disconnect()
    print("LOCAL_GUI_SUBSCRIBED")
    """};
scene.Scripts.Add(observer);
logs.Clear();
runtime.Run(observer.Id);
if (!logs.Contains("LOCAL_GUI_SUBSCRIBED")) throw new Exception(string.Join(Environment.NewLine,logs));
logs.Clear();
runtime.SetLocalGuiViewport(500,400);
if(logs.Count!=0) throw new Exception("Signals must be deferred.");
runtime.Update(.05f);
if(!logs.SequenceEqual(["LOCAL_GUI_TOPBAR_CHANGED","LOCAL_GUI_CHANGED_TopbarInset","LOCAL_GUI_DISPLAY_Small","LOCAL_GUI_CHANGED_ViewportDisplaySize"]))
    throw new Exception(string.Join(Environment.NewLine,logs));
logs.Clear();
runtime.SetLocalGuiViewport(500,450);
runtime.SetLocalGuiViewport(double.NaN,200);
runtime.SetLocalGuiViewport(0,0);
runtime.Update(.05f);
if(logs.Count!=0) throw new Exception(string.Join(Environment.NewLine,logs));
var query=new GameScript{Source="""
    local g=game:GetService("GuiService")
    assert(g:GetInsetArea(Enum.ScreenInsets.None)==Rect.new(0,0,500,450))
    assert(g.ViewportDisplaySize==Enum.DisplaySize.Small)
    print("LOCAL_GUI_RESIZE_AREA_OK")
    """};
scene.Scripts.Add(query);
runtime.Run(query.Id);
if(!logs.Contains("LOCAL_GUI_RESIZE_AREA_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
logs.Clear();
runtime.SetLocalGuiViewport(1920,1080);
runtime.Update(.05f);
if(!logs.SequenceEqual(["LOCAL_GUI_CHANGED_TopbarInset","LOCAL_GUI_DISPLAY_Large","LOCAL_GUI_CHANGED_ViewportDisplaySize"]))
    throw new Exception(string.Join(Environment.NewLine,logs));
scene.Scripts.Clear();
query.Source="""
    local g=game:GetService("GuiService")
    assert(g:GetInsetArea(Enum.ScreenInsets.None)==Rect.new(0,0,1920,1080))
    assert(g.ViewportDisplaySize==Enum.DisplaySize.Large)
    print("LOCAL_GUI_RESET_OK")
    """;
scene.Scripts.Add(query);
logs.Clear();
runtime.RunAll();
runtime.SetLocalGuiViewport(1280,800);
runtime.Update(.05f);
if(!logs.SequenceEqual(["LOCAL_GUI_RESET_OK"])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_GUI_SERVICE_OK");
Console.WriteLine("LOCAL_GUI_RESIZE_AREA_OK");
Console.WriteLine("LOCAL_GUI_RESET_OK");

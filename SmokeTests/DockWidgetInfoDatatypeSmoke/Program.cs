using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    assert(type(DockWidgetPluginGuiInfo)=="table","DockWidgetPluginGuiInfo absent")
    local state=Enum.InitialDockState
    assert(typeof(state.Float)=="EnumItem" and state.Float.Name=="Float" and state.Float.Value==4)
    assert(state.Top.Value==0 and state.Bottom.Value==1 and state.Left.Value==2 and state.Right.Value==3)
    local empty=DockWidgetPluginGuiInfo.new()
    assert(typeof(empty)=="DockWidgetPluginGuiInfo" and empty.InitialEnabled==false and empty.InitialEnabledShouldOverrideRestore==false)
    assert(empty.FloatingXSize==0 and empty.FloatingYSize==0 and empty.MinWidth==0 and empty.MinHeight==0)
    local gui=DockWidgetPluginGuiInfo.new(state.Float,true,false,200,300,150,175)
    assert(gui.InitialEnabled==true and gui.InitialEnabledShouldOverrideRestore==false)
    assert(gui.FloatingXSize==200 and gui.FloatingYSize==300 and gui.MinWidth==150 and gui.MinHeight==175)
    assert(gui==DockWidgetPluginGuiInfo.new(state.Float,true,false,200,300,150,175))
    assert(gui~=DockWidgetPluginGuiInfo.new(state.Left,true,false,200,300,150,175))
    assert(gui~=DockWidgetPluginGuiInfo.new(state.Float,true,false,200,300,150,176))
    assert(DockWidgetPluginGuiInfo.new(state.Right,false,true).InitialEnabledShouldOverrideRestore)
    assert(not pcall(function() gui.MinWidth=3 end) and gui.MinWidth==150)
    assert(not pcall(function() state.Float.Value=1 end) and state.Float.Value==4)
    assert(not pcall(DockWidgetPluginGuiInfo.new,"Float"))
    assert(not pcall(DockWidgetPluginGuiInfo.new,{Name="Float",Value=4}))
    assert(not pcall(DockWidgetPluginGuiInfo.new,state.Float,1))
    assert(not pcall(DockWidgetPluginGuiInfo.new,state.Float,true,false,-1))
    assert(not pcall(DockWidgetPluginGuiInfo.new,state.Float,true,false,1.5))
    assert(not pcall(DockWidgetPluginGuiInfo.new,state.Float,true,false,math.huge))
    assert(not pcall(DockWidgetPluginGuiInfo.new,state.Float,true,false,1,2,3,4,5))
    print("DOCK_WIDGET_INFO_DATATYPE_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (!logs.Contains("DOCK_WIDGET_INFO_DATATYPE_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("DOCK_WIDGET_INFO_DATATYPE_OK");

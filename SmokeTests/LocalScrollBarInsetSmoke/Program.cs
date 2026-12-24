using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();var scroller=new SceneNode {Type="ScrollingFrame",Name="Scroller"};scroller.Children.Add(new SceneNode {Type="Folder",Name="VerticalScrollBarInset"});scene.Gui.Children[0].Children.Add(scroller);
var script=new GameScript {Source="""
local s=game.StarterGui.ScreenGui.Scroller
assert(s.VerticalScrollBarInset=="None" and s.HorizontalScrollBarInset=="None","missing ScrollBarInset defaults")
assert(s:FindFirstChild("VerticalScrollBarInset")~=nil)
local v,h=0,0
s:GetPropertyChangedSignal("VerticalScrollBarInset"):Connect(function(...) assert(select("#",...)==0); v=v+1 end)
s:GetPropertyChangedSignal("HorizontalScrollBarInset"):Connect(function(...) assert(select("#",...)==0); h=h+1 end)
s.VerticalScrollBarInset=Enum.ScrollBarInset.Always;s.VerticalScrollBarInset=Enum.ScrollBarInset.Always
s:SetProperty("HorizontalScrollBarInset",Enum.ScrollBarInset.ScrollBar)
assert(s:GetProperty("VerticalScrollBarInset")=="Always" and s.HorizontalScrollBarInset=="ScrollBar")
assert(not pcall(function() s.HorizontalScrollBarInset="bad" end))
local clone=s:Clone();assert(clone.VerticalScrollBarInset=="Always" and clone.HorizontalScrollBarInset=="ScrollBar")
s:SetProperty("VerticalScrollBarInset",Enum.ScrollBarInset.None)
task.wait(.05);assert(v==2 and h==1)
print("LOCAL_SCROLLBAR_INSET_OK")
"""};scene.Scripts.Add(script);var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);runtime.Run(script.Id);for(int i=0;i<15;i++)runtime.Update(.025f);if(!logs.Contains("LOCAL_SCROLLBAR_INSET_OK"))throw new Exception(string.Join(Environment.NewLine,logs));Console.WriteLine("LOCAL_SCROLLBAR_INSET_OK");
var helper=typeof(LuaXRuntime).Assembly.GetType("BullerStudio.Services.LocalScrollInset")!;var resolve=helper.GetMethod("Resolve")!;
void Check(string vertical,string horizontal,bool v,bool h,double requestedW,double requestedH,double windowW,double windowH,double canvasW,double canvasH)
{
 var result=resolve.Invoke(null,[120d,100d,requestedW,requestedH,12d,vertical,horizontal,v,h])!;var t=result.GetType();
 double Get(string name)=>(double)t.GetProperty(name)!.GetValue(result)!;
 if(Math.Abs(Get("WindowWidth")-windowW)>.001||Math.Abs(Get("WindowHeight")-windowH)>.001||Math.Abs(Get("CanvasWidth")-canvasW)>.001||Math.Abs(Get("CanvasHeight")-canvasH)>.001)throw new Exception("Scroll inset geometry mismatch.");
}
Check("None","None",true,true,300,250,120,100,300,250);
Check("ScrollBar","ScrollBar",true,true,300,250,108,88,288,238);
Check("ScrollBar","ScrollBar",false,false,120,100,120,100,120,100);
Check("Always","Always",false,false,120,100,108,88,108,88);
Check("None","Always",true,false,300,250,120,88,300,238);
Check("ScrollBar","None",true,false,60,50,108,100,108,100);
Console.WriteLine("LOCAL_SCROLLBAR_INSET_MATH_OK");

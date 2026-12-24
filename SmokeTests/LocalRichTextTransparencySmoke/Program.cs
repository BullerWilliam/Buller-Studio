using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();var label=new SceneNode {Type="TextLabel",Name="Label",GuiRichText=true};scene.Gui.Children[0].Children.Add(label);
var script=new GameScript {Source="""
local l=game.StarterGui.ScreenGui.Label
l:SetProperty("Text","<font transparency='0.5'>Half</font><font transparency='1'>Hidden</font>")
assert(l.ContentText=="HalfHidden","missing rich font transparency")
l:SetProperty("Text","<font color='#FF0000' transparency='.25'><b>A</b><font transparency='0'>B</font>C</font>D")
assert(l.ContentText=="ABCD")
for _,text in ipairs({"<font transparency='NaN'>X</font>","<font transparency='Infinity'>X</font>","<font transparency='-0.1'>X</font>","<font transparency='1.1'>X</font>","<font transparency='no'>X</font>"}) do
 l:SetProperty("Text",text)
 assert(l.ContentText==text)
end
print("LOCAL_RICH_TEXT_TRANSPARENCY_OK")
"""};scene.Scripts.Add(script);var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);runtime.Run(script.Id);for(int i=0;i<15;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_RICH_TEXT_TRANSPARENCY_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
var type=typeof(LuaXRuntime).Assembly.GetType("BullerStudio.Services.LocalRichText")!;
var parse=type.GetMethod("Parse",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static)!;
var doc=parse.Invoke(null,["<font transparency='.5' color='#22AA33'>A<b>B</b><font transparency='0'>C</font>D</font>E<font transparency='1'>F</font>"])!;
var segments=((System.Collections.IEnumerable)doc.GetType().GetProperty("Segments")!.GetValue(doc)!).Cast<object>().ToArray();
if(segments.Length!=6)throw new Exception("Rich transparency segments mismatch.");
void Check(int i,double? transparency,string? color,bool bold)
{
    var style=segments[i].GetType().GetProperty("Style")!.GetValue(segments[i])!;var t=style.GetType();
    if(!Equals(t.GetProperty("Transparency")?.GetValue(style),transparency)||!Equals(t.GetProperty("Color")!.GetValue(style),color)||!Equals(t.GetProperty("Bold")!.GetValue(style),bold))throw new Exception("Rich transparency nesting mismatch: "+i);
}
Check(0,.5,"#22AA33",false);Check(1,.5,"#22AA33",true);Check(2,0,"#22AA33",false);Check(3,.5,"#22AA33",false);Check(4,null,null,false);Check(5,1,null,false);
Console.WriteLine("LOCAL_RICH_TEXT_TRANSPARENCY_OK");

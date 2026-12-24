using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();var label=new SceneNode {Type="TextLabel",Name="Label",GuiRichText=true};scene.Gui.Children[0].Children.Add(label);
var script=new GameScript {Source="""
local l=game.StarterGui.ScreenGui.Label
l:SetProperty("Text","<font size='40'>Large</font><font weight='Heavy'>Heavy</font>")
assert(l.ContentText=="LargeHeavy","missing rich font size or weight")
l:SetProperty("Text","<font size='30' weight='500' color='#FF0000'><b>A</b>B</font>C")
assert(l.ContentText=="ABC")
for _,text in ipairs({"<font size='NaN'>X</font>","<font size='0'>X</font>","<font weight='450'>X</font>","<font weight='bad'>X</font>","<font mystery='1'>X</font>"}) do
 l:SetProperty("Text",text)
 assert(l.ContentText==text)
end
print("LOCAL_RICH_TEXT_FONT_OK")
"""};scene.Scripts.Add(script);var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);runtime.Run(script.Id);for(int i=0;i<15;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_RICH_TEXT_FONT_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_RICH_TEXT_FONT_OK");
var type=typeof(LuaXRuntime).Assembly.GetType("BullerStudio.Services.LocalRichText")!;
var parse=type.GetMethod("Parse",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static)!;
var doc=parse.Invoke(null,["<font size='40' weight='500' color='#22AA33'>A<b>B</b><font weight='light' size='20'>C</font>D</font>E"])!;
var segments=((System.Collections.IEnumerable)doc.GetType().GetProperty("Segments")!.GetValue(doc)!).Cast<object>().ToArray();
if(segments.Length!=5)throw new Exception("Rich font nesting mismatch.");
void Check(int i,double? size,int? weight,bool bold,string? color)
{
    var style=segments[i].GetType().GetProperty("Style")!.GetValue(segments[i])!;var t=style.GetType();
    if(!Equals(t.GetProperty("Size")!.GetValue(style),size)||!Equals(t.GetProperty("Weight")!.GetValue(style),weight)||!Equals(t.GetProperty("Bold")!.GetValue(style),bold)||!Equals(t.GetProperty("Color")!.GetValue(style),color))throw new Exception("Rich font style inheritance mismatch.");
}
Check(0,40,500,false,"#22AA33");Check(1,40,null,true,"#22AA33");Check(2,20,300,false,"#22AA33");Check(3,40,500,false,"#22AA33");Check(4,null,null,false,null);
Console.WriteLine("LOCAL_RICH_TEXT_FONT_STYLES_OK");

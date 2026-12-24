using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();var label=new SceneNode {Type="TextLabel",Name="Label",GuiRichText=true};scene.Gui.Children[0].Children.Add(label);
var script=new GameScript {Source="""
local l=game.StarterGui.ScreenGui.Label
l:SetProperty("Text","<font face='Code'>Mono</font><font family='rbxasset://fonts/families/Garamond.json'>Serif</font>")
assert(l.ContentText=="MonoSerif","missing rich font face and family")
l:SetProperty("Text","<font weight='500' face='ArialBold'><i>A</i>B</font>")
assert(l.ContentText=="AB")
for _,text in ipairs({"<font face='unknown'>X</font>","<font family='https://invalid.example/font.json'>X</font>","<font family='file:///tmp/font.json'>X</font>","<font face='Code' family='rbxasset://fonts/families/Garamond.json'>X</font>"}) do
 l:SetProperty("Text",text)
 assert(l.ContentText==text)
end
print("LOCAL_RICH_TEXT_FAMILY_OK")
"""};scene.Scripts.Add(script);var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);runtime.Run(script.Id);for(int i=0;i<15;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_RICH_TEXT_FAMILY_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
var type=typeof(LuaXRuntime).Assembly.GetType("BullerStudio.Services.LocalRichText")!;
var parse=type.GetMethod("Parse",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static)!;
var doc=parse.Invoke(null,["<font face='Code'>A<font face='ArialBold' weight='500'>B</font><font family='rbxasset://fonts/families/Garamond.json'><i>C</i></font>D</font>E<font face='SourceSansItalic'>F</font>"])!;
var segments=((System.Collections.IEnumerable)doc.GetType().GetProperty("Segments")!.GetValue(doc)!).Cast<object>().ToArray();
if(segments.Length!=6)throw new Exception("Rich family segments mismatch.");
void Check(int i,string? family,int? faceWeight,int? weight,bool italic,bool faceItalic)
{
    var style=segments[i].GetType().GetProperty("Style")!.GetValue(segments[i])!;var t=style.GetType();
    if(!Equals(t.GetProperty("NativeFamily")?.GetValue(style),family)||!Equals(t.GetProperty("FaceWeight")?.GetValue(style),faceWeight)||!Equals(t.GetProperty("Weight")!.GetValue(style),weight)||!Equals(t.GetProperty("Italic")!.GetValue(style),italic)||!Equals(t.GetProperty("FaceItalic")?.GetValue(style),faceItalic))throw new Exception("Rich family inheritance mismatch: "+i);
}
Check(0,"Consolas",400,null,false,false);Check(1,"Arial",700,500,false,false);Check(2,"Times New Roman",null,null,true,false);Check(3,"Consolas",400,null,false,false);Check(4,null,null,null,false,false);Check(5,"Segoe UI",400,null,false,true);
Console.WriteLine("LOCAL_RICH_TEXT_FAMILY_OK");

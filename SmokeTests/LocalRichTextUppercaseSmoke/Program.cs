using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();var label=new SceneNode {Type="TextLabel",Name="Label",GuiRichText=true};var button=new SceneNode {Type="TextButton",Name="Button",GuiRichText=true};var box=new SceneNode {Type="TextBox",Name="Box",GuiRichText=true};scene.Gui.Children[0].Children.AddRange([label,button,box]);
var script=new GameScript {Source="""
local s=game.StarterGui.ScreenGui;local l,b,t=s.Label,s.Button,s.Box
l.Text="before <uppercase>hello <b>wørld</b> &lt;x&gt;</uppercase> after"
assert(l.ContentText=="before HELLO WØRLD <X> after","missing rich uppercase")
b.Text="<uc>æøå Café</uc><br/>tail"
assert(b.ContentText=="ÆØÅ CAFÉ\ntail")
t.Text="<uppercase>raw <i>input</i></uppercase>"
assert(t.ContentText=="RAW INPUT" and t.Text=="<uppercase>raw <i>input</i></uppercase>")
local changes=0
l:GetPropertyChangedSignal("ContentText"):Connect(function(...) assert(select("#",...)==0); changes=changes+1 end)
l.Text="<uppercase>hello</uppercase>";l.Text="<uc>HELLO</uc>"
task.wait(.1);assert(l.ContentText=="HELLO" and changes==1)
for _,text in ipairs({"<uc attr='x'>abc</uc>","<uppercase>broken","<uppercase><unknown>bad</unknown></uppercase>"}) do
 l.Text=text; assert(l.ContentText==text)
end
l.RichText=false;l.Text="<uc>hello</uc>";assert(l.ContentText==l.Text)
print("LOCAL_RICH_TEXT_UPPERCASE_OK")
"""};scene.Scripts.Add(script);var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);runtime.Run(script.Id);for(int i=0;i<30;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_RICH_TEXT_UPPERCASE_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
var type=typeof(LuaXRuntime).Assembly.GetType("BullerStudio.Services.LocalRichText")!;
var parse=type.GetMethod("Parse",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static)!;
var doc=parse.Invoke(null,["<uppercase><font face='Code'>a</font><i>ø</i><uc>z</uc></uppercase> e"])!;
var segments=((System.Collections.IEnumerable)doc.GetType().GetProperty("Segments")!.GetValue(doc)!).Cast<object>().ToArray();
if(segments.Length!=4||!segments.Select(segment=>(string)segment.GetType().GetProperty("Text")!.GetValue(segment)!).SequenceEqual(new[]{"A","Ø","Z"," e"}))throw new Exception("Uppercase nested transformed spans mismatch.");
Console.WriteLine("LOCAL_RICH_TEXT_UPPERCASE_OK");

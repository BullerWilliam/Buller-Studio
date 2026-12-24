using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var player=new SceneNode {Type="Player",Name="LocalPlayer"};
var pg=new SceneNode {Type="PlayerGui",Name="PlayerGui"};
var screen=new SceneNode {Type="ScreenGui",Name="Screen"};
var box=new SceneNode {Type="TextBox",Name="Box",Text="A👋éZ"};
screen.Children.Add(box);
pg.Children.Add(screen);
player.Children.Add(pg);
scene.Players.Children.Add(player);
var script=new GameScript {Source="""
local t=game.Players.LocalPlayer.PlayerGui.Screen.Box
t:GetPropertyChangedSignal("CursorPosition"):Connect(function(...) assert(select("#",...)==0); print("C"..tostring(t.CursorPosition)) end)
t:GetPropertyChangedSignal("SelectionStart"):Connect(function(...) assert(select("#",...)==0); print("S"..tostring(t.SelectionStart)) end)
t.Changed:Connect(function(property) if property=="CursorPosition" or property=="SelectionStart" then print("P"..property) end end)
print("SELECTION_READY")
"""};
scene.Scripts.Add(script);
var setter=new GameScript {Source="game.Players.LocalPlayer.PlayerGui.Screen.Box.CursorPosition=8"};
scene.Scripts.Add(setter);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene,output:logs.Add);
var focused=false;
var start=0;
var length=0;
runtime.SetLocalTextBoxSelectionHost(id=>id==box.Id?(box.Text,start,length,focused):throw new Exception("Unexpected host owner"),(id,s,l)=>
{
    if(id!=box.Id||!focused)throw new Exception("Unexpected host write.");
    start=s;
    length=l;
});
runtime.Run(script.Id);
if(!logs.Contains("SELECTION_READY"))throw new Exception(string.Join(Environment.NewLine,logs));
void Tick(){for(int i=0;i<3;i++)runtime.Update(.025f);}
void Check(params string[] expected)
{
    var relevant=logs.Where(value=>System.Text.RegularExpressions.Regex.IsMatch(value,"^[CS]-?[0-9]+$")||value is "PCursorPosition" or "PSelectionStart").ToArray();
    if(!relevant.SequenceEqual(expected))throw new Exception("Selection signals mismatch: "+string.Join(",",logs));
}
Tick();
Check();
focused=true;
runtime.InvokeGuiTextFocus(box.Id,"Focused");
Tick();
Check("C1","PCursorPosition");
start=1;length=2;
Tick();
Check("C1","PCursorPosition","C6","PCursorPosition","S2","PSelectionStart");
start=3;length=0;
Tick();
Check("C1","PCursorPosition","C6","PCursorPosition","S2","PSelectionStart","S-1","PSelectionStart");
runtime.Run(setter.Id);
Tick();
Check("C1","PCursorPosition","C6","PCursorPosition","S2","PSelectionStart","S-1","PSelectionStart","C8","PCursorPosition");
focused=false;
runtime.InvokeGuiTextFocus(box.Id,"FocusLost");
Tick();
Check("C1","PCursorPosition","C6","PCursorPosition","S2","PSelectionStart","S-1","PSelectionStart","C8","PCursorPosition","C-1","PCursorPosition");
Console.WriteLine("LOCAL_TEXTBOX_SELECTION_SIGNALS_OK");

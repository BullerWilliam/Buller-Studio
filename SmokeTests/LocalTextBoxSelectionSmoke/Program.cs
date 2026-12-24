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
assert(t.CursorPosition==1 and t.SelectionStart==-1,"missing textbox selection API")
assert(t:GetProperty("CursorPosition")==1)
t.CursorPosition=6
assert(t.CursorPosition==6 and t.SelectionStart==-1)
t.SelectionStart=2
assert(t.CursorPosition==6 and t.SelectionStart==2)
t.SelectionStart=-1
assert(t.CursorPosition==6 and t.SelectionStart==-1)
t:SetProperty("CursorPosition",2)
t:SetProperty("SelectionStart",8)
assert(t.CursorPosition==8 and t.SelectionStart==2)
assert(not pcall(function() t.CursorPosition=3 end),"inside emoji")
assert(not pcall(function() t.SelectionStart=7 end),"inside multibyte character")
assert(not pcall(function() t.CursorPosition=1.5 end))
assert(not pcall(function() t.SelectionStart=100 end))
print("LOCAL_TEXTBOX_SELECTION_OK")
task.wait(.1)
assert(t.CursorPosition==-1 and t.SelectionStart==-1)
t.CursorPosition=1
assert(t.CursorPosition==-1)
print("LOCAL_TEXTBOX_SELECTION_UNFOCUSED_OK")
"""};
scene.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene,output:logs.Add);
var focused=true;
var start=0;
var length=0;
var commands=new List<(int Start,int Length)>();
Func<string,(string,int,int,bool)> reader=id=>id==box.Id?(box.Text,start,length,focused):throw new Exception("Unexpected text box");
Action<string,int,int> writer=(id,s,l)=>
{
    if(id!=box.Id || !focused)throw new Exception("Unexpected selection target");
    start=s;
    length=l;
    commands.Add((s,l));
};
typeof(LuaXRuntime).GetMethod("SetLocalTextBoxSelectionHost")?.Invoke(runtime,[reader,writer]);
runtime.Run(script.Id);
if(!logs.Contains("LOCAL_TEXTBOX_SELECTION_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
if(!commands.SequenceEqual(new[]{(3,0),(1,2),(3,0),(1,0),(1,3)}))
    throw new Exception("Unexpected UTF-16 host selections: "+string.Join(",",commands));
focused=false;
for(int i=0;i<10;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_TEXTBOX_SELECTION_UNFOCUSED_OK") || commands.Count!=5)throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_TEXTBOX_SELECTION_OK");
Console.WriteLine("LOCAL_TEXTBOX_SELECTION_UNFOCUSED_OK");

using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();var box=new SceneNode {Type="TextBox",Name="Box",Text="A👩‍👩‍👧‍👦é",PlaceholderText="🇩🇰Z",ClearTextOnFocus=false};
box.Children.Add(new SceneNode {Type="Folder",Name="MaxVisibleGraphemes"});scene.Gui.Children[0].Children.Add(box);
var script=new GameScript {Source="""
local b=game.StarterGui.ScreenGui.Box
assert(b.MaxVisibleGraphemes==-1,"missing TextBox MaxVisibleGraphemes")
assert(b:FindFirstChild("MaxVisibleGraphemes")~=nil)
local changes=0
b:GetPropertyChangedSignal("MaxVisibleGraphemes"):Connect(function(...) assert(select("#",...)==0); changes=changes+1 end)
local original=b.Text;local placeholder=b.PlaceholderText
b.MaxVisibleGraphemes=2;b.MaxVisibleGraphemes=2
assert(b:GetProperty("MaxVisibleGraphemes")==2 and b.Text==original and b.ContentText==original and b.PlaceholderText==placeholder)
assert(not pcall(function() b.MaxVisibleGraphemes=-2 end) and not pcall(function() b.MaxVisibleGraphemes=1.5 end))
local clone=b:Clone();assert(clone.MaxVisibleGraphemes==2 and clone.Text==original)
b.RichText=true;b:SetProperty("Text","<b>A👩‍👩‍👧‍👦</b>é")
assert(b.ContentText==original)
b:SetProperty("MaxVisibleGraphemes",0);assert(b.MaxVisibleGraphemes==0 and b.ContentText==original)
b:SetProperty("MaxVisibleGraphemes",-1);assert(b.MaxVisibleGraphemes==-1)
task.wait(.05);assert(changes==3)
print("LOCAL_TEXTBOX_GRAPHEME_OK")
"""};scene.Scripts.Add(script);var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);runtime.Run(script.Id);for(int i=0;i<15;i++)runtime.Update(.025f);if(!logs.Contains("LOCAL_TEXTBOX_GRAPHEME_OK"))throw new Exception(string.Join(Environment.NewLine,logs));Console.WriteLine("LOCAL_TEXTBOX_GRAPHEME_OK");
var full=box.Text;var plain="A👩‍👩‍👧‍👦é";var placeholder="🇩🇰Z";
if(LocalVisibleGraphemes.VisibleLength(plain,2)!="A👩‍👩‍👧‍👦".Length||LocalVisibleGraphemes.VisibleLength(placeholder,1)!="🇩🇰".Length||LocalVisibleGraphemes.VisibleLength(plain,0)!=0||LocalVisibleGraphemes.VisibleLength(plain,-1)!=plain.Length)throw new Exception("TextBox grapheme boundary mismatch.");
Console.WriteLine("LOCAL_TEXTBOX_GRAPHEME_MATH_OK");

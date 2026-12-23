using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;

var project = new GameProject();
var lua = new GameScript { Source = """
    local black,white=Color3.new(),Color3.new(1,1,1)
    local function near(actual, expected) assert(math.abs(actual-expected)<0.00001) end
    near(black:GetLuminance(),0)
    near(white:GetLuminance(),1)
    near(Color3.new(1,0,0):GetLuminance(),0.2126)
    near(Color3.new(0,1,0):GetLuminance(),0.7152)
    near(Color3.new(0,0,1):GetLuminance(),0.0722)
    near(Color3.new(.5,.5,.5):GetLuminance(),0.21404114)
    near(black:GetContrastRatio(white),21)
    near(white:GetContrastRatio(black),21)
    near(white:GetContrastRatio(white),1)
    assert(black:GetContrastingColor()==white)
    assert(white:GetContrastingColor()==black)
    local gray=Color3.new(.5,.5,.5)
    assert(gray:GetContrastingColor()==black)
    assert(gray:GetContrastingColor(gray,white,black)==black)
    local red=Color3.new(1,0,0)
    assert(white:GetContrastingColor(red,black)==black)
    assert(white:GetContrastingColor(red,red)==red)
    assert(white:GetContrastRatio({R=0,G=0,B=0})==nil)
    assert(white:GetContrastingColor(black,{})==nil)
    assert(Color3.fromHex("#Fa0") == Color3.fromRGB(255,170,0))
    assert(Color3.fromHex("bE3")==Color3.fromRGB(187,238,51))
    local color=Color3.fromRGB(18,52,86)
    assert(color.r==color.R and color.g==color.G and color.b==color.B)
    assert(black:lerp(white,.5)==gray)
    local h,s,v=Color3.toHSV(color)
    local eh,es,ev=color:ToHSV()
    near(h,eh);near(s,es);near(v,ev)
    assert(not pcall(function() color.r=1 end))
    local node=Instance.new("Color3Value",workspace)
    node.Name="Contrast"
    node.Value=Color3.fromHex("Fa0")
    assert(node:Clone().Value==node.Value)
    print("COLOR3_CONTRAST_OK")
    """};
project.Scripts.Add(lua);
var logs=new List<string>();
new LuaXRuntime(project,output:logs.Add).Run(lua.Id);
if (!logs.Contains("COLOR3_CONTRAST_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
var saved=JsonSerializer.Serialize(project,GameProjectStore.JsonOptions);
var reopened=JsonSerializer.Deserialize<GameProject>(saved,GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(reopened);
var check=new GameScript { Source="""
    local c=workspace.Contrast.Value
    assert(c==Color3.fromRGB(255,170,0))
    assert(c:GetContrastRatio(Color3.new())>10)
    print("COLOR3_CONTRAST_RELOAD_OK")
    """};
reopened.Scripts.Add(check);logs.Clear();
new LuaXRuntime(reopened,output:logs.Add).Run(check.Id);
if (!logs.Contains("COLOR3_CONTRAST_RELOAD_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("COLOR3_CONTRAST_OK");
Console.WriteLine("COLOR3_CONTRAST_RELOAD_OK");

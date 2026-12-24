using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    local service=game:GetService("TextService")
    assert(service==game.TextService and service==game:FindService("TextService"))
    assert(typeof(service)=="TextService" and service:IsA("Instance"))
    local result=service:GetTextSize("hello",20,Enum.Font.SourceSansBold,Vector2.new(120,50))
    assert(typeof(result)=="Vector2" and result==Vector2.new(42,19))
    local params=Instance.new("GetTextBoundsParams")
    params.Text="abc"
    params.Size=12.5
    params.Width=0
    params.Font=Font.fromEnum(Enum.Font.Code)
    assert(params.Font.Family=="rbxasset://fonts/families/Inconsolata.json")
    assert(service:GetTextBoundsAsync(params)==Vector2.new(42,19))
    params.Font=Font.fromName("Roboto",Enum.FontWeight.Light,Enum.FontStyle.Italic)
    params.Width=30
    assert(service:GetTextBoundsAsync(params)==Vector2.new(42,19))
    params.Text="<b>abc</b><br/>&lt;x&gt;"
    params.RichText=true
    assert(service:GetTextBoundsAsync(params)==Vector2.new(42,19),"RichText bounds must be supported")
    params.RichText=false
    params.Font=Font.fromId(1234)
    assert(not pcall(function() service:GetTextBoundsAsync(params) end))
    params:Destroy()
    assert(not pcall(function() service:GetTextBoundsAsync(params) end))
    assert(not pcall(function() service:GetTextSize("hello",20.1,Enum.Font.SourceSans,Vector2.new(10,10)) end))
    assert(not pcall(function() service:GetTextSize("hello",20,"not a font",Vector2.new(10,10)) end))
    assert(not pcall(function() service:GetTextSize("hello",20,Enum.Font.SourceSans,Vector2.new(-1,10)) end))
    assert(not pcall(function() service:GetTextSize("hello",20,Enum.Font.SourceSans,{X=1,Y=1}) end))
    print("LOCAL_TEXT_SERVICE_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var requests=new List<LocalTextMeasureRequest>();
var runtime=new LuaXRuntime(scene, output: logs.Add, textMeasurement: request =>
{
    requests.Add(request);
    return (41.3,18.3);
});
runtime.Run(lua.Id);
if (!logs.SequenceEqual(["LOCAL_TEXT_SERVICE_OK",$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
var expected=new LocalTextMeasureRequest[]
{
    new("hello",20,"Segoe UI",700,false,120,50),
    new("abc",12.5,"Consolas",400,false,0,0),
    new("abc",12.5,"Arial",300,true,30,0),
    new("<b>abc</b><br/>&lt;x&gt;",12.5,"Arial",300,true,30,0,true)
};
if(!requests.SequenceEqual(expected)) throw new Exception(string.Join(Environment.NewLine, requests));
lua.Source="""
    local service=game:GetService("TextService")
    assert(not pcall(function() service:GetTextSize("test",20,Enum.Font.SourceSans,Vector2.new(10,10)) end))
    print("LOCAL_TEXT_HOST_UNAVAILABLE_OK")
    """;
logs.Clear();
new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if (!logs.SequenceEqual(["LOCAL_TEXT_HOST_UNAVAILABLE_OK",$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_TEXT_SERVICE_OK");
Console.WriteLine("LOCAL_TEXT_HOST_UNAVAILABLE_OK");

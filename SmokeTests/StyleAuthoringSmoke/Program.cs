using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local sheet=Instance.new("StyleSheet",game:GetService("ReplicatedStorage"))
    assert(sheet and sheet.Parent==game:GetService("ReplicatedStorage"),"create StyleSheet")
    sheet.Name="Theme"
    local a=Instance.new("StyleRule"); a.Name="Base"
    local b=Instance.new("StyleRule"); b.Name="Named"
    assert(a:IsA("StyleBase") and sheet:IsA("StyleBase"),"StyleBase inheritance")
    a.Selector="Frame"; b.Selector="#Inventory"
    a:SetProperty("BackgroundColor3",Color3.new(.123,.456,.789))
    a:SetProperty("AnchorPoint",Vector2.new(.5,0))
    a:SetProperty("NotARealProperty",123)
    assert(a:GetProperty("NotARealProperty")==nil,"invalid property ignored")
    local props=a:GetProperties()
    assert(math.abs(props.BackgroundColor3.R-.123)<.00001 and props.AnchorPoint==Vector2.new(.5,0),"typed declarations")
    props.AnchorPoint=Vector2.zero
    assert(a:GetProperty("AnchorPoint")==Vector2.new(.5,0),"snapshot table")
    a:SetProperties({Size=UDim2.fromOffset(100,50),Visible=true,BackgroundColor3="$Accent"})
    assert(a:GetProperty("Size")==UDim2.fromOffset(100,50) and a:GetProperty("BackgroundColor3")=="$Accent","dict declaration")
    a:SetProperty("Visible",nil)
    assert(a:GetProperty("Visible")==nil,"clear declaration")
    local changes=0
    sheet.StyleRulesChanged:Connect(function() changes=changes+1 end)
    sheet:InsertStyleRule(a,5)
    sheet:InsertStyleRule(b)
    local list=sheet:GetStyleRules()
    assert(#list==2 and list[1]==a and list[2]==b and b.Priority>5 and changes==2,"ordered rules")
    local bad=Instance.new("Folder")
    assert(not pcall(function() sheet:SetStyleRules({a,bad}) end) and #sheet:GetStyleRules()==2,"atomic reject")
    sheet:SetStyleRules({b,a})
    assert(#sheet:GetStyleRules()==2 and sheet:GetStyleRules()[1]==b and a.Priority>b.Priority,"replacement rule order")
    local clone=sheet:Clone(); clone.Name="Clone"; clone.Parent=sheet.Parent
    clone.Base:SetProperty("Size",UDim2.fromOffset(3,4))
    assert(a:GetProperty("Size")==UDim2.fromOffset(100,50),"clone independence")
    print("STYLE_AUTHORING_OK")
    """, "STYLE_AUTHORING_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored, """
    local sheet=game:GetService("ReplicatedStorage").Theme
    assert(sheet.Base.Selector=="Frame" and sheet.Named.Selector=="#Inventory","restored rules")
    assert(sheet.Base:GetProperty("BackgroundColor3")=="$Accent" and sheet.Base:GetProperty("Size")==UDim2.fromOffset(100,50),"restored declarations")
    assert(sheet:GetStyleRules()[1]==sheet.Named and sheet.Base.Priority>sheet.Named.Priority,"restored order")
    assert(sheet.Parent.Clone.Base:GetProperty("Size")==UDim2.fromOffset(3,4),"restored clone")
    print("STYLE_AUTHORING_RELOAD_OK")
    """, "STYLE_AUTHORING_RELOAD_OK");

static void Run(GameProject scene, string source, string sentinel)
{
    scene.Scripts.Clear();
    var script = new GameScript { Source = source };
    scene.Scripts.Add(script);
    var logs = new List<string>();
    new LuaXRuntime(scene, output: logs.Add).Run(script.Id);
    if (!logs.SequenceEqual([sentinel, $"{script.Name} finished."]))
        throw new Exception(string.Join(Environment.NewLine, logs));
    Console.WriteLine(sentinel);
}

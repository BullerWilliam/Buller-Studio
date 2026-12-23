using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local text=Instance.new("TextChatMessageProperties", game.ReplicatedStorage)
    local bubble=Instance.new("BubbleChatMessageProperties", game.ReplicatedStorage)
    assert(text and bubble and text.Parent==game.ReplicatedStorage and bubble.Parent==game.ReplicatedStorage, "create and parent chat properties")
    assert(bubble:IsA("BubbleChatMessageProperties") and bubble:IsA("TextChatMessageProperties") and text:IsA("TextChatMessageProperties"))
    assert(text.Text=="" and text.PrefixText=="" and text.Translation=="")
    local changed, property=0,0
    text.Changed:Connect(function(name) if name=="Text" then changed=changed+1 end end)
    text:GetPropertyChangedSignal("Text"):Connect(function() property=property+1 end)
    text.Text="Hello"
    text.Text="Hello"
    text.PrefixText="[VIP]"
    text.Translation="Hej"
    assert(changed==1 and property==1 and text:GetProperty("Text")=="Hello")
    assert(not pcall(function() text.Text=false end))
    bubble.Text="Bubble"
    bubble.PrefixText="NPC"
    bubble.Translation="Boble"
    bubble.BackgroundColor3=Color3.fromRGB(20,40,60)
    bubble.TextColor3=Color3.fromRGB(240,220,200)
    bubble.BackgroundTransparency=0.25
    bubble.TailVisible=false
    bubble.TextSize=22
    local regular=Font.new("rbxasset://fonts/families/Roboto.json")
    assert(regular.Weight==Enum.FontWeight.Regular and regular.Style==Enum.FontStyle.Normal and not regular.Bold)
    assert(not pcall(function() Font.new("font", "Invalid") end))
    assert(not pcall(function() Font.fromName("wrong/name") end))
    assert(not pcall(function() Font.fromId(1.5) end))
    local font=Font.fromName("Roboto", Enum.FontWeight.Bold, Enum.FontStyle.Italic)
    assert(typeof(font)=="Font" and font.Bold and font.Style==Enum.FontStyle.Italic)
    bubble.FontFace=font
    font.Bold=false
    assert(bubble.FontFace.Bold and bubble.FontFace.Weight==Enum.FontWeight.Bold)
    assert(bubble.FontFace.Family=="rbxasset://fonts/families/Roboto.json")
    assert(not pcall(function() bubble.TextColor3={R=1,G=0,B=0} end))
    assert(not pcall(function() bubble.FontFace="Roboto" end))
    assert(not pcall(function() bubble.TextSize=4.5 end))
    assert(math.abs(bubble.BackgroundColor3.R-20/255)<0.0001 and bubble.TextSize==22 and bubble.TailVisible==false)
    local clone=bubble:Clone()
    clone.Name="BubbleClone"; clone.Parent=game.ReplicatedStorage
    clone.FontFace=Font.fromId(1234)
    clone.Text="Clone"
    assert(clone.FontFace.Family=="rbxassetid://1234" and bubble.FontFace.Bold and bubble.Text=="Bubble")
    print("CHAT_MESSAGE_PROPERTIES_OK")
    """, "CHAT_MESSAGE_PROPERTIES_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored, """
    local text=game.ReplicatedStorage.TextChatMessageProperties
    local bubble=game.ReplicatedStorage.BubbleChatMessageProperties
    local clone=game.ReplicatedStorage.BubbleClone
    assert(text.PrefixText=="[VIP]" and text.Translation=="Hej")
    assert(bubble.Text=="Bubble" and bubble.PrefixText=="NPC" and bubble.Translation=="Boble")
    assert(bubble.FontFace.Bold and bubble.FontFace.Style==Enum.FontStyle.Italic and clone.FontFace.Family=="rbxassetid://1234")
    assert(bubble.TailVisible==false and bubble.BackgroundTransparency==0.25 and bubble.TextSize==22)
    assert(math.abs(bubble.TextColor3.B-200/255)<0.0001 and clone.Text=="Clone")
    print("CHAT_MESSAGE_PROPERTIES_RELOAD_OK")
    """, "CHAT_MESSAGE_PROPERTIES_RELOAD_OK");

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

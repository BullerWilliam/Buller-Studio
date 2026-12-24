using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local weights={Enum.FontWeight.Thin,Enum.FontWeight.ExtraLight,Enum.FontWeight.Light,Enum.FontWeight.Regular,Enum.FontWeight.Medium,Enum.FontWeight.SemiBold,Enum.FontWeight.Bold,Enum.FontWeight.ExtraBold,Enum.FontWeight.Heavy}
    local f=Font.fromName('Roboto',Enum.FontWeight.Regular,Enum.FontStyle.Italic)
    for i,w in ipairs(weights) do
        local fromWeight=Font.fromName('Roboto',w,Enum.FontStyle.Italic)
        assert(fromWeight.Bold==(i>=6),'constructor bold threshold '..w)
        f.Weight=w
        assert(f.Bold==(i>=6),'assigned bold threshold '..w)
        assert(f.Weight==w and f.Style==Enum.FontStyle.Italic)
    end
    assert(Font.fromEnum(Enum.Font.SourceSansSemibold).Bold,'legacy Semibold font must be bold')
    f.Weight=Enum.FontWeight.SemiBold
    f.Bold=true
    assert(f.Weight==Enum.FontWeight.Bold and f.Bold and f.Style==Enum.FontStyle.Italic)
    f.Weight=Enum.FontWeight.Heavy
    f.Bold=false
    assert(f.Weight==Enum.FontWeight.Regular and not f.Bold and f.Style==Enum.FontStyle.Italic)
    f.Weight=Enum.FontWeight.SemiBold
    assert(not pcall(function() f.Bold='false' end))
    assert(not pcall(function() f.Weight='Invalid' end))
    assert(f.Bold and f.Weight==Enum.FontWeight.SemiBold)
    local label=Instance.new('TextLabel',game.StarterGui.ScreenGui)
    label.FontFace=Font.fromEnum(Enum.Font.SourceSansSemibold)
    assert(label.FontFace.Bold and label.FontFace.Weight==Enum.FontWeight.SemiBold)
    local copy=label.FontFace
    copy.Bold=false
    assert(not copy.Bold and label.FontFace.Bold,'value snapshot must remain independent')
    local clone=label:Clone()
    assert(clone.FontFace.Bold and clone.FontFace==label.FontFace)
    local params=Instance.new('GetTextBoundsParams')
    params.Font=f
    assert(params.Font.Bold and params.Font.Weight==Enum.FontWeight.SemiBold)
    f.Bold=false
    assert(params.Font.Bold and not f.Bold)
    print('FONT_BOLD_WEIGHT_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("FONT_BOLD_WEIGHT_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("FONT_BOLD_WEIGHT_OK");

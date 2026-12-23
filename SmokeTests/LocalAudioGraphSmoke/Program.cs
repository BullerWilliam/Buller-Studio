using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local holder=Instance.new("Folder",workspace); holder.Name="Graph"
    local a=Instance.new("AudioFader",holder)
    assert(a and a.Parent==holder,"create AudioFader")
    a.Name="Fader"
    local b=Instance.new("AudioDistortion",holder); b.Name="Distortion"
    local c=Instance.new("AudioFader",holder); c.Name="End"
    a.Volume=3.25; a.Bypass=true; b.Level=.8
    assert(a.Volume==3.25 and a.Bypass and math.abs(b.Level-.8)<.00001,"effect properties")
    assert(a:GetInputPins()[1]=="Input" and a:GetOutputPins()[1]=="Output","pins")
    local w=Instance.new("Wire",holder); w.Name="AB"
    local w2=Instance.new("Wire",holder); w2.Name="BC"
    local w3=Instance.new("Wire",holder); w3.Name="CA"
    assert(not w.Connected and w.SourceName=="Output" and w.TargetName=="Input","wire defaults")
    local connected, disconnected, changed=0,0,0
    a.WiringChanged:Connect(function(connectedNow,pin,wire,other)
        if wire==w then
            if connectedNow then connected=connected+1 else disconnected=disconnected+1 end
            assert(pin=="Output" and other==b,"wiring event args")
        end
    end)
    w:GetPropertyChangedSignal("Connected"):Connect(function() changed=changed+1 end)
    w.SourceInstance=a; w.TargetInstance=b
    assert(w.Connected and #a:GetConnectedWires("Output")==1 and b:GetConnectedWires("Input")[1]==w,"connect")
    assert(connected==1 and changed==1,"connect event")
    w.TargetName="Invalid"; assert(not w.Connected and disconnected==1 and changed==2,"pin disconnect")
    w.TargetName="Input"; assert(w.Connected and connected==2 and changed==3,"reconnect")
    w2.SourceInstance=b; w2.TargetInstance=c
    w3.SourceInstance=c; w3.TargetInstance=a
    assert(w2.Connected and not w3.Connected,"cycle prevention")
    w2.TargetInstance=nil
    assert(not w2.Connected and w3.Connected,"blocked wire re-evaluated")
    w3.TargetInstance=nil
    w2.TargetInstance=c
    assert(w2.Connected and not w3.Connected,"restore topology")
    local copy=holder:Clone(); copy.Name="GraphCopy"; copy.Parent=workspace
    assert(copy.AB.SourceInstance==copy.Fader and copy.AB.TargetInstance==copy.Distortion and copy.AB.Connected,"clone remap")
    local deleteDisconnected=0
    copy.Fader.WiringChanged:Connect(function(connectedNow,pin,wire,other)
        if not connectedNow and wire==copy.AB then deleteDisconnected=deleteDisconnected+1 end
    end)
    copy.AB:GetPropertyChangedSignal("TargetInstance"):Connect(function() assert(not copy.AB.Connected) end)
    copy.Distortion:Destroy()
    assert(copy.AB.TargetInstance==nil and not copy.AB.Connected and w.Connected and deleteDisconnected==1,"delete clears clone refs and fires event")
    assert(not pcall(function() w.Connected=false end),"read-only Connected")
    print("LOCAL_AUDIO_GRAPH_OK")
    """, "LOCAL_AUDIO_GRAPH_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored, """
    local g=workspace.Graph
    assert(g.AB.SourceInstance==g.Fader and g.AB.TargetInstance==g.Distortion and g.AB.Connected and g.BC.Connected and not g.CA.Connected,"restored topology")
    assert(g.Fader.Volume==3.25 and g.Fader.Bypass and math.abs(g.Distortion.Level-.8)<.00001,"restored parameters")
    assert(workspace.GraphCopy.AB.TargetInstance==nil and not workspace.GraphCopy.AB.Connected,"restored clear")
    print("LOCAL_AUDIO_GRAPH_RELOAD_OK")
    """, "LOCAL_AUDIO_GRAPH_RELOAD_OK");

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

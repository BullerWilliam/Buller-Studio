using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript{Name="AnalyzerClient",Source="""
    local m=Instance.new("Folder",workspace);m.Name="AnalyzerGraph"
    local w=Instance.new("AudioStreamWriter",m);w.Name="Writer"
    local r=Instance.new("AudioStreamReader",m);r.Name="Reader"
    local a=Instance.new("AudioAnalyzer",m);assert(a,"AudioAnalyzer creation");a.Name="Analyzer"
    assert(a:GetInputPins()[1]=="Input" and #a:GetOutputPins()==0)
    assert(a.PeakLevel==0 and a.RmsLevel==0 and #a:GetSpectrum()==0)
    assert(not pcall(function() a.PeakLevel=1 end) and not pcall(function() a.RmsLevel=1 end))
    w.WindowSize=Enum.AudioWindowSize.Small;r.WindowSize=Enum.AudioWindowSize.Small
    a.WindowSize=Enum.AudioWindowSize.Small;a.SpectrumEnabled=true
    local events=0; local meterEvents=0
    a:GetPropertyChangedSignal("PeakLevel"):Connect(function() meterEvents=meterEvents+1 end)
    a.WiringChanged:Connect(function(connected,pin,wire,other) assert(pin=="Input");events=events+1 end)
    local wire=Instance.new("Wire",a);wire.Name="InputWire";wire.SourceInstance=w;wire.TargetInstance=a
    local fanout=Instance.new("Wire",r);fanout.SourceInstance=w;fanout.TargetInstance=r
    assert(wire.Connected and a:GetConnectedWires("Input")[1]==wire and events==1)
    local function fill(n,x,y)
      local l=buffer.create(n*4);local q=buffer.create(n*4)
      for i=0,n-1 do buffer.writef32(l,i*4,x);buffer.writef32(q,i*4,y) end
      return l,q
    end
    local l,q=fill(256,.25,-.75);assert(w:Write({l,q})==256);task.wait()
    local rms=math.sqrt((.25*.25+.75*.75)/2)
    assert(math.abs(a.PeakLevel-.75)<.00001 and math.abs(a.RmsLevel-rms)<.00001,"constant levels")
    local spec=a:GetSpectrum();assert(#spec==129 and math.abs(spec[1]-rms)<.00001,"DC spectrum")
    for i=2,#spec do assert(math.abs(spec[i])<.00001,"DC leakage") end
    spec[1]=99; assert(math.abs(a:GetSpectrum()[1]-rms)<.00001,"defensive spectrum")
    local readL=buffer.create(1024);local readQ=buffer.create(1024);assert(r:Read({readL,readQ})==256 and buffer.readf32(readQ,0)==-.75,"reader fanout")
    task.wait()
    assert(a.PeakLevel==0 and a.RmsLevel==0 and #a:GetSpectrum()==0,"silence")
    l,q=fill(256,0,0);buffer.writef32(l,0,1);buffer.writef32(q,0,-1)
    assert(w:Write({l,q})==256);task.wait()
    assert(a.PeakLevel==1 and math.abs(a.RmsLevel-.0625)<.00001,"numeric impulse sentinel")
    spec=a:GetSpectrum()
    assert(math.abs(spec[1]-1/256)<.000001 and math.abs(spec[2]-math.sqrt(2)/256)<.000001 and math.abs(spec[#spec]-1/256)<.000001,"FFT bins")
    a.SpectrumEnabled=false; assert(#a:GetSpectrum()==0 and a.PeakLevel==1 and math.abs(a.RmsLevel-.0625)<.00001)
    l,q=fill(256,.5,.5);w:Write({l,q});task.wait()
    assert(a.PeakLevel==.5 and a.RmsLevel==.5 and #a:GetSpectrum()==0,"meter without FFT")
    a.SpectrumEnabled=true;a.WindowSize=Enum.AudioWindowSize.Medium
    assert(a.PeakLevel==0)
    l,q=fill(1024,.25,.25);w:Write({l,q});task.wait()
    assert(a.PeakLevel==.25 and #a:GetSpectrum()==513,"medium window")
    local copy=m:Clone();copy:SetProperty("Name","Copy");copy:SetProperty("Parent",workspace)
    assert(copy.Analyzer.InputWire.SourceInstance==copy.Writer and copy.Analyzer.PeakLevel==0 and #copy.Analyzer:GetSpectrum()==0,"clone config only")
    wire.TargetInstance=nil; assert(a.PeakLevel==0 and #a:GetSpectrum()==0 and events==2)
    wire.TargetInstance=a
    local second=Instance.new("AudioStreamWriter",m)
    local extra=Instance.new("Wire",a);extra.SourceInstance=second;extra.TargetInstance=a
    w:Write({l,q});task.wait();assert(a.RmsLevel==0 and #a:GetSpectrum()==0,"ambiguous sources")
    extra:Destroy()
    w:Write({l,q});task.wait();assert(a.RmsLevel==.25 and #a:GetSpectrum()==513,"direct restored")
    local effect=Instance.new("AudioFader",m)
    local intoEffect=Instance.new("Wire",effect);intoEffect.SourceInstance=w;intoEffect.TargetInstance=effect
    wire.SourceInstance=effect
    assert(wire.Connected and intoEffect.Connected)
    w:Write({l,q});task.wait();assert(a.RmsLevel==0 and #a:GetSpectrum()==0,"unsupported indirect route")
    wire.SourceInstance=w;intoEffect:Destroy();effect:Destroy()
    a.WindowSize=Enum.AudioWindowSize.Large;w.WindowSize=Enum.AudioWindowSize.Large
    l,q=fill(4096,.125,-.125);assert(w:Write({l,q})==4096)
    task.wait();task.wait();spec=a:GetSpectrum()
    assert(#spec==2049 and math.abs(spec[1]-.125)<.000001 and a.PeakLevel==.125,"rolling large window")
    a.WindowSize=Enum.AudioWindowSize.Small
    l,q=fill(256,0,0);w:Write({l,q});task.wait()
    spec=a:GetSpectrum();assert(a.PeakLevel==0 and a.RmsLevel==0 and #spec==129,"zero-valued buffer")
    for _,v in ipairs(spec) do assert(v==0) end
    l,q=fill(256,0,0);buffer.writeu32(l,0,0x7FC00000);buffer.writeu32(q,0,0x7F800000);buffer.writef32(l,4,.5)
    w:Write({l,q});task.wait()
    assert(a.PeakLevel==.5 and math.abs(a.RmsLevel-.5/math.sqrt(512))<.00001,"finite metering")
    for _,v in ipairs(a:GetSpectrum()) do assert(v==v and v~=math.huge and v>=0) end
    assert(meterEvents==0,"no per-buffer changed events")
    print("LOCAL_AUDIO_ANALYZER_OK")
    """};
scene.ReplicatedStorage.Children.Add(new SceneNode{Type="Script",RunContext="Client",Id=lua.Id,Name=lua.Name});
scene.Scripts.Add(lua);var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);runtime.Run(lua.Id);
for(int step=0;step<24&&runtime.HasPendingScripts;step++)runtime.Update(.05f);
if(!logs.SequenceEqual(["LOCAL_AUDIO_ANALYZER_OK","AnalyzerClient finished."]))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_AUDIO_ANALYZER_OK");
var server=new GameScript{Name="AnalyzerServer",Source="""
    local a=workspace.AnalyzerGraph.Analyzer
    assert(a.PeakLevel==0 and a.RmsLevel==0 and #a:GetSpectrum()==0,"server returns zero")
    print("LOCAL_AUDIO_ANALYZER_SERVER_OK")
    """};
scene.ServerScriptService.Children.Add(new SceneNode{Type="Script",Name=server.Name,Id=server.Id});scene.Scripts.Add(server);
logs.Clear();runtime.Run(server.Id);
if(!logs.SequenceEqual(["LOCAL_AUDIO_ANALYZER_SERVER_OK","AnalyzerServer finished."]))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_AUDIO_ANALYZER_SERVER_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;GameProjectStore.EnsureProject(restored);
var reload=new GameScript{Name="AnalyzerReloadClient",Source="""
    local a=workspace.AnalyzerGraph.Analyzer
    assert(a.WindowSize==Enum.AudioWindowSize.Small and a.SpectrumEnabled and a.InputWire.Connected)
    assert(a.PeakLevel==0 and a.RmsLevel==0 and #a:GetSpectrum()==0)
    local empty=workspace.Copy.Analyzer
    assert(empty.WindowSize==Enum.AudioWindowSize.Medium and empty.SpectrumEnabled and empty.InputWire.Connected)
    print("LOCAL_AUDIO_ANALYZER_RELOAD_OK")
    """};
restored.ReplicatedStorage.Children.Add(new SceneNode{Type="Script",RunContext="Client",Name=reload.Name,Id=reload.Id});restored.Scripts.Add(reload);
logs.Clear();new LuaXRuntime(restored,output:logs.Add).Run(reload.Id);
if(!logs.SequenceEqual(["LOCAL_AUDIO_ANALYZER_RELOAD_OK","AnalyzerReloadClient finished."]))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_AUDIO_ANALYZER_RELOAD_OK");

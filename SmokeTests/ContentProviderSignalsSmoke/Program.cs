using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;

var folder = Path.Combine(Path.GetTempPath(), "BullerContentSignals-" + Guid.NewGuid().ToString("N"));
var assets = Path.Combine(folder, "assets");
Directory.CreateDirectory(assets);
var sample = Path.Combine(assets, "sample.bin");
var missing = Path.Combine(assets, "missing.bin");
try
{
    File.WriteAllBytes(sample, [1,2,3]);
    var project = new GameProject { ProjectPath = folder, Assets = [
        new ProjectAsset { Name = "sample.bin", RelativePath = "assets/sample.bin" },
        new ProjectAsset { Name = "missing.bin", RelativePath = "assets/missing.bin" }
    ] };
    var owner = new SceneNode { Type = "Script", Name = "AssetListener" };
    project.ServerScriptService.Children.Add(owner);
    project.Scripts.Add(new GameScript { Id = owner.Id, Name = owner.Name, Source = """
local c = game:GetService("ContentProvider")
assert(type(c.GetAssetFetchStatusChangedSignal)=="function" and typeof(c.AssetFetchFailed)=="RBXScriptSignal","content signals missing")
local status = Enum.AssetFetchStatus
local function listen(ref,label)
    local signal=c:GetAssetFetchStatusChangedSignal(ref)
    assert(typeof(signal)=="RBXScriptSignal" and signal==c:GetAssetFetchStatusChangedSignal(ref))
    local connection=signal:Connect(function(next,...)
        assert(select("#",...)==0 and c:GetAssetFetchStatus(ref)==next)
        print(label,next)
    end)
    assert(typeof(connection)=="RBXScriptConnection" and connection.Connected)
    return connection
end
listen("sample.bin","SAMPLE")
listen("assets/sample.bin","ALIAS")
listen(GetAssetPath("sample.bin"),"ABSOLUTE")
listen("missing.bin","MISSING")
local stale
local failure
failure=c.AssetFetchFailed:Connect(function(ref,...)
    assert(select("#",...)==0 and ref=="assets/missing.bin")
    print("FAILED",ref)
    stale:Disconnect()
end)
stale=c.AssetFetchFailed:Connect(function() print("STALE_FAILED") end)
local disconnected=listen("never.bin","STALE_STATUS")
disconnected:Disconnect()
assert(not disconnected.Connected and failure.Connected)
assert(c:GetAssetFetchStatus("sample.bin")==status.None and c:GetAssetFetchStatus("missing.bin")==status.None)
assert(not pcall(function() c:GetAssetFetchStatusChangedSignal(123) end))
assert(not pcall(function() c:GetAssetFetchStatusChangedSignal("") end))
assert(not pcall(function() c:GetAssetFetchStatusChangedSignal("sample.bin",false) end))
print("READY")
""" });
    var logs = new List<string>();
    var runtime = new LuaXRuntime(project, output: logs.Add);
    runtime.Run(owner.Id);
    void Run(string source)
    {
        var script = new GameScript { Source = source };
        project.Scripts.Add(script);
        runtime.Run(script.Id);
    }
    void Fetch(string reference, string status)
    {
        Run($"local c=game.ContentProvider; c:PreloadAsync({{\"{reference}\"}},function(ref,value) assert(ref==\"{reference}\" and value==Enum.AssetFetchStatus.{status}); print(\"FETCH\",value) end)");
    }
    void CheckBytes(string path, byte[] bytes)
    {
        using var stream = LocalContentAssetCache.OpenCached(project, path);
        if (stream is null || stream.CanWrite) throw new Exception("Expected existing read-only local cache bytes.");
        using var output = new MemoryStream();
        stream.CopyTo(output);
        if (!output.ToArray().SequenceEqual(bytes)) throw new Exception("Wrong local cache bytes.");
    }
    Fetch("assets/sample.bin","Success");
    CheckBytes(sample,[1,2,3]);
    Fetch("sample.bin","Success");
    Fetch("assets/missing.bin","Failure");
    Fetch("assets/missing.bin","Failure");
    File.WriteAllBytes(sample,[4,5,6,7]);
    Run("assert(game.ContentProvider:GetAssetFetchStatus('sample.bin')==Enum.AssetFetchStatus.None); print('INVALIDATED')");
    if (LocalContentAssetCache.OpenCached(project,sample) is not null) throw new Exception("Stale local content stream.");
    Fetch("sample.bin","Success");
    CheckBytes(sample,[4,5,6,7]);
    File.WriteAllBytes(missing,[11,12]);
    Fetch("assets/missing.bin","Success");
    CheckBytes(missing,[11,12]);
    Run("game.ServerScriptService.AssetListener.Enabled=false");
    File.WriteAllBytes(sample,[13,14,15,16,17]);
    Fetch("sample.bin","Success");
    CheckBytes(sample,[13,14,15,16,17]);
    Run("""
        local c=game.ContentProvider
        for i=1,251 do assert(typeof(c:GetAssetFetchStatusChangedSignal("limit:"..i))=="RBXScriptSignal") end
        assert(not pcall(function() c:GetAssetFetchStatusChangedSignal("limit:overflow") end))
        assert(typeof(c:GetAssetFetchStatusChangedSignal("sample.bin"))=="RBXScriptSignal")
        print("WATCH_LIMIT_OK")
        """);
    var actual = logs.Where(s=>!s.EndsWith(" finished.",StringComparison.Ordinal)).ToArray();
    string[] expected = [
        "READY", "SAMPLE\tSuccess","ALIAS\tSuccess","ABSOLUTE\tSuccess","FETCH\tSuccess","FETCH\tSuccess",
        "MISSING\tFailure","FAILED\tassets/missing.bin","FETCH\tFailure","FAILED\tassets/missing.bin","FETCH\tFailure",
        "SAMPLE\tNone","ALIAS\tNone","ABSOLUTE\tNone","INVALIDATED",
        "SAMPLE\tSuccess","ALIAS\tSuccess","ABSOLUTE\tSuccess","FETCH\tSuccess",
        "MISSING\tSuccess","FETCH\tSuccess","FETCH\tSuccess","WATCH_LIMIT_OK"
    ];
    if (!actual.SequenceEqual(expected)) throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine("CONTENT_PROVIDER_SIGNALS_OK");
}
finally { Directory.Delete(folder,true); }

using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
local before=gcinfo()
assert(type(before)=="number" and before>=0 and before<math.huge)
local retained={}
for i=1,16 do
    retained[i]=buffer.create(131072)
end
local after=gcinfo()
assert(type(after)=="number" and after>=0 and after<math.huge)
assert(pcall(gcinfo,"ignored",123))
local total=0
for _,b in ipairs(retained) do total=total+buffer.len(b) end
assert(total==2097152)
print("GCINFO:"..tostring(before)..":"..tostring(after))
print("LOCAL_GCINFO_OK")
""" };
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (!logs.Contains("LOCAL_GCINFO_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
var measure=logs.Single(x=>x.StartsWith("GCINFO:",StringComparison.Ordinal)).Split(':');
var before=double.Parse(measure[1],System.Globalization.CultureInfo.InvariantCulture);
var after=double.Parse(measure[2],System.Globalization.CultureInfo.InvariantCulture);
if (after <= before+128) throw new Exception($"Managed heap did not reflect retained buffers: {before} -> {after} KiB");
Console.WriteLine($"LOCAL_GCINFO_OK ({before:F1} -> {after:F1} KiB)");

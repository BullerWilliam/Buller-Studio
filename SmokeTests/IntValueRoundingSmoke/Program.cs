using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local v=Instance.new('IntValue',workspace)
    v.Name='RoundedCounter'
    local child=Instance.new('Folder',v)
    child.Name='Value'
    assert(v.Value==0 and v:FindFirstChild('Value')==child)
    local changed, properties = {}, 0
    v.Changed:Connect(function(value) changed[#changed+1]=value end)
    v:GetPropertyChangedSignal('Value'):Connect(function(...) assert(select('#',...)==0); properties=properties+1 end)
    local function write(number, expected, method)
        if method then v:SetProperty('Value',number) else v.Value=number end
        assert(v.Value==expected and v:GetProperty('Value')==expected,'immediate rounded value '..tostring(number))
    end
    write(1.49,1,false)
    write(1.4,1,true)
    write(1.5,2,true)
    write(2.49,2,false)
    write(-1.5,-2,false)
    write(-1.49,-1,true)
    write(-0.49,0,false)
    write(-0.5,-1,true)
    write(0.5,1,false)
    write(9007199254740991,9007199254740991,true)
    write(-9007199254740991,-9007199254740991,false)
    local before=v.Value
    v.Value=math.huge
    v:SetProperty('Value',0/0)
    v.Value=9007199254740992
    v.Value='5'
    assert(v.Value==before and v:GetProperty('Value')==before,'invalid writes retain exact bounded value')
    write(12.5,13,false)
    local expected={1,2,-2,-1,0,-1,1,9007199254740991,-9007199254740991,13}
    assert(#changed==#expected and properties==#expected,'exact immediate event count')
    for i, value in ipairs(expected) do assert(changed[i]==value,'rounded Changed event '..i) end
    task.wait(.05)
    assert(#changed==#expected and properties==#expected and v.Value==13,'no duplicate sync event')
    local clone=v:Clone()
    assert(clone.Value==13)
    clone.Value=-3.5
    assert(clone.Value==-4 and v.Value==13)
    print('INT_VALUE_ROUNDING_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
for (int i=0;i<5;i++) runtime.Update(.025f);
if (!logs.Contains("INT_VALUE_ROUNDING_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
var node=restored.Workspace.Children.Single(x=>x.Name=="RoundedCounter");
if (node.IntegerValue!=13) throw new Exception("rounded value did not persist");
Console.WriteLine("INT_VALUE_ROUNDING_OK");

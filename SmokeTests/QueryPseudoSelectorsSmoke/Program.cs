using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local rootNode = Instance.new('Folder', workspace)
    local model = Instance.new('Model', rootNode); model.Name = 'Orchard'
    local a = Instance.new('Part', model); a:AddTag('Red')
    local folder = Instance.new('Folder', model)
    local b = Instance.new('Part', folder); b:AddTag('Red')
    local c = Instance.new('Part', rootNode)
    local function expect(query, expected, root)
        local found = (root or rootNode):QueryDescendants(query)
        assert(#found == #expected, query .. ': ' .. #found)
        local seen = {}
        for _, object in ipairs(found) do seen[object] = (seen[object] or 0) + 1 end
        for _, object in ipairs(expected) do assert(seen[object] == 1, query) end
    end
    expect('Part:not(.Red)', {c})
    expect(':not(Model, Folder)', {a,b,c})
    expect('Part:not(Model > .Red)', {b,c})
    expect('Model:has(Part.Red)', {model})
    expect(':has(> Part.Red)', {model,folder})
    expect('Model:has(> Folder > .Red)', {model})
    expect('Model:has(> Folder, > Part)', {model})
    expect('Model:has(> :not(Part))', {model})
    expect('Part:not(:not(.Red))', {a,b})
    expect('Folder:has(> Part:not(.Blue))', {folder})
    expect(':has(.Red)', {folder}, model)
    a:RemoveTag('Red'); b.Parent = rootNode
    expect('Model:has(.Red)', {})
    expect('Part:not(.Red)', {a,c})
    for _, query in ipairs({'Part:not()', 'Part:has(.Red,)', 'Part:has(.Red', 'Part:not(> .Red)', 'Part:has(Part))', 'Part:has(Part:has())', 'Part:in-radius(1,Part)'}) do
        assert(not pcall(rootNode.QueryDescendants, rootNode, query), query)
    end
    assert(not pcall(rootNode.QueryDescendants, rootNode, string.rep(':not(', 10)..'Part'..string.rep(')',10)))
    print('QUERY_PSEUDO_SELECTORS_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("QUERY_PSEUDO_SELECTORS_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("QUERY_PSEUDO_SELECTORS_OK");

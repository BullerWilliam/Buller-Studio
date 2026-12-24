using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local root = Instance.new('Folder', workspace)
    local model = Instance.new('Model', root)
    local a = Instance.new('Part', model); a.Transparency = .25; a:SetAttribute('Score', -2)
    local b = Instance.new('Part', model); b.Transparency = .5; b:SetAttribute('Score', 0)
    local c = Instance.new('Part', root); c.Transparency = .75; c:SetAttribute('Score', 2)
    local d = Instance.new('Part', root); d.Transparency = 1; d:SetAttribute('Score', '2')
    local e = Instance.new('Folder', root); e:SetAttribute('Score', true)
    local function expect(query, expected)
        local results = root:QueryDescendants(query)
        assert(#results == #expected, query .. ': ' .. #results)
        local seen = {}
        for _, object in ipairs(results) do seen[object] = (seen[object] or 0) + 1 end
        for _, object in ipairs(expected) do assert(seen[object] == 1, query) end
    end
    expect('Part[Transparency > 0.5]', {c,d})
    expect('Part[Transparency >= 0.5]', {b,c,d})
    expect('[Transparency < 0.5]', {a})
    expect('[Transparency <= 0.5]', {a,b})
    expect('[$Score >= 0]', {b,c})
    expect('[$Score < 0]', {a})
    expect('[$Score <= -2]', {a})
    expect('[$Score > 1e0]', {c})
    expect('Part[Transparency >= .25][Transparency <= .5]', {a,b})
    expect('Model:has(> Part[$Score < 0]) > Part[Transparency >= .5]', {b})
    expect('Part:not([$Score >= 0])', {a,d})
    expect('[$Score = "2"]', {d})
    expect('[$Score = true]', {e})
    expect('[$Absent < 5]', {})
    expect('[ClassName = Part]', {a,b,c,d})
    a.Transparency = .9; a:SetAttribute('Score', 9); c:SetAttribute('Score', nil)
    expect('Part[Transparency > .8]', {a,d})
    expect('[$Score > 1]', {a})
    for _, query in ipairs({'[Transparency >]', '[$Score >= "2"]', '[$Score < true]', '[$Score <= nil]', '[$Score > 1e999]', '[$Score >> 0]', '[$Score =< 0]', '[$Score <> 0]', '[$Score > = 0]'}) do
        assert(not pcall(root.QueryDescendants, root, query), query)
    end
    print('QUERY_NUMERIC_SELECTORS_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("QUERY_NUMERIC_SELECTORS_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("QUERY_NUMERIC_SELECTORS_OK");
